using Godot;
using static Godot.Mathf;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

internal sealed partial class NagatoInk
{
    private static readonly Color RiteGarnet = new("811933");
    private static readonly Color RiteIndigo = new("334479");
    private static readonly Color RiteTurquoise = new("1badbe");
    private static readonly Color RiteAmber = new("ff914e");
    private static readonly Color RiteLilac = new("b58eff");

    private void EightfoldKagura()
    {
        float open = Ease(Phase(.04f, .46f, T));
        float part = Smooth(.51f, .94f, T);
        float light = Fade(T, .19f, .56f);
        for (int side = -1; side <= 1; side += 2)
        {
            var pin = new Vector2(side * (50 + 33 * open + 68 * part), 117 - 43 * open - 44 * part);
            var tilt = -.11f + .28f * open + .11f * Sin(7 * T) + .6f * part;
            var sweep = .065f + 1.39f * open;
            var radius = 140 + 21 * open;
            Vector2 Ray(float p) => Polar(-Pi / 2 + side * (tilt + sweep * p));
            Vector2 Leaf(float p, float r) => pin + Ray(p) * (r * radius);
            Glow(Leaf(.47f, .76f), 142, A(Rose, light * .59f));
            for (int i = 0; i < 8; i++)
            {
                float p = i / 8f;
                float q = p + .125f;
                var silk = (i & 1) == 0 ? RiteGarnet : Vermilion;
                Quad(Leaf(p, .36f), Leaf(p, 1), Leaf(q, 1), Leaf(q, .36f), A(silk, light));
                Quad(Leaf(p, .43f), Leaf(p, .51f), Leaf(q, .51f), Leaf(q, .43f), A(Rose, .8f * light));
                Quad(Leaf(p, .87f), Leaf(p, .98f), Leaf(q, .98f), Leaf(q, .87f), A((i & 1) == 0 ? Gold : Cream, light));
                Line(Leaf(p, .82f), Leaf(q, .82f), 1.65f, A(Gold, light));
                Line(Leaf(p, 1), Leaf(q, 1), 3, A(Cream, light));
                Line(pin, Leaf(p, 1), 2, A(Gold, light));
                if ((i & 1) == 0)
                    Blossom(Leaf(q, .67f), open * 10, p + T, A(Cream, light));
                var flight = Phase(.25f + p * .17f, .88f + p * .12f, T);
                var petal = Leaf(q, 1 + flight * .41f) + new Vector2(side * 18, -57) * flight;
                Petal(petal, 14, i + flight * 5, A(i % 3 == 0 ? Gold : Sakura, Fade(flight)));
            }
            Line(pin, Leaf(1, 1), 5, A(Gold, light));
            float shimmer = Phase(.17f, .62f, T);
            Star(Leaf(shimmer, .93f), 39, A(Cream, Fade(shimmer)), T);
            var curl = new Vector2(-side * (104 + 54 * part), 96 - 36 * Sin(9 * T));
            for (int j = 0; j < 2; j++)
            {
                float y = j * 26;
                var end = curl + new Vector2(-side * j * 32, y);
                Ribbon(pin, pin + new Vector2(-side * 31, 132 - y), new Vector2(0, 51 + y), end,
                    j == 0 ? 13 : 3, A(j == 0 ? Vermilion : Gold, light));
            }
            Disc(pin, 10, A(Ink, light));
            Disc(pin, 7, A(Gold, light));
            Star(pin, 17, A(Cream, light), T);
        }
    }

    private void CalamityPurification()
    {
        float span = Ease(Phase(0, .32f, T));
        float lift = Smooth(.56f, 1, T);
        float alpha = Fade(T, .16f, .53f);
        Vector2 Cord(float x) => new(x * (80 + 148 * span), -128 - 55 * x * x - 35 * lift + 8 * Sin(10 * T + x));
        for (int i = 0; i < 30; i++)
        {
            float u = i / 15f - 1;
            var a = Cord(u);
            var b = Cord(u + 1 / 15f);
            Line(a, b, 14, A(RiteGarnet, alpha));
            Line(a, b, 8, A(Vermilion, alpha));
            Line(a + new Vector2(1, 6), b - new Vector2(1, 6), 4, A(Gold, alpha));
        }
        for (int i = -3; i <= 3; i++)
        {
            float x = i * .3f;
            var p = Cord(x);
            float h = Ease(Phase(.06f + Abs(x) * .13f, .41f, T));
            var d = Polar(1.57f + .32f * Sin(T * 11 + i), h * (13 + 13 * Abs(x)));
            var w = new Vector2(d.Y, -d.X) * .61f;
            for (int k = 0; k < 3; k++)
            {
                var f = p + d + w * .63f;
                Quad(p - w * .8f, p + w * .4f, f + w * .4f, f - w * .8f, A(k == 1 ? Ice : Cream, alpha));
                p = f - w * .96f;
            }
        }
        for (int s = -1; s <= 1; s += 2)
        {
            var c = Cord(.71f * s);
            var d = Polar(Pi * .5f - s * (.13f + .14f * Sin(9 * T))) * Ease(Phase(.07f, .38f, T));
            var w = new Vector2(d.Y, -d.X);
            Vector2 Paper(float x, float y) => c + x * w + y * d;
            Glow(Paper(0, 125), new Vector2(64, 160), A(Rose, alpha * .86f));
            Quad(Paper(-24, 28), Paper(24, 28), Paper(24, 193), Paper(-24, 193), A(RiteGarnet, alpha));
            Quad(Paper(-22, 30), Paper(22, 30), Paper(22, 190), Paper(-22, 190), A(Cream, alpha));
            Line(Paper(0, 0), Paper(0, 45), 4, A(Vermilion, alpha));
            for (int j = -1; j <= 1; j += 2)
                Line(Paper(17 * j, 35), Paper(17 * j, 185), 1.6f, A(Vermilion, alpha));
            Blossom(Paper(0, 63), 13 * d.Length(), T, A(Vermilion, alpha));
            for (int j = 0; j < 3; j++)
            {
                float y = 89 + 19 * j;
                Line(Paper(-10, y + 2), Paper(10, y - 2), 4, A(RiteGarnet, alpha));
                Line(Paper(4, y - 7), Paper(-3, y + 11), 2, A(RiteGarnet, alpha));
            }
            Quad(Paper(-12, 150), Paper(12, 150), Paper(12, 174), Paper(-12, 174), A(Vermilion, alpha));
            Star(Paper(0, 162), 26, A(Cream, alpha));
            for (int j = 0; j < 16; j++)
            {
                float u = Phase(.32f + .24f * Rand(j), 1, T);
                var at = Paper(0, 56 + Rand(j + 41) * 121) + new Vector2(s * (Rand(117 + j) - .45f) * 180, 142) * u;
                var v = Polar(j + 8 * u, 3 + 6 * Rand(j + 9));
                var r = v.Orthogonal() * .54f;
                Quad(at - v, at + r, at + v, at - r, A(j % 3 > 0 ? Cream : Gold, Fade(u)));
            }
        }
        Glow(Cord(0), new Vector2(258, 32), A(Gold, .77f * Fade(Phase(.16f, .67f, T))));
    }

    private void SoulWelcoming()
    {
        for (int i = 0; i < 3; i++)
        {
            float side = i == 1 ? -1 : 1;
            float u = Phase(.05f * i, .9f + .05f * i, T);
            float scale = i == 2 ? .57f : i == 0 ? .84f : 1f;
            var c = new Vector2(side * (145 + 12 * Sin(6 * u + i) + (i == 2 ? 53 : 0)),
                89 - 129 * Ease(u) - 93 * u * u + (i == 0 ? 77 : 0));
            float a = Fade(u, .25f, .6f);
            Vector2 Lamp(float x, float y) => c + new Vector2(x, y).Rotated(.09f * Sin(i + u * 7)) * scale;
            Glow(c, 108 * scale, A(RiteAmber, a));
            for (int k = -6; k < 6; k++)
            {
                float wi = 28 - .35f * k * k;
                float wj = 28 - .35f * (k + 1) * (k + 1);
                float y = k * 7;
                Quad(Lamp(-wi, y), Lamp(wi, y), Lamp(wj, y + 7), Lamp(-wj, y + 7),
                    A(Cream.Lerp(RiteAmber, Abs(k) / 6f), a));
                Line(Lamp(-wi, y), Lamp(wi, y), 1.6f, A(RiteGarnet, a * .66f));
            }
            for (int j = -1; j <= 1; j += 2)
            {
                Line(Lamp(-19, 43 * j), Lamp(19, 43 * j), 8 * scale, A(Ink, a));
                Line(Lamp(-19, 40 * j), Lamp(19, 40 * j), 2, A(Gold, a));
            }
            Arc(Lamp(0, -44), new Vector2(14, 17) * scale, Pi, Pi, 2, A(Gold, a), 0, 14);
            Blossom(c, 16 * scale, T * .42f, A(Vermilion, a));
            Line(Lamp(0, 46), Lamp(0, 55), 3, A(Gold, a));
            Stroke(Lamp(0, 55), Lamp(7 * Sin(9 * u), 79), 4, 12 * scale, A(Vermilion, a), A(Rose, a * .5f));
        }
        for (int i = 0; i < 9; i++)
        {
            float u = Phase(.27f * Rand(i + 37), .75f + .25f * Rand(i), T);
            float s = (i & 1) == 0 ? -1 : 1;
            float angle = 5 * u + i * 1.7f;
            float size = 6 + 7 * Rand(i + 11);
            float alpha = Fade(u, .19f, .5f);
            var p = new Vector2(s * (124 + Cos(angle) * 82), 152 - u * (222 + i * 12));
            var tail = p + new Vector2(Sin(angle * 2) * 21, 42 + size * 2);
            Glow(p, size * 3.8f, A(RiteTurquoise, alpha));
            Ribbon(p - Vector2.Down * size, p + new Vector2(Cos(angle) * 28, 24),
                tail - new Vector2(Sin(angle) * 32, 14), tail, size * 1.5f, A(Jade, alpha * .77f), 12);
            Disc(p, size, A(Jade, alpha));
            Disc(p - Vector2.Down * 1.7f, size * .69f, A(Cream, alpha));
            Star(p, 1.8f * size, A(Ice, alpha), angle);
        }
    }

    private void SixfoldPurification()
    {
        float bloom = Ease(Phase(0, .42f, T));
        float radiate = Smooth(.55f, 1, T);
        float angle = .86f * bloom + .54f * T + .67f * radiate - 1.09f;
        float envelope = Fade(T, .27f, .53f);
        float radius = 239 - 79 * bloom + 72 * radiate;
        float pulse = Fade(Phase(.27f, .68f, T), .24f, .29f);
        for (int i = 0; i < 6; i++)
        {
            float a = i * Tau / 6 + angle;
            float life = Phase(.028f * i, .92f + i * .016f, T);
            float g = Fade(life, .19f, .63f);
            float lean = a + .78f + .74f * (1 - bloom) - .65f * radiate;
            var jewel = Polar(a, radius);
            var tone = i % 2 == 0 ? RiteLilac : Jade;
            var side = tone.Lerp(RiteIndigo, .6f);
            var axis = Polar(lean);
            var up = Polar(lean - Pi / 2);
            Vector2 Comma(float x, float y) => jewel + (axis * x + up * y) * (.72f + .28f * bloom);
            float span = .77f * bloom;
            Arc(Vector2.Zero, Vector2.One * radius, a - span, span, 2.4f, A(Gold, g), 0, 18);
            Arc(Vector2.Zero, Vector2.One * (radius + 31), a - span, span, 1.6f, A(tone, g), 0, 18);
            var tip = Polar(a + Pi / 6, radius + 36 + 20 * pulse);
            var basePoint = Polar(a + Pi / 6, radius + 6);
            for (int s = -1; s <= 1; s += 2)
            {
                var point = Polar(a + Pi / 6 + s * .094f, radius + 21);
                Line(point, tip, 2, A(Cream, envelope));
                Line(point, basePoint, 2, A(tone, envelope));
            }
            Star(tip, 12 + 15 * pulse, A(Cream, envelope), a);
            Glow(jewel, 74 + 21 * pulse, A(tone, g * .8f));
            Disc(jewel, 21, A(Ink, g));
            Disc(jewel, 19, A(side, g));
            Ribbon(Comma(11, -13), Comma(-13, -22), Comma(-27, 18), Comma(19, 40), 24, A(side, g), 16);
            Disc(Comma(2, 2), 16, A(tone, g));
            Ribbon(Comma(14, 5), Comma(-5, -24), Comma(-26, 21), Comma(19, 40), 18, A(tone, g), 16);
            Arc(jewel, Vector2.One * 17, lean - 1.9f, 2, 3, A(Cream, g), 0, 12);
            Disc(Comma(4, -1), 7, A(Ink, g));
            Disc(Comma(4, -1), 3, A(Gold, g));
            Star(Comma(2, 14), 23, A(Cream, g * pulse), a);
            Stroke(Polar(a, radius - 25), Polar(a, radius - 61), 5, 0, A(tone, pulse), A(Cream, 0));
        }
    }

    private void RiteCrane(Vector2 origin, float facing, float size, float turn, float beat, Color paper, float alpha)
    {
        Vector2 Fold(float x, float y) => origin + new Vector2(x * facing, y).Rotated(turn * facing) * size;
        var ink = paper.Lerp(RiteGarnet, .57f);
        var neck = Fold(.74f, -.62f);
        var beak = Fold(1.06f, -.32f);
        var head = Fold(.65f, -.4f);
        var tail = Fold(-1.13f, -.32f);
        var left = Fold(-.44f, .11f);
        var keel = Fold(-.02f, .37f);
        var right = Fold(.39f, .13f);
        var breast = Fold(.12f, -.1f);
        var farWing = Fold(.13f - .24f * beat, -.52f - .72f * beat);
        var nearWing = Fold(-.95f + .36f * beat, .64f - 1.65f * beat);
        Poly([left, farWing, right], A(ink, alpha));
        Poly([farWing, Fold(-.15f, -.07f), right], A(paper, alpha));
        Poly([left, tail, keel], A(ink, alpha));
        Poly([tail, Fold(-.18f, -.11f), keel], A(paper, alpha));
        Poly([breast, neck, right], A(paper, alpha));
        Poly([neck, head, beak], A(Gold, alpha));
        Poly([left, breast, right, keel], A(ink, alpha));
        Poly([nearWing, left, keel], A(paper.Lerp(RiteGarnet, .26f), alpha));
        Poly([nearWing, breast, right], A(paper.Lerp(Vermilion, .48f), alpha));
        Poly([nearWing, right, keel], A(paper.Lerp(Cream, .47f), alpha));
        Line(nearWing, keel, 1.6f, A(Gold, alpha));
        Line(keel, right, 1.7f, A(Cream, alpha));
        Line(right, neck, 1.6f, A(Cream, alpha));
        if (size < 28)
            return;

        Line(tail, left, 2, A(Gold, alpha));
        Line(farWing, right, 2, A(Cream, alpha));
        Line(neck, beak, 1.7f, A(Cream, alpha));
        Line(nearWing, right, 2, A(Cream, alpha));
        var glint = nearWing.Lerp(right, Phase(.22f, .7f, T));
        Glow(nearWing, 28, A(Rose, .73f * alpha));
        Star(glint, 27, A(Cream, alpha), turn);
        Star(neck, 15, A(Gold, alpha));
    }

    private void ThousandfoldLitany()
    {
        for (int k = 0; k < 2; k++)
        {
            float s = k == 1 ? -1 : 1;
            var from = new Vector2(47 * s, 137);
            var far = new Vector2(272 * s, 105);
            var high = new Vector2(212 * s, -173 - 70 * k);
            var to = new Vector2(-129 * s, -142 - 80 * k);
            Vector2 Route(float t) => from.BezierInterpolate(far, high, to, t);
            Ribbon(from, far, high, to, 2.5f, A(Gold, .63f * Fade(T, .26f, .49f)));
            for (int i = 0; i < 6; i++)
            {
                float seed = Rand(k * 17 + i);
                float t = Phase(.03f + i * .055f, .71f + i * .056f, T);
                if (t <= 0 || t >= 1)
                    continue;
                float alpha = Fade(t, .17f, .65f);
                var p = Route(t) + new Vector2(s * ((i % 2 == 0 ? 68 : -49) + 28 * (seed - .5f)), 31 * (Rand(i + 6) - .5f));
                float wing = Sin(t * 13 + seed * 4);
                float size = 10 + 14 * seed;
                var paper = (i + k) % 3 == 0 ? Gold : Sakura;
                Glow(p, size * 1.85f, A(Rose, alpha * .58f));
                RiteCrane(p, -s, size, -.48f + .37f * t, .61f + wing * .38f, paper, alpha);
            }
            float u = Phase(.078f * k, .92f + .08f * k, T);
            float a = Fade(u, .22f, .66f);
            float sizeNear = (k == 0 ? 55 : 46) * (.58f + .42f * Sin(Pi * u));
            var center = Route(u);
            var trail = Route(Max(0, u - .38f));
            var bend = Route(Max(0, u - .17f));
            var curve = Route(Max(0, u - .08f));
            Ribbon(trail, bend, curve, center, 19, A(Rose, a * .65f));
            Ribbon(trail, bend, curve, center, 5, A(Gold, a));
            for (int j = 1; j <= 7; j++)
            {
                float f = j / 8f;
                var spark = Route(Max(0, u - .37f * f)) + Polar(j + 9 * u, 9 + 18 * f);
                Star(spark, 18 - 10 * f, A(Cream, a * (1 - f)), u);
            }
            Glow(center, 91, A(Rose, .67f * a));
            RiteCrane(center, -s, sizeNear, -.47f + .39f * u, .68f + .32f * Sin(14 * u + k),
                k == 0 ? Cream : Sakura, a);
        }
    }

    private void ClimbMountNiitaka()
    {
        float a = Fade(T, .17f, .62f);
        float sun = Ease(Phase(.07f, .53f, T));
        float shine = Fade(Phase(.28f, .75f, T));
        var crest = new Vector2(24, -118 - 63 * sun - 9 * T);
        Glow(crest, 102, A(RiteAmber, .82f * a));
        Disc(crest, 39 * sun, A(Vermilion, a));
        Disc(crest, 32 * sun, A(RiteAmber, a));
        for (int i = 0; i < 13; i++)
        {
            float angle = Pi + .24f * i;
            Stroke(crest + Polar(angle, 42), crest + Polar(angle, 82 + 21 * Rand(i + 32)), 4.7f, .4f,
                A(Gold, shine), A(RiteAmber, 0));
        }
        float open = Ease(Phase(.02f, .36f, T));
        Vector2 Peak(float x, float y) => new(x * (.76f + .24f * open), -105 + (y + 105) * open - 21 * Smooth(.56f, 1, T));
        ReadOnlySpan<Vector2> ridge =
        [
            Peak(-256, -89), Peak(-180, -127), Peak(-157, -122), Peak(-116, -148),
            Peak(-98, -144), Peak(-42, -179), Peak(-31, -175), Peak(-16, -192),
            Peak(56, -144), Peak(72, -153), Peak(126, -135), Peak(164, -141), Peak(250, -91)
        ];
        for (int i = 0; i < ridge.Length - 1; i++)
        {
            var p = ridge[i];
            var q = ridge[i + 1];
            var foot = Peak(p.X * .81f, -91 + 18 * Rand(16 + i));
            var shadow = Peak(q.X * .81f, -91 + 18 * Rand(17 + i));
            Quad(p, q, shadow, foot, A(i % 2 == 0 ? RiteIndigo : Ink, a));
            var tip = p.Lerp(foot, .4f + .38f * Rand(i + 3));
            Poly([p, q, tip], A(i % 2 == 0 ? Ice : RiteLilac, a));
            Poly([p, q, q.Lerp(tip, .56f) + new Vector2(-11, 2)], A(Cream, a));
            Line(p, q, 2, A(Gold, a));
        }
        Glow(crest + new Vector2(12, 29), new Vector2(220, 23), A(Gold, shine));
        for (int i = 0; i < 9; i++)
        {
            float s = i % 2 == 0 ? -1 : 1;
            float t = Phase(.03f * i, .79f + .025f * i, T);
            var p = Peak(s * (30 + Rand(i) * 97 + 88 * t), -79 - 43 * Rand(12 + i));
            float w = 39 + Rand(i * 33) * 62;
            Glow(p, new Vector2(w, 10), A(Ice, .68f * Fade(t)));
            Ribbon(p - new Vector2(w, -3), p - new Vector2(12, 9), p + new Vector2(21, 6),
                p + new Vector2(w, -7), 6, A(i % 3 == 0 ? Gold : Cream, Fade(t)), 10);
        }
        Star(Peak(-16, -192), 45, A(Cream, shine), .12f + T * .4f);
        for (int i = 0; i < 18; i++)
        {
            float t = Phase(Rand(i + 57) * .29f, 1, T);
            var p = new Vector2((i % 2 == 0 ? 1 : -1) * (107 + Rand(i + 9) * 84 - 47 * t), 115 - 257 * t);
            Stroke(p + new Vector2(-9, 36), p, .6f, 2, A(Ice, 0), A(Gold, Fade(t)));
        }
    }

    private void EveningCalm()
    {
        float a = Fade(T, .24f, .6f);
        float dusk = Ease(Phase(.03f, .43f, T));
        var moon = new Vector2(-133 + 24 * T, -91 - 57 * dusk - 28 * T);
        float r = 36 * dusk;
        var tide = new Vector2(moon.X - 7, 76);
        Glow(moon.Lerp(tide, .56f), new Vector2(88, 201), A(RiteIndigo, a * .74f), .09f);
        Glow(tide, new Vector2(142, 45), A(RiteLilac, a * .46f));
        for (int s = -1; s <= 1; s += 2)
        {
            var shore = new Vector2(s * (199 - 27 * dusk + 14 * T), 81);
            Glow(shore, new Vector2(121, 38), A(RiteTurquoise, .41f * a));
            Vector2 Cape(float x, float h) => shore + new Vector2(s * x, -h * dusk);
            for (int j = 1; j <= 4; j++)
            {
                float x = j * 23 - 69;
                float h = (18 + 49 * Rand(j + 37 * s)) * (s == 1 ? .56f : 1);
                var peak = Cape(x, h);
                var slope = Cape(x - 26 - j * 6, 0);
                Poly([slope, peak, Cape(x + 34, 0)], A(RiteIndigo, a * .76f));
                Poly([slope, peak, Cape(x + 4, 0)], A(RiteLilac, a * .21f));
                Stroke(slope, peak, .25f, 1.8f, A(Ice, 0), A(Ice, a * .77f));
            }
            Ribbon(Cape(-114, 0), Cape(-53, 3), Cape(54, -4), Cape(107, 0), 3, A(Ice, a * .86f));
        }
        for (int i = 0; i < 6; i++)
        {
            var mist = moon.Lerp(tide, .22f + i * .12f) + new Vector2(39 * Sin(i * 5 + T * 3), 0);
            Glow(mist, new Vector2(72, 9), A(RiteLilac, .36f * a));
            Ribbon(mist - new Vector2(62, 2), mist - new Vector2(31, 5), mist + new Vector2(19, 7),
                mist + new Vector2(48, 1), 2, A(Ice, .63f * a), 10);
        }
        Glow(moon, 94, A(RiteLilac, a * .73f));
        Disc(moon, r, A(RiteIndigo, a * .77f));
        Arc(moon, Vector2.One * r, 0, Tau, 1.8f, A(Cream, a * .78f));
        for (int k = 0; k < 23; k++)
        {
            float u = k / 23f;
            float v = (k + 1) / 23f;
            var p = moon + Polar(.45f + u * 3.96f, r);
            var q = moon + Polar(.45f + v * 3.96f, r);
            var n = Polar(2.43f, 18 * dusk);
            Quad(p, q, q - n * Sin(v * Pi), p - n * Sin(u * Pi), A(Cream, a));
        }
        Star(moon + Polar(.45f, r), 19, A(Gold, a), T);
        for (int i = 0; i < 21; i++)
        {
            float f = Rand(i + 16);
            float y = 86 + 84 * f;
            float x = (Rand(i + 3) - .5f) * 353 + 23 * Sin(T * 4 + i);
            var p = new Vector2(x, y);
            float w = dusk * (37 + Rand(i + 88) * 77);
            Ribbon(p - new Vector2(w, 0), p - new Vector2(23, 3), p + new Vector2(28, 2), p + new Vector2(w, 0),
                3 + 3 * f, A(i % 3 == 0 ? Ice : RiteTurquoise, a * .8f), 9);
            var shimmer = new Vector2(moon.X + f * 27 + 18 * Sin(10 * T + i), y);
            Glow(shimmer, new Vector2(58 - 30 * f, 4), A(Gold, a * .87f));
        }
        var boat = new Vector2(192 - 111 * T, 97 + 5 * Sin(9 * T));
        Vector2 Ship(float x, float y) => boat + new Vector2(x, y).Rotated(.054f * Cos(7 * T));
        Glow(boat, new Vector2(101, 30), A(Ice, a * .58f));
        Quad(Ship(-54, -8), Ship(62, -12), Ship(40, 6), Ship(-34, 8), A(Ink, a));
        Line(Ship(-54, -8), Ship(62, -12), 3, A(Cream, a));
        Line(Ship(2, -7), Ship(2, -87), 3, A(Gold, a));
        Poly([Ship(-40, -17), Ship(-3, -82), Ship(-3, -21)], A(Cream, a));
        Poly([Ship(7, -77), Ship(44, -19), Ship(7, -22)], A(Vermilion, a));
        Blossom(Ship(-15, -37), 9, -.27f, A(Vermilion, a));
        for (int i = 0; i < 4; i++)
            Line(Ship(6, -29 - 10 * i), Ship(37 - 6 * i, -27 - 10 * i), 1.2f, A(RiteGarnet, a));
        Ribbon(Ship(-32, 9), Ship(-2, 15), Ship(42, 4), Ship(112, 9), 4, A(Cream, a));
        for (int i = 0; i < 14; i++)
        {
            float t = Phase(Rand(i + 36) * .45f, 1, T);
            var p = new Vector2((i % 2 == 0 ? 1 : -1) * (101 + Rand(i + 4) * 102) - 48 * t, 126 - 260 * Rand(i));
            Star(p, 4 + Rand(i + 6) * 10, A(i % 2 == 0 ? Ice : Cream, Fade(t, .34f, .38f)), .3f * T);
        }
    }

    private void WindCycle()
    {
        static float WindLight(Vector2 p) => .16f + .68f * Max(Smooth(58, 115, Abs(p.X)), Smooth(20, 78, p.Y));
        for (int i = 0; i < 4; i++)
        {
            float t = Phase(i * .044f, .78f + i * .067f, T);
            float angle = 2.6f * i + 8 * t - 1.1f * t * t;
            float a = Fade(t, .21f, .49f);
            var tone = i % 2 == 0 ? Jade : Ice;
            var center = new Vector2(6 * Cos(i), 119 - (i * 32 + 102) * t);
            float tilt = -.28f + .46f * Sin(i * 3 + t * 4);
            float span = 4.7f * Ease(t * 2);
            Vector2 Wind(float u, float n = 0) =>
                center + (Polar(angle + u) * new Vector2(167 + i * 17 + n, 46 + n * .32f)).Rotated(tilt);
            for (int j = 0; j < 21; j++)
            {
                float p = j / 21f;
                float q = p + 1 / 21f;
                var start = Wind((p - 1) * span);
                var end = Wind((q - 1) * span);
                float lead = a * p * WindLight(start);
                float trail = a * q * WindLight(end);
                Stroke(start, end, Sin(p * Pi) * 14, Sin(q * Pi) * 14, A(tone, lead), A(Cream, trail));
                Stroke(Wind((p - 1) * span, 13), Wind((q - 1) * span, 13), 1.9f, 1.9f, A(tone, lead), A(tone, trail));
            }
            for (int j = 0; j < 8; j++)
            {
                var leaf = Wind(-.55f * j, 49 * Sin(i + j * 4));
                var axis = Polar(angle + j, 8 + 6 * Rand(i * 8 + j));
                var rib = axis.Orthogonal() * .45f;
                Poly([leaf - axis, leaf + rib, leaf + axis], A(tone, a));
                Poly([leaf - axis, leaf - rib, leaf + axis], A(RiteTurquoise, a));
                Line(leaf - axis, leaf + axis, 1.5f, A(Cream, a));
            }
            Glow(Wind(0), 33, A(tone, a));
        }
        float life = Fade(T, .27f, .55f);
        float swing = Sin(13 * T);
        var bell = new Vector2(124 + 26 * swing, -94 - 38 * T);
        Vector2 Bell(float x, float y) => bell + new Vector2(x, y).Rotated(.29f * swing);
        Glow(bell, 61, A(Jade, life));
        Line(Bell(0, -34), new Vector2(124, -195), 3, A(Gold, life));
        Disc(bell, 30, A(RiteIndigo, .67f * life));
        Arc(bell, Vector2.One * 31, 2.5f, 4.44f, 3, A(Ice, life));
        Arc(bell, Vector2.One * 26, 3.27f, 1.08f, 5, A(Cream, life));
        Arc(Bell(0, 20), new Vector2(25, 6), 0, Tau, 3, A(Jade, life), .29f * swing, 18);
        Blossom(Bell(5, -4), 11, T, A(Sakura, life));
        Disc(Bell(0, 21), 6, A(Gold, life));
        var hook = Bell(19 * swing, 49);
        var length = Polar(1.53f - .41f * Sin(14 * T - .68f), 76);
        var w = length.Orthogonal() * .136f;
        Line(Bell(0, 24), hook, 2, A(Cream, life));
        Quad(hook - w, hook + w, hook + w + length, hook - w + length, A(Vermilion, life));
        Line(hook + w, hook + w + length, 2, A(Gold, life));
        for (int i = 0; i < 3; i++)
            Petal(hook + length * (.26f + i * .21f), 11, T + i * .4f, A(Cream, life));
        Star(Bell(-19, -20), 26, A(Cream, life), T);
    }
}
