using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    // Painted directly into the dojo's pixel mesh, in world space, after Step.
    // The paths/radii are the actual combat shapes. No per-bolt GameObjects.
    internal sealed partial class DojoFX
    {
        // Leave room for live casts, the caster, enemies and any reactions
        // in the 16-bit mesh. Compact casts keep the real trajectory / radius.
        const int RichSpellLimit = 14500;
        const int SpellLimit = 34000;

        internal void DrawSpell(in DojoSpellCast s, CragBounds bounds)
        {
            if (disposed || points.Count >= SpellLimit) return;
            dirty = true;
            var mask = s.mods.infusion.Mask;
            var hue = Pigment(s.mods.infusion.At(0));
            // Echoes leave a lilac imprint on the original release point.
            // Keep secondary casts light so a barrage still has readable edges.
            if (s.echo && s.age < .19f && points.Count < RichSpellLimit)
            {
                float e = s.age / .19f;
                Orbit(s.tip, across, up, .24f + .52f * e, .075f, Lilac, 1 - e);
                Orbit(s.tip, across, up, .53f * e, .056f, Violet, 1 - e);
            }
            if (!s.repeat && s.age < .15f && points.Count < RichSpellLimit)
            {
                float f = 1 - s.age / .15f;
                Star(s.tip, .63f * f, hue.light);
                Orbit(s.tip, across, up, .67f - .4f * f, .084f, s.echo ? Violet : Gold, f);
                if (s.charged) Burst(s.tip, 1 - f, 1.22f, 8, Lemon);
            }
            if (s.kind == DojoSpell.Bolt) Comet(s, hue);
            else if (s.kind == DojoSpell.Fan) Crescent(s, mask, bounds);
            else SpellSeal(s, hue);
        }

        // Faceted bands use one quad per edge regardless of radius. No line
        // rasterisation cost as expanded, overlapping impacts fill the court.
        void Orbit(Vector3 p, Vector3 x, Vector3 y, float radius, float width, Color32 tint,
            float opacity, int count = 18, float angle = 0, float span = Tau)
        {
            if (opacity < .025f || radius < .025f) return;
            var a = x * Cos(angle) + y * Sin(angle);
            var color = Tint(tint, opacity);
            float inner = Max(0, radius - width);
            for (int i = 1; i <= count; ++i)
            {
                float t = angle + span * i / count;
                var b = x * Cos(t) + y * Sin(t);
                Quad(p + a * radius, p + b * radius, p + b * inner, p + a * inner, color, color);
                a = b;
            }
        }

        // Brass kites mark each tier. A fusion links them into a second,
        // counter-rotating constellation, keeping the middle transparent.
        void Constellation(Vector3 p, float radius, float spin, int tier, bool fused, Color32 accent, float fade)
        {
            int count = 2 + 2 * tier;
            var line = Tint(accent, .72f * fade);
            for (int i = 0; i < count; ++i)
            {
                float t = spin + i * Tau / count;
                var n = new Vector3(Cos(t), 0, Sin(t));
                var side = Vector3.Cross(Y, n) * Min(.23f, .071f * radius);
                var center = p + n * (radius * .79f);
                Quad(center - side, center - n * (radius * .16f), center + side, p + n * radius,
                    line, Tint(Lemon, fade));
                if (!fused) continue;
                float b = t - 2 * spin;
                float c = b + Tau * (count == 4 ? 1 : 2) / count;
                SegmentBand(p + new Vector3(Cos(b), 0, Sin(b)) * radius * .69f,
                    p + new Vector3(Cos(c), 0, Sin(c)) * radius * .69f, .036f, line);
            }
        }

        // Attach an element-specific silhouette to the *actual* leading edge:
        // bent embers, ice lances, segmented lightning or curled gusts.
        void SpellCrest(DojoElement e, Vector3 p, Vector3 travelDir, float size, int i, float f)
        {
            var hue = Pigment(e);
            var middle = Tint(hue.mid, f);
            var high = Tint(hue.hot, f);
            var side = Vector3.Cross(travelDir, forward).normalized;
            float wiggle = Sin(beat * 2 + i * 5);
            var end = p + travelDir * size;
            switch (e)
            {
                case DojoElement.Fire:
                    var kink = p + size * (.63f * travelDir + .17f * side * wiggle);
                    Shard(p, kink, size * .25f, middle, Tint(hue.light, f));
                    Shard(kink, end + up * size * .24f, size * .12f, high, middle);
                    Tile(end + up * size * .46f, middle, 2, 2);
                    break;
                case DojoElement.Frost:
                    var ridge = p + .36f * size * travelDir;
                    Quad(p, ridge - side * size * .19f, end, ridge, middle, high);
                    Quad(p, ridge, end, ridge + side * size * .19f, high, Tint(hue.dark, f));
                    break;
                case DojoElement.Thunder:
                    var a = p + size * (.42f * travelDir + .16f * side * wiggle);
                    var b = p + size * (.58f * travelDir - .21f * side * wiggle);
                    SegmentBand(p, a, .087f, middle);
                    SegmentBand(a, b, .074f, high);
                    SegmentBand(b, end, .054f, high);
                    break;
                case DojoElement.Wind:
                    Orbit(p + .5f * travelDir * size, travelDir, side, .5f * size, .09f,
                        hue.light, f, 9, PI, PI * 1.42f);
                    break;
                default:
                    Shard(p, end, .087f * size, middle, high);
                    break;
            }
        }

        void Comet(in DojoSpellCast s, Ramp hue)
        {
            if (s.landed)
            {
                float fade = 1 - Clamp01((s.age - s.impact) / .104f);
                float along = Vector3.Dot(s.center - s.origin, s.dir);
                var tail = s.Head(Max(0, along - (s.radius + 2.2f) * fade));
                Shard(tail, s.center, s.radius * .43f * fade, Tint(hue.mid, fade), hue.hot);
                Star(s.center, s.radius * 1.72f * fade, hue.light);
                if (!s.repeat && (s.fused || s.tier >= 2))
                    Burst(s.center, 1 - fade, Min(2, 2.6f * s.radius), 7, hue.mid);
                return;
            }
            float d = s.Distance;
            Vector3 p = s.Head(d);
            float r = s.radius * (s.repeat ? .76f : 1f);
            Vector3 back = s.Head(Max(0, d - 2.1f));
            Shard(back, p + s.dir * r, r * .68f, Tint(hue.dark, .25f), hue.light);
            Shard(s.Head(Max(0, d - 1.4f)), p, r * .29f, hue.mid, White);
            if (points.Count >= RichSpellLimit)
            {
                Star(p, r, hue.hot);
                return;
            }
            // Four-pointed comet with a brass orbit around a faceted core.
            Vector3 x = across * r, y = up * r;
            Quad(p - y, p - x, p + y, p + x, hue.mid, hue.hot);
            Star(p, r * 1.55f, hue.light);
            float angle = s.age * 17;
            Orbit(p, s.dir, Vector3.Cross(Y, s.dir), r * 1.27f, .065f, s.echo ? Lilac : Gold, .93f, 8, angle);
            if (s.repeat) return;
            int wings = s.tier + (s.fused ? 2 : 0);
            for (int j = 0; j < wings; ++j)
            {
                float theta = angle + j * Tau / wings;
                var radial = across * Cos(theta) + up * Sin(theta);
                var wake = s.Head(Max(0, d - .42f)) + radial * r;
                SpellCrest(Pick(s.mods.infusion.Mask, j), wake, (-s.dir + radial * .48f).normalized,
                    Min(1.8f, .65f + r), j, 1);
            }
            for (int i = 1; i <= 8; i++)
            {
                var tone = Pigment(Pick(s.mods.infusion.Mask, i));
                Vector3 tail = s.Head(Max(0, d - i * .24f));
                float a = angle - i * .53f;
                Vector3 offset = x * Cos(a) + y * Sin(a);
                Tile(tail + offset, tone.mid, 2);
                Tile(tail - offset, tone.light);
            }
        }

        void Crescent(in DojoSpellCast s, DojoElement mask, CragBounds bounds)
        {
            float d = s.Distance;
            Vector3 side = Vector3.Cross(Y, s.dir);
            float height = Lerp(s.tip.y, 1.14f, Clamp01(d / 2.3f));
            Vector3 pivot = s.origin + Y * height;
            float radius = d + s.radius;
            float opacity = (s.repeat ? .62f : 1f) * Clamp01((s.reach - d) * 2.5f);
            bool compact = s.repeat || points.Count >= RichSpellLimit;
            int segments = compact ? 16 : 36;
            Vector3 previous = default;
            bool visible = false;
            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments;
                float a = (u * 2 - 1) * s.arc;
                Vector3 ray = s.dir * Cos(a) + side * Sin(a);
                bool clear = bounds == null || bounds.Clear(s.origin, s.origin + ray * d, 0);
                if (clear && visible)
                {
                    var hue = Pigment(Pick(mask, i / 4));
                    float size = Sin(PI * u);
                    float w = s.radius * size;
                    InkBand(pivot, pivot, previous, ray, radius - w * 2.35f, radius, hue.mid, opacity * .66f);
                    InkBand(pivot, pivot, previous, ray, radius - w * .57f, radius, hue.hot, opacity);
                    if (!compact)
                    {
                        InkBand(pivot, pivot, previous, ray, radius - w * 2.86f, radius - w * 2.58f,
                            s.echo ? Lilac : Gold, opacity);
                        if (s.fused && w > .055f)
                        {
                            float inner = Max(0, d - w * 2.39f);
                            float outer = Max(0, d - w * 1.03f);
                            SegmentBand(pivot + previous * (i % 2 == 0 ? outer : inner),
                                pivot + ray * (i % 2 == 0 ? inner : outer), .034f, Tint(Lemon, opacity));
                        }
                        if (i % 6 == 0) Star(pivot + ray * d, w * 1.73f, hue.light);
                        if (i % 4 == 2 && w > .06f)
                            SpellCrest(Pick(mask, i / 4), pivot + ray * (d - w),
                                (Y * .52f - ray).normalized, Min(2, w * (2 + s.tier + (s.fused ? 1 : 0))), i, opacity);
                        Tile(pivot + ray * (d - w * (1.76f + Sin(i * 5 + time * 8))), Tint(hue.light, opacity));
                    }
                }
                visible = clear;
                previous = ray;
            }
        }

        // A single timed impact even when several satellites fall. All shards
        // converge inside the hit circle, and disappear on the same contact frame.
        void Starfall(in DojoSpellCast s, Ramp hue, Vector3 floor, float wind, bool compact)
        {
            float remaining = 1 - wind * wind;
            var origin = floor + Y * (5.7f * remaining);
            float size = Min(2.25f, Sqrt(s.scale) * (compact ? .73f : .87f + s.tier * .13f));
            var trail = Y * (2.96f * size);
            Shard(origin + trail, origin, .36f * size, Tint(hue.dark, .28f), hue.light);
            Shard(origin + trail * .74f, origin, .17f * size, hue.mid, White);
            Star(origin, .6f * size, s.echo ? Lilac : Gold);
            if (compact) return;
            Orbit(origin, Vector3.right, Vector3.forward, .69f * size, .084f, hue.light, .96f, 6, wind * 3);
            int count = (s.tier - 1) * 2 + (s.fused ? 3 : 0);
            for (int i = 0; i < count; ++i)
            {
                float a = s.age * 5 + i * Tau / count;
                var n = new Vector3(Cos(a), 0, Sin(a));
                var at = origin + n * s.radius * (.66f + .22f * remaining) + Y * (remaining * (i % 3) * .3f);
                var tint = Pigment(Pick(s.mods.infusion.Mask, i));
                Shard(at + (trail + n) * .5f, at, .124f * size, tint.mid, tint.hot);
                FlashPixel(at, tint.light);
            }
        }

        void SpellSeal(in DojoSpellCast s, Ramp hue)
        {
            Vector3 floor = s.center + Y * .074f;
            float radius = s.radius;
            float wind = Clamp01(s.age / s.delay);
            float t = Clamp01((s.age - s.delay) / .33f);
            float f = 1 - t;
            float spin = s.age * 4;
            bool compact = s.repeat || points.Count >= RichSpellLimit;
            var accent = s.echo ? Lilac : s.charged ? Lemon : Gold;
            float opacity = f * (compact ? .48f : 1f);
            var side = Vector3.Cross(Y, s.dir);
            // A stationary outer circle lets the player see the exact area
            // before the inner ring contracts or the falling star lands.
            Orbit(floor, s.dir, side, radius, .115f, s.echo ? Violet : hue.mid, opacity, compact ? 18 : 36);
            if (!compact)
            {
                Orbit(floor, s.dir, side, radius * .87f, .065f, accent, opacity, 24, -spin);
                Constellation(floor, radius, spin, s.tier, s.fused, accent, opacity);
                if (s.charged)
                    Orbit(floor, s.dir, side, radius * .95f, .071f, Lemon, opacity, 8, spin);
            }
            if (s.age < s.delay)
            {
                if (!compact)
                    Orbit(floor, s.dir, side, radius * (s.kind == DojoSpell.Collapse ? 1 - wind : wind),
                        .105f, hue.light, opacity, 24);
                if (s.kind == DojoSpell.Fall) Starfall(s, hue, floor, wind, compact);
            }
            int count = compact ? 6 : 8 + 4 * s.tier;
            float force = Sqrt(s.scale) * (compact ? .7f : 1 + .12f * (s.tier - 1));
            for (int i = 0; i < count; i++)
            {
                float a = Tau * i / count;
                var tint = Pigment(Pick(s.mods.infusion.Mask, i));
                Vector3 n = new Vector3(Cos(a), 0, Sin(a));
                if (!compact && i % 2 == 0)
                {
                    if (s.age < s.delay) FlashPixel(floor + n * radius, Tint(tint.light, opacity));
                    else
                    {
                        var edge = floor + n * radius * (1 - f * f * .85f);
                        var axis = (Y + n * .36f).normalized;
                        SpellCrest(Pick(s.mods.infusion.Mask, i / 2), edge, axis,
                            (.75f + (i % 3) * .28f) * force * f, i, opacity);
                    }
                }
                switch (s.kind)
                {
                    case DojoSpell.Rise:
                    {
                        float h = (.13f + (i % 2 == 0 ? 2.6f : 1.5f) * Sin(PI * Pow(t, .55f))) * force;
                        Vector3 start = floor + n * (radius * .62f);
                        Vector3 peak = start + Y * h + n * (.11f * radius);
                        Shard(start, peak, .19f * s.scale * f, tint.dark, tint.mid);
                        Shard(start, peak, .084f * s.scale * f, tint.light, tint.hot);
                        Tile(peak + Y * (.25f * t), tint.light);
                        break;
                    }
                    case DojoSpell.Fall:
                    {
                        if (s.age < s.delay) break;
                        float reach = radius * (1 - f * f);
                        Vector3 p = floor + n * reach;
                        Shard(p - n * (.56f * reach * f), p, .13f * s.scale * f, tint.mid, tint.hot);
                        Tile(p + Y * (.25f + .27f * Cos(i * 4)) * f, tint.mid, 2, 2);
                        break;
                    }
                    case DojoSpell.Collapse:
                    {
                        Vector3 knot = floor + Y * .93f;
                        if (s.age < s.delay)
                        {
                            Vector3 tangent = Vector3.Cross(Y, n);
                            float k = 1 - wind;
                            Vector3 p = knot + (n * Cos(spin) + tangent * Sin(spin)) * radius * k;
                            Vector3 end = p + (n * Sin(spin) - tangent * Cos(spin)) * k * .72f;
                            Shard(end, p, .1f * s.scale, tint.mid, tint.hot);
                            FlashPixel(p, tint.light);
                        }
                        else
                        {
                            float extent = radius * (1 - f * f);
                            Shard(knot + n * (extent * .1f), knot + n * extent + Y * Sin(i * 4) * .6f,
                                .157f * f * s.scale, tint.hot, tint.mid);
                        }
                        break;
                    }
                }
            }
            if (s.kind == DojoSpell.Collapse)
            {
                Vector3 core = floor + Y * .93f;
                float r = s.scale * (.21f + .44f * wind) * f;
                Orbit(core, across, up, r, r, Indigo, opacity);
                Orbit(core, across, up, r, .088f, hue.light, opacity);
                if (!compact)
                {
                    // Inclined counter-spinning halos emphasise the inward pull.
                    for (int j = 0; j < s.tier; ++j)
                    {
                        float a = j * PI / s.tier + spin;
                        var axis = across * Cos(a) + up * Sin(a);
                        var minor = (across * -Sin(a) + up * Cos(a)) * .42f;
                        Orbit(core, axis, minor, r * 1.64f, .096f, j == 0 ? accent : hue.light, opacity);
                    }
                }
                Star(core, r * (t > 0 ? 2.4f : .9f), accent);
            }
            else if (s.age >= s.delay)
            {
                if (s.kind == DojoSpell.Rise)
                {
                    Vector3 peak = floor + Y * (3.9f * force * Sin(PI * Pow(t, .55f)));
                    Shard(floor, peak, .39f * force * f, hue.mid, hue.hot);
                    if (!compact)
                    {
                        for (int j = 0; j < s.tier; ++j)
                        {
                            float u = Repeat(.3f + j * .33f + t, 1);
                            var ring = Vector3.Lerp(floor, peak, u);
                            Orbit(ring, s.dir, side, radius * (.51f - .18f * u), .095f,
                                j == 0 ? accent : hue.light, opacity, 8, spin + j);
                        }
                    }
                }
                else
                {
                    Orbit(floor, s.dir, side, radius * (1 - f * f), .28f * f, hue.light, opacity, 24);
                    Burst(floor, t, Min(radius, force * 1.6f), compact ? 5 : 12, hue.mid);
                    if (!compact)
                    {
                        var peak = floor + Y * (force * 3.45f * f * f);
                        Shard(floor, peak, .43f * force * f, hue.mid, Tint(hue.light, .15f));
                        Shard(floor, peak, .17f * force * f, White, Tint(hue.light, .42f));
                        Star(floor + .33f * f * Y, 1.11f * force * f * f, accent);
                    }
                }
            }
        }
    }
}
