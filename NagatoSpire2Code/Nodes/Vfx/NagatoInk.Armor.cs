using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

internal sealed partial class NagatoInk
{
    private static readonly Color ArmorBlue = new("388bdc");
    private static readonly Color ArmorSteel = new("223c69");
    private static readonly Color ArmorTeal = new("108ba5");
    private static readonly Color ArmorLacquer = new("8d1831");

    private void ArmorSparks(Vector2 center, float u, float direction, float spread, float reach, Color tint, int count)
    {
        if (u is <= 0 or >= 1)
            return;
        for (int i = 0; i < count; i++)
        {
            float t = Sat((u - .14f * Rand(i + 50)) * 1.18f);
            var drift = Polar(direction + spread * (Rand(i + 92) - .5f), reach * (.29f + .71f * Rand(i + 15)));
            var p = center + drift * Ease(t) + new Vector2(0, t * t * reach * .42f);
            float alpha = Fade(t, .04f, .28f);
            Stroke(p - drift * (.32f * (1 - t)), p, 0, 2.8f, A(tint, 0), A(Cream, alpha));
            Glow(p, 7 + 6 * Rand(i + 11), A(tint, alpha));
        }
    }

    private void EmergencyPlating()
    {
        float pulse = Fade(Phase(.18f, .53f, T), .2f, .28f);
        float loss = Smooth(.55f, 1, T);
        for (int i = 4; i >= 0; i--)
        {
            float u = Phase(.026f * i, .88f + .026f * i, T);
            float a = Fade(u, .12f, .6f);
            float gap = 1 - Ease(u * 4);
            float y = (i - 2) * (39 + 45 * gap);
            var p = new Vector2(127 - .0025f * y * y + gap * 86 - 40 * loss, y + 16 + loss * 48);
            var d = new Vector2(50, -y * .072f).Rotated(gap * .43f);
            var v = new Vector2(-d.Y, d.X) * .49f;
            var tip = p + d * 1.17f;
            var foot = p - d;
            Glow(p, new Vector2(91, 52), A(ArmorBlue, .66f * a));
            Poly([foot - v * .6f, p - v, p + d * .83f - v, tip, p + d * .83f + v, p + v, foot + v * .6f], A(Ink, .92f * a));
            Quad(foot, p - v, p + d * .8f - v, tip, A(ArmorBlue, a));
            Quad(foot, tip, p + d * .8f + v, p + v, A(ArmorSteel, a));
            Line(p - v, p + d * .83f - v, 3, A(Ice, a));
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Stroke(tip, p + d * .83f + sign * v, 6, 2, A(Cream, a), A(Gold, a));
                Line(p - d * .48f + sign * v * .66f, p - d * .28f - sign * v * .7f, 5, A(Vermilion, a));
                Disc(p + d * .26f + sign * v * .5f, 2.4f, A(Cream, a));
            }
            Star(tip, 11 + 18 * pulse, A(Ice, a * (.28f + pulse)));
            ArmorSparks(tip, Phase(.22f + .03f * i, .8f + .03f * i, T), y * .012f, 1.85f, 82, Ice, 5);
        }
        var bolt = new Vector2(139, -98 + 240 * Phase(.21f, .52f, T));
        Glow(bolt, new Vector2(84, 18), A(Ice, pulse));
        Star(bolt, 37, A(Cream, pulse));
    }

    private void AllOrNothingArmor()
    {
        float a = Fade(T, .13f, .68f);
        float flash = Fade(Phase(.29f, .54f, T), .13f, .22f) + Fade(Phase(.54f, .86f, T), .13f, .22f);
        var prow = new Vector2(0, 53 + 80 * (1 - Ease(Phase(.025f, .33f, T))) + 38 * Smooth(.68f, 1, T));
        var water = prow + new Vector2(0, 81);
        Glow(water, new Vector2(211, 51), A(ArmorBlue, a));
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 2; i >= 0; i--)
            {
                float t = Phase(.05f * i, .29f + .05f * i, T);
                float gap = 1 - Ease(t) + Smooth(.73f - .048f * i, 1, T);
                float k = a * Smooth(0, .41f, t);
                var offset = new Vector2(side * (53 + 27 * i), 22 - 33 * i) * gap;
                var left = prow + new Vector2(side * i * 68, -8 * i - 11 * i * i) + offset;
                var right = left + new Vector2(side * 68, -19 - 22 * i);
                var foot = water + new Vector2(side * i * 57, -13 * i - 10 * i * i) + offset;
                var end = foot + new Vector2(side * 57, -23 - 20 * i);
                var deck = new Vector2(-side * 9, -13);
                var seam = left.Lerp(foot, .67f);
                var corner = right.Lerp(end, .67f);
                Quad(left, right, right + deck, left + deck, A(ArmorTeal, k));
                Quad(left, right, corner, seam, A(ArmorSteel, k));
                Poly([left, right, seam], A(ArmorBlue, .5f * k));
                Quad(seam, corner, end, foot, A(side == 1 ? Vermilion : ArmorLacquer, k));
                Line(right, end, 4, A(Ink, k));
                Line(foot, end, 3, A(Gold, k));
                Line(seam, corner, 5, A(Ink, k));
                Line(left + deck, right + deck, 2, A(Ice, k));
                Stroke(left, right, 6, 3, A(Cream, k), A(Gold, k));
                for (int j = 0; j < 3; j++)
                {
                    float pos = .17f + j * .31f;
                    var rivet = left.Lerp(right, pos).Lerp(seam.Lerp(corner, pos), .45f);
                    Disc(rivet, 6, A(Ink, k));
                    Disc(rivet + Vector2.Up, 3, A(Gold, k));
                    Disc(seam.Lerp(corner, pos) + Vector2.Down * 8, 2, A(Cream, .8f * k));
                }
                float glint = Fade(Phase(.25f + .068f * i, .61f + .068f * i, T), .17f, .25f);
                Star(right, 37, A(Cream, glint));
                Glow(right, 66, A(Gold, .7f * glint));
                ArmorSparks(right, Phase(.27f + .068f * i, .8f + .068f * i, T), side > 0 ? -1.04f : -2.1f, 1.36f, 112, Gold, 8);
            }
            for (int i = 0; i < 2; i++)
            {
                float t = Phase(.28f + i * .25f, .74f + i * .25f, T);
                float k = Fade(t, .14f, .47f);
                var root = water + new Vector2(side * 9, 9 - i * 6);
                float travel = Ease(t * 1.55f);
                var tip = root + new Vector2(side * (245 - i * 21), -37 - i * 56) * travel;
                var swell = new Vector2(side * 66 * travel, -73 * t);
                Ribbon(root, root + new Vector2(168 * side * travel, 25), tip - swell, tip, 18, A(ArmorBlue, .72f * k));
                Ribbon(root, root + new Vector2(162 * side * travel, 14), tip - swell, tip, 5, A(Ice, k));
                Star(tip, 13, A(Cream, k));
            }
        }
        var crest = prow + Vector2.Down * 12;
        Poly([crest + Vector2.Left * 32, crest + Vector2.Right * 32, water + Vector2.Down * 10], A(Ink, a));
        Line(crest, water + Vector2.Down * 10, 5, A(Gold, a));
        Glow(crest, new Vector2(133, 69), A(Vermilion, a));
        Disc(crest, 30, A(ArmorLacquer, a));
        Ring(crest, 29, 4, A(Gold, a));
        Blossom(crest, 24, -.31f, A(Cream, a));
        Star(crest, 73, A(Gold, flash), .31f);
    }

    private void ArmoredReprisal()
    {
        float alpha = Fade(T, .2f, .68f);
        float flash = Fade(Phase(.32f, .65f, T), .14f, .24f);
        float k = Ease(Phase(.01f, .3f, T)) * (1 - Smooth(.68f, 1, T));
        var center = new Vector2(127 - 25 * flash + 16 * (1 - k), -8);
        var axis = new Vector2(.57f * k + flash * .16f, k);
        Glow(center, new Vector2(95, 155), A(ArmorBlue, alpha * .72f));
        for (int i = 0; i < 8; i++)
        {
            var a = Polar(i * Mathf.Pi / 4 + T * .84f - .19f) * axis;
            var b = Polar((i + 1) * Mathf.Pi / 4 + T * .84f - .19f) * axis;
            var x = center + a * 85;
            var y = center + b * 85;
            Poly([center, x, y], A(i % 2 == 0 ? ArmorSteel : ArmorTeal, .94f * alpha));
            Quad(x, y, center + b * 101, center + a * 101, A(i % 2 == 0 ? ArmorLacquer : Ink, alpha));
            Line(x, y, 4, A(Ice, alpha));
            Line(center + a * 101, center + b * 101, 3, A(Gold, alpha));
            Disc(center + a * 92, 3, A(Cream, alpha));
            var tangent = new Vector2(-a.Y, a.X) * 16;
            Poly([x, x + a * 40 + tangent, x + a * 22], A(Gold, alpha));
        }
        for (int i = 0; i < 3; i++)
        {
            float angle = i * Mathf.Tau / 3 + 4 * T;
            Arc(center, 43 * axis, angle, 1.72f, 8 * k, A(Jade, alpha), 0, 12);
            Disc(center + Polar(angle, 43) * axis, 9 * k, A(Ice, alpha));
        }
        for (int i = 0; i < 2; i++)
        {
            float t = i == 0 ? Phase(.09f, .36f, T) : Phase(.36f, .63f, T);
            if (t is <= 0 or >= 1) continue;
            var start = i == 0 ? new Vector2(301, 110) : center;
            var end = i == 0 ? center : new Vector2(308, -147);
            var lead = start.Lerp(end, t);
            var tail = start.Lerp(end, Sat(t - .65f));
            var light = i == 0 ? Gold : Ice;
            Stroke(tail, lead, 0, 26, A(light, 0), A(light, .65f));
            Stroke(tail, lead, 0, 7, A(light, .45f), Cream);
            Star(lead, 21, light);
        }
        Glow(center, new Vector2(143, 54), A(Jade, flash));
        Star(center, 86, A(Cream, flash), .24f);
        ArmorSparks(center, Phase(.35f, .96f, T), -.44f, 3.5f, 180, Gold, 24);
    }

    private void ArmoredRefit()
    {
        float alpha = Fade(T, .1f, .63f);
        float lower = Ease(Phase(0, .48f, T));
        float scan = 1 - Smooth(.52f, .84f, T);
        for (int side = -1; side <= 1; side += 2)
        {
            var center = new Vector2(side * (110 + 64 * (1 - lower)), 50);
            float start = side > 0 ? -2.06f : 2.16f;
            var guard = new Vector2(104, 104);
            Arc(center, guard, start, 3.04f * lower, 2, A(Jade, alpha));
            for (int i = 0; i <= 16; i++)
            {
                float t = start + .19f * i;
                var point = center + 94 * Polar(t);
                Line(point, point + Polar(t, i % 4 == 0 ? 17 : 7), 2, A(Jade, alpha * lower));
            }
            for (int row = 0; row <= 5; row++)
            {
                float p = side * (51 + row * 23);
                Line(new Vector2(p, -89), new Vector2(p, 130), 1.5f, A(Ice, .32f * alpha * scan));
                Line(new Vector2(32 * side, row * 30 - 57), new Vector2(205 * side, row * 30 - 57), 1.5f, A(Ice, .32f * alpha * scan));
            }
            float assembly = Ease(Phase(.15f, .51f, T));
            var baseAt = center + new Vector2(0, 66 - 42 * lower);
            var swivel = center + new Vector2(0, -121 + 120 * assembly);
            float raise = Smooth(.4f, .72f, T);
            float dissolve = Smooth(.69f, 1, T);
            swivel.Y -= dissolve * 72;
            Glow(baseAt, new Vector2(86, 43), A(ArmorTeal, alpha));
            Line(baseAt - new Vector2(67, 0), baseAt + new Vector2(67, 0), 24, A(ArmorSteel, alpha));
            Line(baseAt - new Vector2(64, 8), baseAt + new Vector2(64, -8), 3, A(Jade, alpha));
            for (int barrel = 0; barrel < 2; barrel++)
            {
                var dir = new Vector2(side, 0).Rotated(-side * (.1f + .48f * raise));
                var muzzle = swivel + dir * (125 - 18 * barrel) + new Vector2(0, barrel * 17 - 12);
                var mount = muzzle - dir * (116 - 18 * barrel);
                Stroke(mount, muzzle, 18, 11, A(Ink, alpha), A(ArmorBlue, alpha));
                Line(mount - new Vector2(0, 5), muzzle - new Vector2(0, 4), 3, A(Ice, alpha));
                Line(muzzle - dir * 8, muzzle, 14, A(Gold, alpha));
                Star(muzzle, 18, A(Ice, alpha * raise));
            }
            var hull = new Vector2(side * 55, 0);
            var up = new Vector2(0, -32);
            var front = swivel + hull;
            var rear = swivel - hull;
            Quad(rear - up * .6f, rear + up, front + up * .72f, front - up * .6f, A(ArmorSteel, alpha));
            Quad(rear + up, swivel + up * 1.37f, front + up * .72f, swivel + up * .61f, A(ArmorBlue, alpha));
            Line(rear + up, front + up * .72f, 4, A(Ice, alpha));
            Line(rear - up * .41f, front - up * .41f, 3, A(Gold, alpha));
            Blossom(swivel - hull * .28f, 14, .25f, A(Sakura, alpha));
            var lift = swivel + up;
            for (int j = -1; j <= 1; j += 2)
            {
                var wire = lift + j * hull * .68f;
                Stroke(wire, wire + new Vector2(0, -116 * scan), 2, 1, A(Jade, alpha * scan), A(Jade, 0));
                Disc(wire, 4, A(Ice, alpha * scan));
            }
            var beam = center + new Vector2(0, -145 + 203 * Phase(.15f, .6f, T));
            Glow(beam, new Vector2(130, 19), A(Jade, alpha * scan));
            Line(beam - new Vector2(87, 0), beam + new Vector2(87, 0), 2, A(Cream, alpha * scan));
            ArmorSparks(baseAt, Phase(.46f, .94f, T), -1.57f, 3.55f, 108, Gold, 14);
        }
    }

    private void SteadfastGuard()
    {
        float reach = Ease(Phase(.01f, .5f, T));
        float alpha = Fade(T, .16f, .67f);
        var floor = new Vector2(0, 98);
        Glow(floor, new Vector2(229, 44), A(Jade, alpha * .6f));
        Arc(floor, new Vector2(186, 37) * reach, .05f, 3.04f, 4, A(Cream, alpha));
        var dome = new Vector2(185, 245);
        Span<Vector2> points = stackalloc Vector2[6];
        for (int side = -1; side <= 1; side += 2)
        {
            float a = side > 0 ? 0 : Mathf.Pi;
            var crown = floor + Polar(a - side * 1.57f * reach) * dome;
            Arc(floor, dome, a, -side * 1.57f * reach, 4, A(Jade, alpha));
            Star(crown, 27, A(Cream, alpha));
            for (int i = 0; i < 8; i++)
            {
                float t = Phase(i * .044f, .83f + i * .024f, T);
                var pos = floor + Polar(a - side * (.065f + .19f * i)) * (dome - new Vector2(34, 32));
                pos.Y += 25 * (1 - Ease(t * 3));
                float radius = (30 - i * .58f) * Ease(t * 4) * (1 - Smooth(.74f, 1, t));
                if (radius < .3f) continue;
                float light = Fade(t, .15f, .22f);
                float opacity = Fade(t, .15f, .67f);
                for (int j = 0; j < 6; j++)
                    points[j] = pos + Polar(j * Mathf.Pi / 3 - side * .1f, radius);
                Poly(points, A(ArmorTeal, (.27f + .3f * light) * opacity));
                for (int j = 0; j < 6; j++)
                {
                    Line(points[j], points[(j + 1) % 6], 2.5f, A(Ice, opacity));
                    var diamond = pos.Lerp(points[j], .61f);
                    var midway = pos.Lerp(points[j].Lerp(points[(j + 1) % 6], .5f), .36f);
                    Poly([pos, diamond, midway], A(j % 2 == 0 ? Jade : Ice, .74f * opacity));
                }
                Glow(pos, radius * 1.6f, A(Jade, light * .78f));
                Disc(pos, 2.6f, A(Cream, opacity));
            }
        }
        float pulse = Fade(Phase(.36f, .91f, T), .16f, .28f);
        Glow(floor + Vector2.Up * dome.Y, new Vector2(128, 25), A(Jade, pulse));
        Star(floor + Vector2.Up * dome.Y, 39, A(Cream, pulse));
    }

    private void MartialBearing()
    {
        float alpha = Fade(T, .12f, .7f);
        float arrive = Ease(Phase(0, .29f, T));
        float blaze = Fade(Phase(.24f, .82f, T), .2f, .33f);
        var origin = new Vector2(0, -102 - 62 * (1 - arrive) - 36 * Smooth(.68f, 1, T));
        Glow(origin, new Vector2(174, 57), A(Vermilion, .76f * alpha));
        for (int side = -1; side <= 1; side += 2)
        {
            var root = origin + new Vector2(20 * side, 4);
            float arc = 1 - Smooth(.61f, .96f, T);
            var helm = new Vector2(side * (84 + 73 * (1 - arrive)), 30);
            Ribbon(root, root + new Vector2(86 * side, -41), root + new Vector2(105 * side, 52), root + new Vector2(157 * side, 118 * arc), 24, A(Vermilion, alpha));
            Ribbon(root, root + new Vector2(56 * side, 1), root + new Vector2(84 * side, 89), root + new Vector2(215 * side, 57 * arc), 8, A(Gold, alpha));
            for (int i = 3; i >= 0; i--)
            {
                float step = Ease(Phase(i * .055f, .27f + i * .055f, T));
                var notch = origin + helm + new Vector2(side * (i * 10 + 29 * (1 - step)), i * 15);
                var end = notch + new Vector2(47 * side, -11);
                Stroke(notch, end, 19, 12, A(ArmorLacquer, alpha * step), A(Ink, alpha * step));
                Line(notch, end, 2.6f, A(Gold, alpha * step));
                Disc(notch + new Vector2(14 * side, 0), 3, A(Sakura, alpha * step));
            }
            float extend = Ease(Phase(.1f, .39f, T)) * (.88f + .12f * blaze);
            var point = root + new Vector2(side * 144, -84) * extend;
            var knee = root + new Vector2(side * 95, -12) * extend;
            var ridge = knee + new Vector2(side * -13, -19) * extend;
            var inner = root + new Vector2(side * 56, -41) * extend;
            var baseTip = root + new Vector2(0, -15) * extend;
            Quad(root, baseTip, inner, ridge, A(Cream, alpha));
            Poly([root, ridge, knee], A(Gold, alpha));
            Poly([ridge, point, knee], A(Gold, alpha));
            Poly([ridge, inner, point], A(Cream, alpha));
            Line(knee, point, 3, A(Vermilion, alpha));
            Star(point, 12 + 22 * blaze, A(Gold, alpha));
            ArmorSparks(knee, Phase(.28f, .99f, T), side > 0 ? -.47f : -2.67f, 1.16f, 148, Vermilion, 11);
        }
        Disc(origin, 26, A(ArmorLacquer, alpha));
        Ring(origin, 26, 4, A(Gold, alpha));
        Blossom(origin, 22 * arrive, -.33f + T, A(Cream, alpha));
        Star(origin, 42, A(Gold, blaze), .16f);
    }

    private void NavyHoliday()
    {
        float alpha = Fade(T, .15f, .69f);
        float rise = Ease(Phase(0, .48f, T));
        var horizon = new Vector2(103, 70);
        var sun = horizon - new Vector2(0, 66 * rise);
        Glow(sun, 129, A(Vermilion, .66f * alpha));
        Disc(sun, 57 * rise, A(Vermilion, .82f * alpha));
        Disc(sun, 45 * rise, A(Gold, .68f * alpha));
        for (int i = 0; i < 20; i++)
        {
            float wave = Mathf.Cos(i + T * 9);
            float w = 11 + Rand(i + 27) * 83;
            var p = new Vector2(-183 + Rand(i + 32) * 345 + wave * 27, 61 + i * 3.7f);
            var c = i % 3 == 0 ? Cream : Ice;
            Stroke(p, p + new Vector2(w, 0), 3 + wave, 0, A(c, .87f * alpha), A(c, .23f * alpha));
        }
        for (int i = 0; i < 9; i++)
        {
            var reflection = horizon + new Vector2(14 * Mathf.Sin(i + T * 14), i * 5 + 5);
            float r = 34 - i * 2 + 8 * Mathf.Sin(T * 17 + i);
            Line(reflection - new Vector2(r, 0), reflection + new Vector2(r, 0), 3, A(Gold, alpha * .83f));
        }
        var bow = new Vector2(-148 + 64 * T, 84);
        for (int i = 0; i < 3; i++)
        {
            float f = i * 51 + 64 * T;
            var gull = new Vector2(f - 34, -3 - .63f * f + 11 * Mathf.Sin(i + T * 4));
            float flap = 12 * Mathf.Sin(4 * i + 14 * T);
            gull.Y -= i == 1 ? 42 : 0;
            if (i == 0) gull.X -= 167;
            for (int side = -1; side <= 1; side += 2)
                Ribbon(gull, gull + new Vector2(10 * side, -7), gull + new Vector2(12 * side, -15), gull + new Vector2(30 * side, flap - 8), 5, A(Cream, alpha), 8);
        }
        Glow(bow, new Vector2(124, 30), A(ArmorBlue, alpha * .48f));
        var stern = bow - new Vector2(54, 0);
        var prow = bow + new Vector2(80, -6);
        Quad(stern, prow, bow + new Vector2(54, 14), bow + new Vector2(-42, 14), A(Ink, alpha));
        Line(stern, prow, 3, A(Gold, alpha));
        Line(bow + new Vector2(-42, 14), bow + new Vector2(54, 14), 3, A(Vermilion, alpha));
        for (int i = 0; i < 8; i++)
            Disc(bow + new Vector2(i * 13 - 39, 5), 2.3f, A(Cream, alpha));
        for (int i = 0; i < 3; i++)
        {
            var funnel = bow + new Vector2(i * 15 - 36, -18 - i * 9);
            Line(bow + new Vector2(i * 15 - 36, -4), funnel, 14, A(ArmorSteel, alpha));
            Line(funnel, funnel + Vector2.Down * 5, 14, A(Ice, alpha));
        }
        var mast = bow + new Vector2(5, -125 * rise);
        Line(bow + new Vector2(5, 0), mast, 3, A(Cream, alpha));
        for (int side = -1; side <= 1; side += 2)
        {
            var end = mast + new Vector2(side * 137, -48 - 24 * Mathf.Sin(4 * T));
            var p = mast;
            for (int i = 1; i <= 7; i++)
            {
                float t = i / 7f;
                var q = mast.Lerp(end, t) + new Vector2(0, 39 * Mathf.Sin(Mathf.Pi * t));
                var flag = p.Lerp(q, .5f) + new Vector2(-14 + 12 * Mathf.Sin(18 * T + 3 * i), 21 * rise);
                Line(p, q, 1.8f, A(Gold, alpha));
                Poly([p, q, flag], A(i % 3 == 0 ? Cream : i % 3 == 1 ? Vermilion : ArmorBlue, alpha));
                Line(p.Lerp(flag, .34f), q.Lerp(flag, .34f), 3, A(i % 3 == 0 ? Rose : Gold, alpha));
                p = q;
            }
            float burst = Phase(side > 0 ? .16f : .32f, side > 0 ? .85f : 1, T);
            var origin = new Vector2(side * 140, -110 + (side > 0 ? 0 : -13));
            var tint = side > 0 ? Sakura : Gold;
            float glow = Fade(burst, .065f, .36f);
            Glow(origin, 88, A(tint, .54f * glow));
            for (int i = 0; i < 25; i++)
            {
                var velocity = Polar(i * Mathf.Tau / 25 + .38f, i % 2 == 0 ? 89 : 51);
                var point = origin + velocity * Ease(burst * 1.24f) + new Vector2(0, burst * burst * 67);
                var tail = origin + velocity * Ease(Sat(burst * 1.24f - .32f)) + new Vector2(0, burst * burst * 44);
                Stroke(tail, point, .5f, 3, A(tint, 0), A(tint, glow));
                Glow(point, 8, A(tint, glow));
                if (i % 4 == 0) Star(point, 9, A(Cream, glow));
            }
        }
    }

    private void NoRetreat()
    {
        float alpha = Fade(T, .12f, .69f);
        float close = Smooth(.135f, .4f, T);
        float strike = Fade(Phase(.38f, .78f, T), .08f, .25f);
        for (int side = -1; side <= 1; side += 2)
        {
            float lockIn = Ease(Phase(side > 0 ? 0 : .056f, .28f, T));
            var pole = new Vector2(113 * side, 105 - 117 * (1 - lockIn));
            var tip = pole + new Vector2(23 * side, -244);
            Glow((pole + tip) * .5f, new Vector2(89, 212), A(Vermilion, .5f * alpha));
            Line(pole, tip, 9, A(Ink, alpha));
            Line(pole, tip, 3, A(Gold, alpha));
            var spike = tip + new Vector2(3 * side, -36);
            Poly([spike, tip - new Vector2(9, 5), tip + new Vector2(0, 4), tip + new Vector2(9, -5)], A(Gold, alpha));
            Star(spike, 16, A(Cream, alpha));
            var top = tip + new Vector2(0, 9);
            var prev = top;
            var hem = top + new Vector2(0, 148);
            Line(top, top + new Vector2(side * 88, 0), 6, A(Gold, alpha));
            for (int i = 1; i <= 10; i++)
            {
                float fold = Mathf.Sin(i * .84f - T * 14);
                var point = top + new Vector2(side * i * 8, 2 * fold);
                var tail = point + new Vector2(10 * fold + 9 * side, 145 + 27 * Rand(i + 82) - i * 4);
                var cloth = ArmorLacquer.Lerp(Vermilion, .42f + .33f * fold);
                Quad(prev, point, point.Lerp(tail, .66f), prev.Lerp(hem, .66f), A(cloth, alpha));
                var left = prev.Lerp(hem, .66f);
                var right = point.Lerp(tail, .66f);
                Poly([left, right, tail], A(cloth, alpha));
                Line(left, right, 3, A(Gold, alpha));
                Line(prev.Lerp(hem, .12f), point.Lerp(tail, .12f), 5, A(Ink, alpha));
                prev = point;
                hem = tail;
            }
            var mon = top + new Vector2(43 * side + 7 * Mathf.Sin(T * 14), 55);
            Disc(mon, 22, A(Ink, alpha));
            Ring(mon, 22, 2, A(Gold, alpha));
            Blossom(mon, 18, .22f, A(Cream, alpha));
            ArmorSparks(pole, Phase(.2f, .74f, T), -1.57f, 3.22f, 133, Vermilion, 15);
        }
        var clasp = new Vector2(0, 72 + (1 - close) * 36);
        for (int side = -1; side <= 1; side += 2)
        {
            var d = new Vector2(side, -.39f).Normalized();
            var n = new Vector2(-d.Y, d.X);
            var shift = d * (205 * (1 - close) - 6 * strike);
            for (int link = 0; link < 9; link++)
            {
                float a = alpha * Sat(1.36f - (shift.X * side + 20 * link) / 167);
                var p = clasp + shift + d * (17 + link * 20);
                float w = link % 2 == 0 ? 7 : 2.5f;
                var top = p - n * w;
                var bottom = p + n * w;
                var left = p - d * 14;
                var right = p + d * 14;
                Quad(left, top, right, bottom, A(Ink, a));
                Line(left, top, 4, A(Cream, a));
                Line(top, right, 4, A(Gold, a));
                Line(left, bottom, 4, A(Gold, a));
                Line(bottom, right, 4, A(Vermilion, a));
            }
        }
        if (close > .6f)
        {
            float a = alpha * Smooth(.6f, 1, close);
            Glow(clasp, new Vector2(189, 64), A(Rose, a));
            var top = clasp + Vector2.Up * 32;
            var right = clasp + Vector2.Right * 32;
            var left = clasp + Vector2.Left * 32;
            var bottom = clasp + Vector2.Down * 32;
            Quad(top, right, bottom, left, A(Gold, a));
            Quad(top + Vector2.Down * 6, right + Vector2.Left * 6, bottom + Vector2.Up * 6, left + Vector2.Right * 6, A(ArmorLacquer, a));
            Blossom(clasp, 19, 0, A(Cream, a));
            Star(clasp, 68, A(Cream, strike), .74f);
            ArmorSparks(clasp, Phase(.39f, .99f, T), -1.57f, 4.4f, 166, Gold, 21);
        }
    }
}
