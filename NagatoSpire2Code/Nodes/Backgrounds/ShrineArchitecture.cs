using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Backgrounds;

internal sealed class ShrineArchitecture
{
    private const string Black = "231d32";
    private const string Ink = "40304a";
    private const string Red = "be3830";
    private const string Light = "f57c51";
    private const string Gold = "e7a557";
    private const string Stone = "69617a";
    private const string Paper = "fff3d2";
    private readonly SurfaceTool _mesh = new();

    public MeshInstance3D Build(Shader shader)
    {
        _mesh.Begin(Mesh.PrimitiveType.Triangles);
        Rail(-18.5f, 1f);
        Rail(-6.25f, .76f);
        Gate(-14.6f, -32f);
        Gate(36.4f, -34f);
        for (int i = -2; i <= 3; i++)
        {
            float x = (i + .5f) * NShrineApproach.Stride;
            Lantern(x - 2.85f, -19.15f);
            Portal(x);
        }
        var mesh = _mesh.Commit();
        _mesh.Dispose();
        return new MeshInstance3D { Mesh = mesh, MaterialOverride = new ShaderMaterial { Shader = shader } };
    }

    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        _mesh.SetColor(color);
        _mesh.AddVertex(a);
        _mesh.AddVertex(b);
        _mesh.AddVertex(c);
        _mesh.AddVertex(a);
        _mesh.AddVertex(c);
        _mesh.AddVertex(d);
    }

    private void Block(Vector3 p, float w, float h, float depth, string paint, float taper = 1f, bool lit = false)
    {
        Color front = new Color(paint).SrgbToLinear() with { A = lit ? .5f : 1f };
        var top = front.Lightened(.075f);
        var side = front.Darkened(.48f);
        var dx = Vector3.Right * (w * .5f);
        var dz = Vector3.Back * (depth * .5f);
        var t = p + Vector3.Up * h;
        var a = p - dx + dz;
        var b = p + dx + dz;
        var c = p + dx - dz;
        var d = p - dx - dz;
        var e = t + (dz - dx) * taper;
        var f = t + (dz + dx) * taper;
        var g = t + (dx - dz) * taper;
        var k = t - (dz + dx) * taper;
        Quad(a, b, f, e, front);
        Quad(b, c, g, f, side);
        Quad(d, a, e, k, side);
        Quad(e, f, g, k, top);
        Quad(a, b, c, d, side);
    }

    private void Ribbon(Vector3 a, Vector3 b, float width, string tint)
    {
        var d = new Vector3(a.Y - b.Y, b.X - a.X, 0).Normalized() * (width * .5f);
        Quad(a - d, a + d, b + d, b - d, new Color(tint).SrgbToLinear());
    }

    private void Rail(float z, float s)
    {
        var o = new Vector3(11.4f, -2.4f, z);
        Block(o, 77, .14f, .85f, Stone);
        Block(o + Vector3.Up * .13f, 77, .08f, .72f, Black);
        foreach (float height in new[] { .31f, .67f, 1.07f })
        {
            var at = o + Vector3.Up * (height * s);
            Block(at, 77, .10f, .15f, Red);
            if (height < 1f) continue;
            Block(at + Vector3.Up * .09f, 77, .077f, .24f, Black);
            Block(at + new Vector3(0, .071f, .08f), 77, .018f, .02f, Light);
        }
        for (int i = -9; i <= 17; i++)
        {
            var p = new Vector3(i * 2.85f, -2.4f, z);
            void B(float y, float w, float h, string col, float taper = 1f) =>
                Block(p + Vector3.Up * (y * s), w * s, h * s, w * s, col, taper);
            B(.16f, .46f, .22f, Ink, .79f);
            B(.31f, .28f, 1.00f, Red);
            B(.38f, .32f, .11f, Black);
            B(.48f, .32f, .04f, Gold);
            B(1.24f, .35f, .07f, Gold);
            B(1.31f, .40f, .09f, Black);
            B(1.4f, .26f, .15f, Gold, .38f);
            B(1.55f, .10f, .1f, Light, .06f);
            for (int j = 1; j <= 5; j++)
                Block(p + new Vector3(.475f * j, .35f * s, 0), .052f, .34f * s, .063f, Red);
        }
    }

    private void Lantern(float x, float z)
    {
        var p = new Vector3(x, -2.4f, z);
        void B(float y, float w, float h, string col, float taper = 1f, bool lit = false) =>
            Block(p + Vector3.Up * y, w, h, w, col, taper, lit);
        B(0, 1.04f, .35f, Stone, .71f);
        B(.35f, .52f, 1.02f, Ink, .69f);
        B(1.32f, .58f, .24f, Stone, 1.58f);
        B(1.56f, 1.03f, .10f, Black);
        B(1.66f, .72f, .78f, "ffb864", 1, true);
        B(2.44f, 1.35f, .12f, Black);
        B(2.56f, 1.28f, .29f, Stone, .36f);
        B(2.85f, .46f, .12f, Ink, .56f);
        B(2.97f, .27f, .25f, Gold, .05f);
        for (int i = -1; i <= 1; i++)
            Block(p + new Vector3(i * .35f, 1.65f, .37f), .066f, .8f, .065f, Black);
        Block(p + new Vector3(0, 2.24f, .37f), .78f, .06f, .06f, Ink);
    }

    private void Gate(float x, float z)
    {
        var p = new Vector3(x, -2.4f, z);
        foreach (int side in new[] { -1, 1 })
        {
            Block(p + Vector3.Right * (side * 2.56f), .49f, 6.84f, .47f, Red, .77f);
            Block(p + Vector3.Right * (side * 2.56f), .68f, 1.05f, .59f, Black, .89f);
        }
        Block(p + Vector3.Up * 5.45f, 7.7f, .28f, .34f, Red);
        Block(p + Vector3.Up * 6.48f, 8.61f, .42f, .53f, Red);
        Block(p + Vector3.Up * 6.9f, 9.35f, .39f, .82f, Black);
        Block(p + new Vector3(0, 5.43f, .22f), .82f, 1.32f, .35f, Gold);
        Block(p + new Vector3(0, 5.56f, .42f), .64f, 1.06f, .1f, Ink);
        Crest(p + new Vector3(0, 6.08f, .49f), .28f);
        foreach (int side in new[] { -1, 1 })
            Ribbon(p + new Vector3(side * 3.6f, 7.09f, .45f), p + new Vector3(side * 4.96f, 7.42f, .45f), .38f, Black);
    }

    private void Crest(Vector3 p, float r)
    {
        var tint = new Color("ffd587").SrgbToLinear();
        for (int i = 0; i < 5; i++)
        {
            var d = Vector3.Up.Rotated(Vector3.Back, i * Mathf.Tau / 5) * r;
            var a = d.Cross(Vector3.Back);
            Quad(p + d * .13f, p + d * .59f + a * .345f, p + d + a * .22f, p + d * .85f, tint);
            Quad(p + d * .13f, p + d * .85f, p + d - a * .22f, p + d * .59f - a * .345f, tint);
        }
    }

    private void Chochin(Vector3 p)
    {
        const int sides = 14;
        Vector3 Ring(int i, float t, float offset)
        {
            float angle = i * Mathf.Tau / sides;
            float r = .175f + .126f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * Mathf.Pi)), .62f) + offset;
            return p + new Vector3(r * Mathf.Cos(angle), t * .8f, r * Mathf.Sin(angle));
        }
        for (int i = 0; i < sides; i++)
            for (int k = 0; k < 12; k++)
            {
                float a = k / 12f, b = (k + 1) / 12f;
                var color = new Color("e13123").Lerp(new Color("ffa960"), Mathf.Sin((a + b) * 1.57f)).SrgbToLinear();
                color = color.Darkened(.18f * Mathf.Abs(Mathf.Cos(i * Mathf.Tau / sides))) with { A = .5f };
                Quad(Ring(i, a, 0), Ring(i + 1, a, 0), Ring(i + 1, b, 0), Ring(i, b, 0), color);
                Quad(Ring(i, a, .006f), Ring(i + 1, a, .006f), Ring(i + 1, a + .012f, .006f), Ring(i, a + .012f, .006f), color.Darkened(.65f));
            }
        foreach (float y in new[] { -.05f, .79f })
        {
            Block(p + Vector3.Up * y, .36f, .068f, .35f, Black);
            Block(p + Vector3.Up * (y + .034f), .37f, .012f, .36f, Gold);
        }
        Block(p + Vector3.Down * .17f, .1f, .125f, .1f, Gold, .61f);
        for (int i = -2; i <= 2; i++)
            Ribbon(p + Vector3.Down * .17f, p + new Vector3(.018f * i, -.55f + .034f * Mathf.Abs(i), 0), .018f, i % 2 == 0 ? Red : Light);
    }

    private void Portal(float x)
    {
        var p = new Vector3(x, -2.4f, -8.15f);
        Block(p, .70f, 5.86f, .72f, Red, .85f);
        Block(p + new Vector3(0, 2.61f, .36f), .43f, .43f, .03f, Gold);
        Block(p + new Vector3(0, 2.63f, .38f), .39f, .39f, .03f, Black);
        Crest(p + new Vector3(0, 2.82f, .41f), .17f);
        Block(p, .96f, .35f, 1.04f, Stone, .87f);
        Block(p + Vector3.Up * .34f, .76f, .78f, .76f, Black);
        foreach (float y in new[] { 1.12f, 4.86f, 5.26f })
        {
            Block(p + Vector3.Up * y, .78f, .115f, .78f, Black);
            Block(p + Vector3.Up * (y + .11f), .78f, .03f, .78f, Gold);
        }
        Block(p + Vector3.Up * 5.4f, 1.06f, .26f, .98f, Ink, 1.4f);
        Block(p + Vector3.Up * 5.65f, 11.5f, .32f, .83f, Red);
        Block(p + Vector3.Up * 5.97f, 11.5f, .17f, 1.04f, Black);
        foreach (int side in new[] { -1, 1 })
        {
            var hook = p + new Vector3(side * .87f, 5.63f, .10f);
            Ribbon(hook, hook + Vector3.Down * .46f, .024f, Black);
            var lamp = hook + Vector3.Down * 1.16f;
            Chochin(lamp);
        }
        Vector3 Cord(float u) => p + new Vector3(NShrineApproach.Stride * u, 5.48f - 3.72f * u * (1 - u), .46f);
        for (int k = 0; k < 56; k++)
        {
            var a = Cord(k / 56f);
            var b = Cord((k + 1) / 56f);
            Ribbon(a, b, .104f, "6a3a2b");
            Ribbon(a + Vector3.Up * .024f + Vector3.Back * .008f, b + Vector3.Up * .024f + Vector3.Back * .008f, .037f, k % 2 == 0 ? "cc9057" : "efc17c");
            var twist = (a + b) * .5f + Vector3.Back * .018f;
            Ribbon(twist + new Vector3(.036f, .034f, 0), twist - new Vector3(.036f, .034f, 0), .052f, "cd965c");
        }
        for (int k = 1; k < 12; k++)
        {
            var a = Cord(k / 12f) + Vector3.Back * .02f;
            float f = k % 2 == 0 ? 1f : .75f;
            for (int j = 0; j < 4; j++)
            {
                var b = a + new Vector3(j % 2 == 0 ? .10f : -.07f, -.11f, 0) * f;
                Ribbon(a, b, .085f * f, j % 2 == 0 ? Paper : "cebcc6");
                a = b;
            }
        }
    }
}
