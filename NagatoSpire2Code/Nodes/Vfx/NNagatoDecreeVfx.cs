using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

internal partial class NNagatoDecreeVfx : Node2D
{
    internal enum Form { Ward, Volley, Eclipse, Shatter, Intercept, Impact }

    internal const string MirrorShader = "res://NagatoSpire2/shaders/vfx/nagato_decree_mirror.gdshader";
    internal const string GlowPath = "res://NagatoSpire2/images/vfx/sakura_barrage/glow.png";
    internal const float VolleyCharge = 0.48f;
    internal const float EclipseCharge = 0.78f;
    private const float HitInterval = 0.20f;
    private static readonly Color Pearl = new("fff9df");
    private static readonly Color Gold = new("ffcb65");
    private static readonly Color Rose = new("ff527e");
    private static readonly Color Scarlet = new("ff163e");
    private static readonly Color Moon = new("abbfff");
    private static readonly Color Ink = new("230e2c");

    private Form _form;
    private Vector2 _origin;
    private bool _kamui;
    private bool _climax;
    private bool _fast;
    private int _hits;
    private int _index;
    private Vector2 _source;
    private float _life;
    private float _age;
    private float _radius;
    private Texture2D _glow = null!;
    private Texture2D _petal = null!;
    private readonly Vector2[] _triangle = new Vector2[3];
    private readonly Vector2[] _filament = new Vector2[19];
    private Sprite2D? _disc;
    private ShaderMaterial? _mirror;
    private Color Accent => _kamui ? Scarlet : Rose;
    private Color Light => _kamui ? Moon : Gold;
    private float Charge => _climax ? EclipseCharge : VolleyCharge;

    internal static NNagatoDecreeVfx Begin(Form form, Vector2 caster, bool kamui, int hits, bool fast)
    {
        bool climax = form is Form.Eclipse or Form.Shatter;
        float radius = climax ? 220 : form == Form.Ward ? 204 : 154;
        var origin = form == Form.Ward ? caster : caster + new Vector2(-radius - 42f, -65);
        return new NNagatoDecreeVfx
        {
            _form = form,
            _origin = origin,
            _kamui = kamui,
            _climax = climax,
            _fast = fast,
            _hits = hits,
            _radius = radius,
            _life = form switch
            {
                Form.Ward => .80f,
                Form.Intercept => .31f,
                Form.Shatter => .97f,
                Form.Eclipse => EclipseCharge + .42f,
                _ => VolleyCharge + (hits - 1) * HitInterval + .32f
            }
        };
    }

    internal NNagatoDecreeVfx Fire(Vector2 target, int index)
    {
        Vector2 contact = target + Vector2.FromAngle(2.4f * index) * (_hits == 1 ? 0f : 26f);
        return new NNagatoDecreeVfx
        {
            _form = Form.Impact,
            _origin = contact,
            _source = _origin + Port(index) - contact,
            _glow = _glow,
            _petal = _petal,
            _kamui = _kamui,
            _climax = _climax,
            _fast = _fast,
            _hits = _hits,
            _index = index,
            _life = _climax ? .70f : _hits == 1 ? .52f : .32f
        };
    }

    public override void _Ready()
    {
        GlobalPosition = _origin;
        ZIndex = _form == Form.Impact ? 20 : 19;
        _glow ??= ResourceLoader.Load<Texture2D>(GlowPath);
        _petal ??= ResourceLoader.Load<Texture2D>("res://NagatoSpire2/images/vfx/sakura.png");
        if (_form is Form.Intercept or Form.Impact)
            return;

        _mirror = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(MirrorShader) };
        _mirror.SetShaderParameter("kamui", _kamui);
        _mirror.SetShaderParameter("ward", _form == Form.Ward);
        _mirror.SetShaderParameter("shatter", _form == Form.Shatter);
        _disc = new Sprite2D
        {
            Texture = ResourceLoader.Load<Texture2D>(NNagatoBossIntroVfx.SealRingTexturePath),
            Material = _mirror,
            ShowBehindParent = true
        };
        AddChild(_disc);
        UpdateMirror();
    }

    public override void _Process(double delta)
    {
        float speed = !_fast ? 1f : _form == Form.Eclipse ? EclipseCharge / .25f : 2f;
        _age += (float)delta * speed;
        if (_age >= _life)
        {
            QueueFree();
            return;
        }
        UpdateMirror();
        QueueRedraw();
    }

    private void UpdateMirror()
    {
        if (_mirror == null || _disc == null)
            return;
        bool fracture = _form == Form.Shatter;
        float reveal = Smooth(0, fracture ? .10f : .24f, _age);
        float release = Smooth(.25f, _life, _age);
        float opacity = reveal * Smooth(0, fracture ? .44f : .24f, _life - _age);
        float width = _radius * (fracture ? 4.2f : 2.36f) / _disc.Texture.GetWidth();
        float lean = _form == Form.Ward ? 1f : .72f;
        _disc.Scale = new Vector2(lean, 1f) * (width * (.61f + .39f * reveal));
        _disc.Rotation = (_form == Form.Ward ? 0 : -.18f) + (fracture ? .32f * release : 0);
        _mirror.SetShaderParameter("age", _age);
        _mirror.SetShaderParameter("opacity", opacity);
        _mirror.SetShaderParameter("charge", Smooth(.08f, Charge, _age));
        _mirror.SetShaderParameter("release", release);
    }

    public override void _Draw()
    {
        float t = _age / _life;
        if (_form == Form.Impact)
            Impact(t);
        else if (_form == Form.Intercept)
            Intercept(t);
        else if (_form == Form.Shatter)
            Shatter(t);
        else
            Gather();
    }

    private Vector2 Port(int index)
    {
        if (_hits <= 1)
            return Vector2.Zero;
        float a = Mathf.Tau * index / _hits - Mathf.Pi * .5f;
        return (Vector2.FromAngle(a) * new Vector2(.72f, 1f) * (_radius * .92f)).Rotated(-.18f);
    }

    private void Gather()
    {
        bool ward = _form == Form.Ward;
        float charge = ward ? .40f : Charge;
        float t = Mathf.Min(1, _age / charge);
        float fade = Smooth(0, .15f, _age) * Smooth(0, .24f, _life - _age);
        float convergence = (1 - t) * (1 - t);
        for (int i = 0; i < (_climax ? 30 : 16); ++i)
        {
            float seed = i * 2.39996f;
            float turn = seed + _age * (1.5f + .25f * (i % 5));
            float distance = _radius * (1.05f + .12f * Mathf.Sin(seed + _age * 6) + convergence * (1 + i % 3 * .48f));
            Vector2 axis = Vector2.FromAngle(turn);
            Vector2 p = axis * distance;
            if ((i & 1) == 0)
                Blossom(p, turn * 2, 9 + i % 11, fade);
            else
                Needle(p, axis.Rotated(.78f), 14 + convergence * 85, 3, Light, fade);
        }
        if (ward)
        {
            float wave = Mathf.Sqrt(Smooth(.24f, .78f, _age));
            Halo(Vector2.Down * 112, 48 + wave * 276, Light, fade * (1 - wave));
            return;
        }
        for (int i = 0; i < _hits; ++i)
        {
            float until = charge + i * HitInterval - _age;
            if (until < -.15f)
                continue;
            float flash = 1 - Smooth(0, .21f, Mathf.Abs(until));
            Vector2 port = Port(i);
            Glow(port, 28 + flash * (_climax ? 164 : 74), Accent, fade * (.73f + flash));
            DrawCircle(port, _hits == 1 ? 11f : 8f, new Color(Ink, fade));
            DrawArc(port, _hits == 1 ? 14f : 10f, 0, Mathf.Tau, 28, new Color(Light, fade), 2, true);
            Star(port, 10 + flash * (_climax ? 124 : 56), fade);
        }
        if (_climax)
        {
            float surge = Smooth(.35f, .77f, _age) * fade;
            for (int i = 0; i < 3; ++i)
                Fork(Vector2.FromAngle(i * Mathf.Tau / 3f + .35f) * 358, Vector2.Zero, i + (int)(_age * 25), surge);
        }
    }

    private void Impact(float t)
    {
        float fade = (1 - t) * (1 - t);
        float power = _climax ? 1.7f : _hits > 1 ? .72f : 1.1f;
        float beam = 1 - Smooth(.12f, .69f, t);
        if (beam > .001f)
        {
            Vector2 tail = _source * (1 - Smooth(.19f, .69f, t));
            Vector2 normal = _source.Normalized().Orthogonal();
            DrawLine(tail, Vector2.Zero, new Color(Ink, .76f * beam), 31 * power * beam, true);
            DrawLine(tail, Vector2.Zero, new Color(Accent, .68f * beam), 21 * power * beam, true);
            DrawLine(tail, Vector2.Zero, new Color(Pearl, beam), 7 * power * beam, true);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 bend = normal * (side * (16 + 56 * t) * power);
                if (_kamui)
                    Fork(tail + bend, Vector2.Zero, side * 41 + _index + (int)(_age * 25), beam);
                else
                    Thread(tail, bend, beam);
            }
        }
        float reach = Mathf.Sqrt(t) * power;
        Halo(Vector2.Zero, 220 * reach, Accent, fade);
        Glow(Vector2.Zero, (124 + 80 * t) * power, Accent, 1.45f * fade);
        Star(Vector2.Zero, (96 + 90 * fade) * power, fade);
        Fragments(t, power);
    }

    private void Shatter(float t)
    {
        float release = Smooth(.21f, 1, t);
        float fade = 1 - release;
        float flash = 1 - Smooth(0, .22f, Mathf.Abs(t - .25f));
        Star(Vector2.Zero, 225 * flash, flash);
        if (t < .21f)
            return;
        Halo(Vector2.Zero, 350 * Mathf.Sqrt(release), Moon, fade * fade);
        Fragments(release, 1.9f);
    }

    private void Intercept(float t)
    {
        float fade = 1 - t;
        float reach = Mathf.Sqrt(t) * 149;
        Vector2 cut = new(1, -.44f);
        Glow(Vector2.Zero, 92, Moon, fade * .8f);
        Needle(cut * reach, -cut, reach * 2, 9, Moon, fade);
        Needle(cut * reach, -cut, reach * 2, 3, Pearl, fade);
        Star(Vector2.Zero, 59, fade * fade);
        Fragments(t, .64f);
    }

    private void Fragments(float t, float size)
    {
        float travel = Mathf.Sqrt(t);
        float fade = 1 - t;
        int count = _climax ? 28 : 12;
        for (int i = 0; i < count; ++i)
        {
            float angle = i * 2.39996f + _index * 1.8f;
            var axis = Vector2.FromAngle(angle);
            Vector2 pos = axis * ((72 + i * 53 % 154) * size * travel) + Vector2.Down * (78 * t * t);
            if (i % 3 == 1)
            {
                Needle(pos, axis, (37 + i % 5 * 16) * size * fade, 4 * size, Light, fade);
                continue;
            }
            float rotation = angle + t * (3 + i % 5);
            if (!_kamui)
                Blossom(pos, rotation, (13 + i % 11) * size, fade);
            else
            {
                Vector2 d = Vector2.FromAngle(rotation);
                float extent = (10 + i % 13) * size;
                Needle(pos + d * extent, -d, extent, extent * .38f, i % 2 == 0 ? Moon : Accent, fade);
                Needle(pos + d * extent, -d, extent, extent * .14f, Pearl, fade);
            }
        }
    }

    private void Thread(Vector2 tail, Vector2 bend, float alpha)
    {
        _filament[0] = tail;
        for (int i = 1; i < _filament.Length; ++i)
        {
            float u = (float)i / (_filament.Length - 1);
            _filament[i] = tail * (1 - u) + bend * (Mathf.Sin(Mathf.Tau * u + .4f) * Mathf.Sin(Mathf.Pi * u));
        }
        DrawPolyline(_filament, new Color(Gold, alpha), 2f, true);
    }

    private void Fork(Vector2 from, Vector2 to, int seed, float alpha)
    {
        _filament[0] = from;
        Vector2 normal = (to - from).Normalized().Orthogonal();
        for (int i = 1; i < _filament.Length; ++i)
        {
            float u = (float)i / (_filament.Length - 1);
            float jitter = Mathf.Sin(seed + i * 145.43f) * Mathf.Cos(i * 64.4f - seed);
            Vector2 q = from.Lerp(to, u) + normal * (jitter * (28 + 26 * Mathf.Sin(u * Mathf.Pi)) * (1 - u));
            _filament[i] = q;
            if (i % 5 == 0)
                DrawLine(q, q + normal * (65 * jitter) + (to - from) * .09f, new Color(Moon, alpha * .7f), 1.5f, true);
        }
        DrawPolyline(_filament, new Color(Scarlet, alpha * .55f), 7, true);
        DrawPolyline(_filament, new Color(Moon, alpha), 2, true);
    }

    private void Halo(Vector2 anchor, float radius, Color color, float alpha)
    {
        DrawSetTransform(anchor, -.12f, new Vector2(1f, .48f));
        DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, 60, new Color(color, .46f * alpha), 13f, true);
        DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, 60, new Color(Pearl, alpha), 3f, true);
        DrawSetTransform(Vector2.Zero);
    }

    private void Star(Vector2 p, float r, float alpha)
    {
        if (r < 1 || alpha < .01f)
            return;
        for (int i = 0; i < 4; ++i)
        {
            Vector2 d = Vector2.FromAngle(i * Mathf.Pi * .5f - .10f);
            float len = r * (i % 2 == 0 ? 1.4f : .72f);
            Needle(p + d * len, -d, len, r * .11f, Light, alpha);
            Needle(p + d * len * .74f, -d, len * .74f, r * .06f, Pearl, alpha);
        }
        DrawCircle(p, r * .13f, new Color(Pearl, alpha));
    }

    private void Glow(Vector2 p, float r, Color color, float alpha) =>
        DrawTextureRect(_glow, new Rect2(p - Vector2.One * r, Vector2.One * (r * 2)), false, new Color(color, alpha));

    private void Blossom(Vector2 p, float turn, float size, float alpha)
    {
        DrawSetTransform(p, turn);
        DrawTextureRect(_petal, new Rect2(-size, -size, size * 2, size * 2), false, new Color(1, 1, 1, alpha));
        DrawSetTransform(Vector2.Zero);
    }

    private void Needle(Vector2 point, Vector2 axis, float length, float width, Color color, float alpha)
    {
        var end = point + axis * length;
        var side = axis.Orthogonal() * width;
        _triangle[0] = point;
        _triangle[1] = end - side;
        _triangle[2] = end + side;
        DrawColoredPolygon(_triangle, new Color(color, alpha));
    }

    private static float Smooth(float start, float end, float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp((t - start) / (end - start), 0, 1));
}
