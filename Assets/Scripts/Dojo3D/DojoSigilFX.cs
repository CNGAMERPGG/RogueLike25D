using UnityEngine;
using static UnityEngine.Mathf;
using E = Moonwell.Dojo3D.DojoElement;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoFX
    {
        // A narrow, bright edge against a deeper facet reads at phone resolution.
        // The silhouette is cut in camera space but both tips follow the real cast.
        void WandCrystal(Vector3 a, Vector3 b, float w, Ramp c, float f)
        {
            if (w < .014f || f < .025f) return;
            var side = Vector3.Cross(b - a, forward).normalized * w;
            var mid = Vector3.Lerp(a, b, .46f);
            var left = mid - side;
            var right = mid + side;
            var fold = mid + side * .24f;
            Quad(a, left, b, fold, Tint(c.dark, f), Tint(c.light, f));
            Quad(a, fold, b, right, Tint(c.mid, f), Tint(c.hot, f));
            Quad(left, fold, b, b, Tint(c.mid, f), Tint(c.light, f));
            SegmentBand(fold, b, Max(.025f, .09f * w), Tint(c.hot, f));
        }

        // Two unequal, wind-bent lobes and an ember break up each flame.
        void WandFlame(Vector3 root, Vector3 end, float w, float seed, float f)
        {
            var d = end - root;
            var side = Vector3.Cross(d, forward).normalized * w;
            float bend = Sin(time * 16 + seed);
            var belly = root + d * .32f - side * (.49f * bend);
            var neck = root + d * .66f + side * (.78f * bend);
            var tip = end - side * (.6f * bend);
            var baseInk = Tint(Flame.mid, f);
            var light = Tint(Flame.light, f);
            Quad(root, root, belly + side, belly - side, Tint(Flame.dark, f), baseInk);
            Quad(belly - side, belly + side, neck + side * .46f, neck - side * .46f, baseInk, light);
            Quad(neck - side * .46f, neck + side * .46f, tip, tip, light, Tint(Flame.mid, f * .7f));
            Quad(belly, belly + side, end + side * .91f - d * .23f, belly, baseInk, Tint(Flame.dark, .55f * f));
            Quad(root, belly + side * .4f, neck, belly - side * .51f, Tint(Flame.hot, f), light);
            Tile(tip + d * (.06f + .14f * Repeat(time * 2 + seed, 1)), light, 1, 2);
        }

        // A fixed edge budget per fork, including for six stacks of expansion.
        void WandFork(Vector3 a, Vector3 b, float width, int seed, float f, bool branches)
        {
            var d = b - a;
            var side = Vector3.Cross(d, forward).normalized;
            var v = a;
            float phase = seed * 13 + beat * 5;
            for (int i = 1; i <= 6; ++i)
            {
                float sign = (i & 1) == 0 ? 1 : -1;
                float bend = sign * (1.28f + Sin(phase + i * 4) * .8f);
                var next = i == 6 ? b : a + d * (i / 6f) + side * (bend * width);
                SegmentBand(v, next, width, Tint(Bolt.dark, .77f * f));
                SegmentBand(v, next, width * .59f, Tint(Bolt.mid, f));
                SegmentBand(v, next, Max(.025f, width * .24f), Tint(Bolt.hot, f));
                if (branches && i is 2 or 5)
                {
                    var step = side * (sign * width * (3.8f + Cos(phase)));
                    var elbow = next + step * .51f + d * .17f;
                    SegmentBand(next, elbow, .046f, Tint(Bolt.light, f));
                    SegmentBand(elbow, next + step + d * .21f, .033f, Tint(Bolt.mid, f));
                    Tile(elbow, Tint(Bolt.hot, f));
                }
                v = next;
            }
        }

        // Taper into a curl, with one separate leaf carried along the leading edge.
        void WandGust(Vector3 p, Vector3 x, Vector3 y, Vector3 rise, float angle, float w, float f)
        {
            Vector3 prev = default, prevOuter = default;
            for (int i = 0; i <= 12; ++i)
            {
                float u = i / 12f;
                float a = angle + 4.9f * u;
                var n = x * Cos(a) + y * Sin(a);
                var at = p + n * (.53f + .47f * u) + rise * u;
                var rim = at + (n.normalized + up * .35f) * (w * Sin(PI * u));
                if (i > 0)
                {
                    Quad(prev, at, rim, prevOuter, Tint(Air.dark, .61f * f), Tint(Air.light, f));
                    if (i >= 4) SegmentBand(prevOuter, rim, .029f, Tint(Air.hot, f));
                }
                prev = at;
                prevOuter = rim;
            }
            var leaf = prev + .12f * rise;
            var axis = (x * -Sin(angle + 4.9f) + y * Cos(angle + 4.9f)).normalized;
            Shard(leaf, leaf + axis * .29f, .082f, Tint(Air.mid, f), Tint(Air.light, f));
            Tile(prev + up * .18f, Tint(Air.hot, f));
        }

        // Every instrument has a different projection and gemstone. Orbiting
        // glints follow the same tilt as their brass filament.
        void WandJewel(E element, Vector3 p, float r, float spin, int tier, float f)
        {
            if (r < .052f || f < .04f) return;
            var c = Pigment(element);
            switch (element)
            {
                case E.Fire:
                    Orbit(p, across, up, r, r, Flame.mid, f, 12);
                    Orbit(p, across, up, .78f * r, .78f * r, Flame.light, f, 10);
                    for (int i = 0; i < 6; ++i)
                    {
                        float a = spin + i * Tau / 6;
                        var n = across * Cos(a) + up * Sin(a);
                        Shard(p + n * .81f * r, p + n * r * 1.43f, r * .14f, Tint(Flame.mid, f), Tint(Lemon, f));
                    }
                    break;
                case E.Frost:
                    WandCrystal(p - up * (1.51f * r), p + up * (1.51f * r), .86f * r, Ice, f);
                    break;
                case E.Thunder:
                    Orbit(p, across, up, r, .17f * r, Bolt.light, f, 4, spin);
                    Orbit(p, across, up, r * .77f, .77f * r, Bolt.dark, f, 4, -spin);
                    WandFork(p + up * r * 1.38f, p - up * r * 1.38f, .16f * r, 2, f, false);
                    break;
                default:
                    Orbit(p, across, up, r * .76f, .15f * r, c.mid, f, 8, spin);
                    break;
            }
            int bands = (element == E.Wind ? 2 : 1) + (tier == 3 ? 1 : 0);
            for (int i = 0; i < bands; ++i)
            {
                float angle = (element == E.Wind ? spin * .45f : .31f + .18f * Cos(spin)) + PI * i / bands;
                var x = across * Cos(angle) + up * Sin(angle);
                var y = (across * -Sin(angle) + up * Cos(angle)) * .38f;
                float extent = r * (1.64f + i * .23f);
                Orbit(p, x, y, extent, .052f, i == 0 ? Gold : c.light, f, 20);
                float a = spin * (i == 0 ? 2 : -2) + i;
                var gem = p + (x * Cos(a) + y * Sin(a)) * extent;
                Tile(gem, Tint(Lemon, f), 3);
                Tile(gem, Tint(Lemon, f), 1, 3);
            }
            float span = (element == E.Wind ? 1.35f : .61f) * r;
            Shard(p - up * span, p + up * span, .18f * span, Tint(c.light, f), Tint(c.hot, f));
            Shard(p - across * span, p + across * span, .16f * span, Tint(Lemon, f), Tint(c.hot, f));
        }

        // Ring diameter stays locked to the simulation. The inner seal is a sun,
        // snowflake, conductor square or rotating vanes, respectively.
        void WandDial(E element, Vector3 p, float r, float spin, int tier, float f)
        {
            int teeth = element switch { E.Fire => 8, E.Frost => 6, _ => 4 };
            int stride = element == E.Fire ? 3 : element == E.Frost ? 2 : 1;
            var c = Pigment(element);
            Orbit(p, Vector3.right, Vector3.forward, .9f * r, .051f, Gold, f, 32);
            if (tier == 3)
                Orbit(p, Vector3.right, Vector3.forward, .69f * r, .045f, c.light, f, 24, -spin);
            for (int i = 0; i < teeth; ++i)
            {
                float a = spin + i * Tau / teeth;
                var n = new Vector3(Cos(a), 0, Sin(a));
                var side = Vector3.Cross(n, Y);
                var anchor = p + n * (r * .82f);
                float b = a + stride * Tau / teeth;
                var next = p + new Vector3(Cos(b), 0, Sin(b)) * (r * .82f);
                if (element == E.Wind)
                    Orbit(p, Vector3.right, Vector3.forward, .79f * r, .09f, Air.light, f, 6, a, 1.06f);
                else
                    SegmentBand(anchor, next, .03f, Tint(c.light, .79f * f));
                if (element == E.Frost)
                {
                    SegmentBand(p + n * r * .25f, anchor, .028f, Tint(Ice.mid, f));
                    var fork = p + n * r * .56f;
                    for (int sign = -1; sign <= 1; sign += 2)
                        SegmentBand(fork, fork + (.12f * n + sign * .14f * side) * r, .028f, Tint(Ice.light, f));
                }
                var tangent = side * Min(.18f, r * .064f);
                var point = p + n * r;
                Quad(anchor - tangent, anchor - n * r * .13f, anchor + tangent, point, Tint(Gold, f), Tint(Lemon, f));
                Tile(point, Tint(c.hot, f));
            }
        }

        // A cast's lead owns the large instrument. The swarm, echoes and
        // reaction aftershocks only carry the small, physical element shapes.
        void WandImpact(in DojoSpellCast s, Vector3 floor, float wind, float t, float f)
        {
            var e = s.Element;
            int tier = s.VisualTier;
            bool ritual = tier >= 2 && !s.Manifest;
            bool before = s.age < s.delay;
            bool inward = s.kind == DojoSpell.Collapse;
            bool rising = s.kind == DojoSpell.Rise;
            float r = s.radius;
            float size = Min(1.8f, Sqrt(s.scale)) * (s.Manifest ? .75f : 1f);
            float spin = s.age * (e == E.Wind ? 5f : 1.48f);
            float bloom = before ? wind : 1;
            float lift = before ? .35f * wind : .35f + .65f * Sin(PI * Sqrt(t));
            float height = size * (rising ? 3.28f : 2.46f) * lift;
            var jewel = floor + Y * (size * (.8f + bloom * .68f) + (rising ? height * .52f : 0));
            if (ritual)
            {
                WandDial(e, floor, r, spin, tier, f);
                if (s.kind != DojoSpell.Fall || !before)
                    WandJewel(e, jewel, (.27f + .28f * bloom) * size * f * (tier == 3 ? 1.21f : 1),
                        s.age * 6, tier, f);
            }
            else if (inward)
            {
                var core = floor + Y * (.92f * size);
                Orbit(core, across, up, size * (.16f + .31f * wind) * f, .13f, Pigment(e).light, f, 10);
                Star(core, .45f * f * wind * size, Pigment(e).mid);
            }

            // A moving marker shows the pull or the build-up to impact. The
            // single outer boundary in SpellSeal remains the damage radius.
            if (before)
            {
                float sweep = inward ? 1 - wind : wind;
                Orbit(floor, Vector3.right, Vector3.forward, r * sweep, .075f, Pigment(e).light, .78f, 22);
                if (s.kind == DojoSpell.Fall)
                {
                    Starfall(s, Pigment(e), floor, wind, false);
                    return;
                }
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Tau / 8 + spin;
                    var n = new Vector3(Cos(a), 0, Sin(a));
                    var v = floor + n * (r * sweep) + Y * (wind * size);
                    var c = Pigment(Pick(s.mods.infusion.Mask, i));
                    Shard(v + n * (inward ? .58f : -.47f), v, .069f, Tint(c.mid, .38f), c.light);
                    Tile(v, c.hot);
                }
                if (e != E.Wind && !(ritual && e == E.Thunder)) return;
            }
            float surge = 1 - f * f;
            float spread = before ? (inward ? 1 - .45f * wind : wind) : .35f + .65f * surge;
            if (e == E.Wind)
            {
                float column = height + .6f * size;
                int gusts = ritual ? tier + 1 : 3;
                for (int i = 0; i < gusts; ++i)
                {
                    float h = (float)i / gusts;
                    float width = r * (.33f + h * .68f) * (inward && before ? spread : .7f + .3f * spread);
                    var center = floor + Y * (h * column);
                    WandGust(center, Vector3.right * width, Vector3.forward * width, Y * (.49f * column),
                        spin * 3 + i * 2.11f, .25f * size, f);
                }
            }
            else if (e == E.Thunder)
            {
                int arms = ritual ? 4 : 3;
                for (int i = 0; i < arms; ++i)
                {
                    float a = i * Tau / arms + spin;
                    var edge = floor + new Vector3(Cos(a), 0, Sin(a)) * (r * (ritual ? .82f : spread * .87f));
                    var pole = edge + Y * (size * (.71f + .25f * tier) * bloom);
                    if (ritual)
                    {
                        WandCrystal(edge, pole, .195f * size, Bolt, f);
                        Tile(pole, Tint(Lemon, f), 3);
                        WandFork(jewel, pole, .076f * size, i, f, false);
                    }
                    if (!before)
                    {
                        var crown = edge + Y * (1.21f * height) + across * (i - 1) * .37f;
                        WandFork(crown, edge, .11f * size, i + 9, f, true);
                        WandFork(edge, floor, .069f * size, i + 16, f * .83f, false);
                    }
                }
            }
            else
            {
                int count = e == E.Frost ? 6 : 8;
                for (int i = 0; i < count; ++i)
                {
                    float a = i * Tau / count + (ritual ? spin : 0);
                    var n = new Vector3(Cos(a), 0, Sin(a));
                    var start = floor + n * r * (rising ? .51f : .58f * spread);
                    float h = height * (i % 2 == 0 ? 1 : .58f);
                    var peak = start + Y * h + n * (.34f * r);
                    if (e == E.Frost)
                    {
                        WandCrystal(start, peak, size * (.12f + .25f * f), Ice, f);
                        WandCrystal(start, start + (peak - start) * .47f + n * (.21f * r),
                            size * .159f, Ice, f);
                    }
                    else
                    {
                        WandFlame(start, peak, size * (.15f + .17f * f), i * 2.4f, f);
                        Tile(peak + n * (.15f * size), Tint(Flame.mid, f));
                    }
                }
            }
            if (before) return;
            if (s.kind == DojoSpell.Fall)
                Orbit(floor, s.dir, Vector3.Cross(Y, s.dir), r * surge, .18f * f, Pigment(e).hot, f, 26);
            // Bits from every equipped element retain their own palette.
            for (int i = 0; i < 14; i++)
            {
                float a = i * 2.4f + (e == E.Wind ? spin * 2 : 0);
                var n = new Vector3(Cos(a), 0, Sin(a));
                var tint = Pigment(Pick(s.mods.infusion.Mask, i));
                var at = floor + n * (r * (.18f + (.54f + .07f * (i % 5)) * surge))
                    + Y * (.23f + .33f * (i % 6)) * size * Sin(PI * Sqrt(t));
                Tile(at, Tint(i % 3 == 0 ? tint.hot : tint.light, f), 1, i % 2 + 1);
                if (i % 3 != 1)
                    Shard(at - (n + Y) * .19f * size, at, .089f * size, Tint(tint.dark, f), Tint(tint.mid, f));
            }
        }
    }
}
