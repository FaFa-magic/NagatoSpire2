using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

internal sealed partial class NagatoInk
{
    private static readonly Color ArtIndigo = new("213677");
    private static readonly Color ArtSea = new("158fcb");
    private static readonly Color ArtFoam = new("e3fffa");
    private static readonly Color ArtLacquer = new("981e40");
    private static readonly Color ArtTangerine = new("ff812c");
    private static readonly Color ArtWisteria = new("bf8aff");

    private void ArtFlare(Vector2 p, float r, float k, Color c, float angle)
    {
        if (k <= 0) return;
        Glow(p, r * 1.34f, A(c, k * .86f));
        Glow(p, new Vector2(r * 1.8f, r * .17f), A(c, k), angle);
        Star(p, r * (.42f + .42f * k), A(Cream, k), angle);
    }

    private void ArtSpray(Vector2 p, int count, float t, int seed, float angle, float spread,
        float length, float fall, Color c, Color tip)
    {
        for (int i = 0; i < count; ++i)
        {
            int n = seed + i * 7;
            float u = Phase(.1f * Rand(n), .56f + .44f * Rand(n + 1), t);
            if (u <= 0 || u >= 1) continue;
            float a = angle + spread * (Rand(n + 2) - .5f);
            var d = Polar(a, length * (.4f + .6f * Rand(n + 3)));
            float s = u * (1.9f - .9f * u);
            var q = p + d * s + new Vector2(0, fall * u * u);
            float opacity = Fade(u, .05f, .44f);
            var tail = q - (d * (1.9f - 1.8f * u) + Vector2.Down * (2 * fall * u)) * (.045f + Rand(n + 4) * .12f);
            float w = 1.8f + Rand(n + 5) * 3;
            Stroke(tail, q, .3f, w, A(c, 0), A(c, opacity));
            Disc(q, w * .59f, A(tip, opacity));
            if (i % 4 == 0) Glow(q, w * 4, A(c, .8f * opacity));
        }
    }

    private void AntiAircraftBattery()
    {
        int phase = Hit % 3;
        int seed = 71 + 41 * phase;
        var p = phase switch { 0 => new Vector2(-56, -23), 1 => new Vector2(61, -49), _ => new Vector2(1, -89) };
        float shot = 1 - Smooth(.035f, .31f, T);
        for (int i = -1; i <= 1; i++)
        {
            var a = new Vector2(-147 + 95 * i, 174);
            var b = p + new Vector2(14 * i, 0);
            a = b.Lerp(a, shot);
            Stroke(a, b, 1, 9, A(Vermilion, 0), A(ArtTangerine, shot));
            Stroke(a, b, 1, 3, A(Gold, 0), A(Cream, shot));
        }
        float bloom = Ease(T * 1.9f);
        float k = Fade(T, .042f, .28f);
        var plume = phase == 1 ? Rose : ArtTangerine;
        for (int i = 0; i < 9; i++)
        {
            float a = i * Mathf.Tau / 9 + T * .33f;
            var cloud = p + Polar(a, bloom * (20 + 22 * Rand(seed + i))) - Vector2.Down * (30 * T);
            var r = 13 + 17 * T;
            Disc(cloud, r, A(Ink, .29f * k));
            Arc(cloud, Vector2.One * r, a - .87f, 1.63f, 1.7f, A(plume, .73f * k), 0, 7);
        }
        for (int i = 0; i < 24; i++)
        {
            var d = Polar(Mathf.Tau * i / 24 + phase * .09f);
            float radius = (i % 2 == 0 ? 101 : 74) * bloom;
            var end = p + d * radius + Vector2.Down * (T * T * (42 + 43 * Rand(seed + i)));
            var root = p.Lerp(end, T * .75f);
            Ribbon(root, p + d * (radius * .66f), p + d * radius, end,
                i % 2 == 0 ? 4.8f : 2.3f, A(i % 2 == 0 ? Gold : plume, k), 7);
            Disc(end, 2.3f, A(Cream, k));
            if (i % 3 == 0) Star(end, 9 + 5 * Rand(i), A(Gold, k), T + i);
        }
        ArtFlare(p, 93, 1 - Smooth(.045f, .55f, T), plume, -.21f);
        ArtSpray(p, 13, T, seed, -1.3f, 4.8f, 133, 115, plume, Cream);
    }

    private void Broadside()
    {
        float blast = 1 - Smooth(.15f, .75f, T);
        float surge = Ease(T * 1.62f);
        var center = new Vector2(0, 72);
        for (int i = 0; i < 3; ++i)
        {
            float u = Phase(.06f * i, 1, T);
            if (u <= 0) continue;
            float r = 30 + 187 * Ease(u);
            Arc(center, new Vector2(r, .17f * r), 0, Mathf.Tau, 5 - 4 * u, A(i == 0 ? Gold : Ice, Fade(u, .05f, .26f)));
        }
        for (int i = 0; i < 5; i++)
        {
            float u = Phase(.034f * (i * 3 % 5), .72f, T);
            float k = Fade(u, .023f, .28f);
            var p = new Vector2((i - 2) * 49, 65 + 7 * (i % 2));
            float h = (i % 2 == 0 ? 116 : 191) * Ease(u * 1.6f);
            var crest = p + new Vector2((i - 2) * 23 + 37 * u, -h + 44 * u * u);
            var a = p + new Vector2(-33, -h * .34f);
            var b = crest + new Vector2(1, h * .22f);
            Ribbon(p + Vector2.Left * 26, a, b, crest, 48, A(ArtIndigo, .64f * k));
            Ribbon(p + Vector2.Left * 17, a, b, crest, 27, A(ArtSea, .87f * k));
            Ribbon(p + Vector2.Right * 9, a, b, crest, 9, A(ArtFoam, k));
            for (int j = 0; j < 4; j++)
            {
                var f = crest + Polar(j * .59f - 2.48f, u * (15 + 35 * Rand(i * 6 + j)));
                Stroke(crest, f, .5f, 3 + j, A(Ice, 0), A(ArtFoam, k));
            }
        }
        for (int i = -1; i <= 1; i++)
        {
            var p = new Vector2(69 * i, 9 - 30 * i);
            float k = 1 - Smooth(.11f + i * .04f, .49f + i * .04f, T);
            var src = p + new Vector2(-(244 + i * 43) * k, 24 * k);
            Stroke(src, p, 3, 36, A(ArtLacquer, 0), A(Vermilion, .86f * k));
            Stroke(src, p, 1, 14, A(Gold, 0), A(Gold, k));
            Stroke(src, p, 1, 6, A(Gold, 0), A(Cream, k));
            ArtFlare(p, 82, k, ArtTangerine, -.1f);
        }
        Glow(center, new Vector2(230 * surge, 21), A(Ice, blast));
        ArtSpray(center, 30, T, 287, -1.5f, 2.7f, 251, 140, Ice, ArtFoam);
    }

    private void ArtBell(Vector2 p, float a, float k)
    {
        var x = Polar(a);
        var y = new Vector2(-x.Y, x.X);
        var mouth = p + 17 * y;
        var knot = p - 17 * y;
        Glow(p, 61, A(Gold, .55f * k));
        Ribbon(p - 5 * x, p - y * 44 - 8 * x, knot + 27 * x, p + 6 * x, 6, A(Vermilion, k), 11);
        Ribbon(mouth, p + 49 * y - x * 19, p + y * 54 + 15 * x, p + 78 * y - 20 * x, 10, A(Vermilion, k), 14);
        Disc(p, 17, A(ArtLacquer, k));
        Disc(p - x * 3 - y * 2, 14, A(Gold, k));
        Quad(p - 16 * x, p + 16 * x, mouth + x * 21, mouth - x * 21, A(ArtTangerine, k));
        Quad(p - 12 * x, p, mouth - x * 2, mouth - x * 16, A(Cream, k));
        Line(mouth - x * 23, mouth + x * 23, 7, A(ArtLacquer, k));
        Line(mouth - x * 23 - y * 3, mouth + x * 23 - y * 3, 4, A(Gold, k));
        Disc(mouth + y * 5, 5, A(Gold, k));
        Star(knot - x * 7 + y * 6, 22, A(Cream, k), a);
    }

    private void ResonantSalvo()
    {
        float k = Fade(T, .06f, .46f);
        float reach = Ease(T * 3);
        float amp = (81 - T * 54) * reach;
        float tremor = Mathf.Sin(T * 23) * Mathf.Exp(-T * 2);
        for (int i = 0; i < 4; ++i)
        {
            float u = Phase(.103f * i, .7f + .1f * i, T);
            if (u <= 0 || u >= 1) continue;
            float h = 22 + 133 * Ease(u);
            var r = new Vector2(.3f * h, h);
            for (int side = -1; side <= 1; side += 2)
            {
                var p = new Vector2(side * 223 * u, -11 * side * u);
                float g = Fade(u, .12f, .34f);
                Arc(p, r, 0, Mathf.Tau, 8 - u * 6, A(ArtWisteria, .45f * g), -.15f);
                Arc(p, r, 0, Mathf.Tau, 2, A(Ice, g), -.15f);
            }
        }
        for (int i = -1; i <= 1; i += 2)
        {
            var p = new Vector2(i * (163 * reach + 12 * tremor), i * 29 - 23);
            var c = i == 1 ? Gold : Ice;
            var q = new Vector2(-p.X, -p.Y - 46);
            var b = p + new Vector2(-i * 108, 3 * amp + 30 * tremor);
            var d = q - new Vector2(-i * 108, 3 * amp + 30 * tremor);
            Ribbon(p, b, d, q, 14, A(ArtWisteria, .35f * k), 33);
            Ribbon(p, b, d, q, 5, A(c, k), 33);
            Ribbon(p, b * .7f, d * .7f, q, 2, A(Cream, k), 27);
            ArtBell(p, i * (.16f + .64f * tremor), k);
        }
        ArtFlare(new Vector2(0, -23), 124, 1 - Smooth(.05f, .56f, T), ArtWisteria, 0);
        ArtSpray(new Vector2(0, -23), 22, T, 322, 0, Mathf.Tau, 178, 27, ArtWisteria, Gold);
    }

    private void VanguardFire()
    {
        float k = Fade(T, .045f, .43f);
        float r = 30 + 94 * Ease(T * 2.75f);
        float angle = -.47f;
        var axis = Polar(angle);
        var normal = new Vector2(-axis.Y, axis.X);
        for (int i = 0; i < 4; ++i)
        {
            float a = Mathf.Pi * .5f * i + angle + .91f * (1 - Ease(T * 1.9f));
            Arc(Vector2.Zero, Vector2.One * r, a + .16f, 1.25f, 8, A(ArtLacquer, .76f * k), 0, 13);
            Arc(Vector2.Zero, Vector2.One * (r + 3), a + .16f, 1.25f, 2, A(Gold, k), 0, 13);
            Line(Polar(a, r - 25), Polar(a, r + 26), 2, A(Cream, k));
            for (int j = 1; j < 8; j++)
            {
                var v = Polar(a + j * Mathf.Tau / 32);
                Line(v * (r - 11), v * (r - (j == 4 ? 24 : 17)), 2, A(Gold, k));
            }
        }
        float u = Ease(Phase(0, .53f, T));
        var head = axis * (7 + 220 * u);
        var end = head - axis * 399;
        float alpha = 1 - Smooth(.37f, .75f, T);
        Glow(head - axis * 145, new Vector2(212, 24), A(Vermilion, alpha), angle);
        Line(end, head - 27 * axis, 10, A(ArtLacquer, alpha));
        Line(end, head - 27 * axis, 3, A(Cream, alpha));
        for (int side = -1; side <= 1; side += 2)
        {
            var y = side * normal;
            var barb = head - 72 * axis + y * 24;
            Poly([head, barb, head - 44 * axis], A(side > 0 ? ArtTangerine : Gold, alpha));
            Line(head, barb, 3, A(Cream, alpha));
            for (int j = 0; j < 4; ++j)
            {
                var notch = end + (44 + 16 * j) * axis;
                var vane = notch - axis * 36 + y * 21;
                Quad(notch, vane, vane + axis * 12, notch + axis * 12, A(j == 0 ? Gold : Sakura, alpha));
            }
            var tail = head - 55 * axis;
            Ribbon(tail, tail - 49 * axis + 64 * y, tail - 142 * axis + 13 * y, end + 85 * y,
                13, A(Vermilion, alpha), 18);
        }
        ArtFlare(head, 74, alpha, Gold, angle);
        ArtSpray(Vector2.Zero, 27, T, 402, angle, 2.38f, 264, 42, Vermilion, Cream);
    }

    private void FierceAsFire()
    {
        float k = Fade(T, .052f, .43f);
        float lift = Ease(T * 1.64f);
        float flap = Mathf.Sin(T * 6.7f - .21f);
        var p = new Vector2(0, 79 - 109 * lift - 67 * T * T);
        Glow(p, new Vector2(190, 112), A(Vermilion, k * .69f));
        for (int side = -1; side <= 1; side += 2)
        {
            for (int j = 0; j < 7; j++)
            {
                float g = Phase(.012f * j, 1 - .017f * j, T);
                float v = Fade(g, .08f, .28f);
                float s = Ease(3 * g);
                var a = p + new Vector2(side * 5, 4);
                var b = p + new Vector2(side * (47 + j * 4) * s, -75 + 9 * j);
                var c = p + new Vector2(side * (128 - 5 * j) * s, -26 + 19 * j - 25 * flap);
                var tip = p + new Vector2(side * (211 - j * 15) * s, -76 + j * 33 - (62 - 6 * j) * flap - g * 45);
                Ribbon(a, b, c, tip, 31 + 11 * s, A(ArtLacquer, .92f * v), 12);
                Ribbon(a, b, c, tip, 26, A(Vermilion, v), 12);
                Ribbon(a, b, c, tip, 15, A(ArtTangerine, v), 12);
                Ribbon(a, b, c, tip, j % 2 == 0 ? 6 : 3, A(Gold, v), 12);
                if (j % 2 == 0)
                {
                    var plume = tip + new Vector2(15 * side, -37 * T);
                    Glow(plume, 27, A(Vermilion, v));
                    Petal(plume, 17, -.64f - T * 1.3f, A(Gold, v));
                }
            }
            Ribbon(p + new Vector2(0, -4), p + new Vector2(68 * side, -48),
                p + new Vector2(149 * side, -26), p + new Vector2(229 * side, -132 - 64 * flap), 5, A(Cream, k));
            var tail = p + new Vector2(side * (59 + 27 * flap), 126 + 71 * T);
            Ribbon(p, p + new Vector2(2 * side, 94), tail - new Vector2(6 * side, 32), tail, 31, A(Vermilion, k * .82f));
            Ribbon(p, p + new Vector2(2 * side, 94), tail - new Vector2(6 * side, 32), tail, 9, A(Gold, k));
        }
        var head = p + new Vector2(11, -60);
        Ribbon(p + new Vector2(0, 57), p + new Vector2(44, -35), head - new Vector2(36, 0), head, 41, A(Vermilion, k));
        Ribbon(p + new Vector2(0, 32), p + new Vector2(31, -24), head - new Vector2(25, -3), head, 17, A(Gold, k));
        Ribbon(head + Vector2.Right * 9, head - new Vector2(17, 17), head - new Vector2(24, -4),
            head - new Vector2(48, 34), 13, A(ArtTangerine, k), 12);
        Disc(head, 11, A(Gold, k));
        Poly([head + new Vector2(7, -4), head + new Vector2(28, 7), head + new Vector2(6, 5)], A(Cream, k));
        Disc(head + new Vector2(4, 0), 3, A(ArtLacquer, k));
        ArtFlare(p, 98, 1 - Smooth(.07f, .5f, T), Gold, .17f);
        ArtSpray(new Vector2(0, 87), 38, T, 892, -1.57f, 2.46f, 260, -48, Vermilion, Gold);
    }

    private void ArtBreaker(Vector2 p, float s, float u)
    {
        float k = Fade(u, .09f, .57f);
        var a = p + new Vector2(-191, 108) * s;
        var b = p + new Vector2(-39, 67) * s;
        var c = p + new Vector2(-116, -137 - 48 * Mathf.Sin(u * Mathf.Pi)) * s;
        var crest = p + new Vector2(78 + 36 * u, -101 + 106 * u * u) * s;
        Ribbon(a, b, c, crest, 99 * s, A(ArtIndigo, .78f * k));
        for (int i = 0; i < 6; ++i)
        {
            var offset = new Vector2(-12 * i, -9 * i) * s;
            var rim = crest + new Vector2(-13 * i, -7 * i) * s;
            var mid = b + offset;
            var bend = c + offset;
            var source = a + new Vector2(-5 * i, -2 * i) * s;
            Color ink = i switch { 0 or 5 => ArtFoam, 1 or 4 => Ice, _ => ArtSea };
            Ribbon(source, mid, bend, rim, (i % 2 == 0 ? 17 : 31) * s, A(ink, .87f * k));
            Ribbon(source, mid, bend, rim, 2 * s, A(Cream, k));
            var curl = rim + new Vector2(34 + i * 6, 60 + 19 * Mathf.Sin(i * 3 + u * 10)) * s;
            var hook = rim + new Vector2(-28 + i * 3, 47 + 38 * u) * s;
            Ribbon(rim - new Vector2(61, 19 + 12 * u) * s, rim + new Vector2(57, -11) * s, curl, hook, 20 * s, A(ink, k), 14);
            Ribbon(rim - new Vector2(63, 19 + 12 * u) * s, rim + new Vector2(57, -11) * s, curl, hook, 7 * s, A(ArtFoam, k), 14);
        }
        Glow(crest, 71 * s, A(Ice, k * .72f));
        for (int i = 0; i < 16; i++)
        {
            float t = Phase(.29f * Rand(i + 972), 1, u);
            var spur = new Vector2((24 + Rand(91 + i) * 110) * Ease(t), -53 * t + (Rand(632 + i) * 165) * t * t);
            var pos = crest + (spur - new Vector2(Rand(i + 39) * 123, Rand(144 + i) * 42)) * s;
            float r = s * (2 + Rand(i + 502) * 5);
            Disc(pos, r, A(ArtFoam, k));
            if (i % 4 == 0) Petal(pos + new Vector2(17, -7), 3 * r, i + t * 4, A(Sakura, k));
        }
    }

    private void RollingBarrage()
    {
        float u = Ease(T * 1.38f);
        float k = Fade(T, .09f, .38f);
        var sun = new Vector2(79, -69 * u);
        Glow(sun, 128, A(ArtTangerine, .7f * k));
        Disc(sun, 53 * u, A(Vermilion, .84f * k));
        Arc(sun, Vector2.One * (53 * u + 3), 0, Mathf.Tau, 3, A(Gold, k));
        ArtBreaker(new Vector2(-81 + 102 * u, 63 - 74 * u), 1.12f, T);
        if (T > .12f)
            ArtBreaker(new Vector2(-4 + 110 * u, 82 - 21 * u), .67f, Phase(.12f, 1, T));
        ArtFlare(Vector2.Zero, 99, 1 - Smooth(.04f, .39f, T), Ice, -.3f);
        ArtSpray(new Vector2(-81, 61), 26, T, 860, -.69f, 2.1f, 273, 85, ArtSea, ArtFoam);
    }

    private void SympatheticDetonation()
    {
        float turn = Ease(T * 1.3f);
        float r = 42 + turn * 113;
        float k = Fade(T, .04f, .56f);
        for (int i = 0; i < 3; i++)
        {
            float a = i * Mathf.Tau / 3 - 2.03f + turn * .63f;
            var p = Polar(a, r);
            var q = Polar(a + Mathf.Tau / 3, r);
            float delay = .06f + i * .149f;
            float u = Phase(delay, delay + .64f, T);
            float crack = Smooth(.07f, .72f, u);
            var normal = Polar(a + Mathf.Pi / 3);
            var tangent = new Vector2(-normal.Y, normal.X);
            float bend = 46 * Mathf.Sin(13 * u) * (1 - u);
            for (int j = 0; j < 12; j++)
            {
                float l = j / 12f;
                float h = (j + .96f) / 12;
                if (Mathf.Abs(l - .46f) < crack * .5f) continue;
                var start = p.Lerp(q, l) + normal * (Mathf.Sin(l * Mathf.Pi) * bend);
                var end = p.Lerp(q, h) + normal * (Mathf.Sin(h * Mathf.Pi) * bend);
                Line(start, end, 8, A(ArtLacquer, k));
                Line(start, end, 3, A(j % 2 == 0 ? Rose : Gold, k));
                if (j % 2 == 1)
                {
                    var fold = end - normal * 11 + tangent * 4;
                    var tip = fold - normal * 10 - tangent * 5;
                    Quad(end - tangent * 3, end + tangent * 3, fold + tangent * 3, fold - tangent * 3, A(Cream, k));
                    Quad(fold - tangent * 3, fold + tangent * 3, tip + tangent * 3, tip - tangent * 3, A(Sakura, k));
                }
            }
            var source = p * (1 - Smooth(0, delay + .07f, T));
            Stroke(source, p, .1f, 5, A(ArtWisteria, 0), A(ArtWisteria, k));
            float fuse = 1 - Smooth(0, .34f, u);
            Glow(p, 67, A(Rose, k));
            Blossom(p, 22 + 11 * fuse, a + turn * 2, A(Vermilion, k * fuse));
            Blossom(p, 14 + 7 * fuse, a + turn * 2 + .61f, A(Sakura, k * fuse));
            if (u <= 0 || u >= 1) continue;
            float flare = Fade(u, .051f, .21f);
            Ring(p, 9 + 81 * Ease(u), 6 * (1 - u), A(Rose, flare));
            ArtFlare(p, 101, flare, ArtWisteria, a);
            ArtSpray(p, 18, u, 166 * i + 3, a, Mathf.Tau, 110, 25, Rose, Cream);
        }
        ArtFlare(Vector2.Zero, 128, 1 - Smooth(.05f, .48f, T), Rose, -.19f);
    }

    private void TwinMountStrike()
    {
        bool reverse = Hit % 2 != 0;
        var edge = reverse ? Ice : Sakura;
        var rim = reverse ? ArtSea : Rose;
        float angle = reverse ? .68f : -.68f;
        var x = Polar(angle);
        var y = new Vector2(-x.Y, x.X);
        float k = Fade(T, .038f, .26f);
        float slash = Ease(T * 3.34f);
        float erode = Smooth(.23f, .97f, T);
        for (int i = -1; i <= 1; i += 2)
        {
            var center = y * (i * (11 + erode * 54));
            var a = center + x * (-233 + 165 * erode) - 65 * y;
            var b = center + x * -92 + 42 * y;
            var c = center + x * 114 + 13 * y;
            var d = center + x * (39 + slash * 187 + i * 19) - 84 * y;
            Ribbon(a, b, c, d, 43, A(Ink, .68f * k), 23);
            Ribbon(a, b, c, d, 32, A(rim, k), 23);
            Ribbon(a, b, c, d, 17, A(edge, k), 23);
            Ribbon(a, b, c, d, 7, A(Cream, k), 23);
            var trim = y * i * (18 + 12 * T);
            Ribbon(a, b + trim, c + trim, d, 2, A(Gold, k));
            ArtFlare(center + x * (183 * slash) - y * (42 * slash), 66, 1 - Smooth(.07f, .57f, T), edge, angle);
        }
        for (int i = 0; i < 16; ++i)
        {
            var pos = x * (Rand(i + 300) * 341 - 174 + T * 78) + y * ((i % 2 == 0 ? 1 : -1) * (23 + Rand(i + 139) * 95 * Ease(T)));
            Petal(pos, 6 + 9 * Rand(i + 491), angle + i + 5 * T, A(i % 4 == 0 ? Cream : edge, k));
        }
        ArtSpray(Vector2.Zero, 24, T, 593 + Hit, angle, 1.6f, 222, 52, rim, Cream);
    }
}
