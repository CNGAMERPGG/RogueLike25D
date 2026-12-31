using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    // Painted directly into the dojo's pixel mesh, in world space, after Step.
    // The paths/radii are the actual combat shapes. No per-bolt GameObjects.
    internal sealed partial class DojoFX
    {
        internal void DrawSpell(in DojoSpellCast s, CragBounds bounds)
        {
            if (disposed || points.Count > 36000) return;
            dirty = true;
            var mask = s.mods.infusion.Mask;
            var hue = Pigment(Pick(mask, 0));
            if (!s.repeat && s.age < .15f)
            {
                float f = 1 - s.age / .15f;
                Star(s.tip, .63f * f, hue.light);
                Arc(s.tip, s.dir, .67f - .4f * f, .084f, 0, Tau, Gold, Lemon, f, 5);
            }
            if (s.kind == DojoSpell.Bolt) Comet(s, hue);
            else if (s.kind == DojoSpell.Fan) Crescent(s, mask, bounds);
            else SpellSeal(s, hue);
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
                return;
            }
            float d = s.Distance;
            Vector3 p = s.Head(d);
            float r = s.radius * (s.repeat ? .76f : 1f);
            Vector3 back = s.Head(Max(0, d - 2.1f));
            Shard(back, p + s.dir * r, r * .68f, Tint(hue.dark, .25f), hue.light);
            Shard(s.Head(Max(0, d - 1.4f)), p, r * .29f, hue.mid, White);
            // Four-pointed comet with a brass orbit around a faceted core.
            Vector3 x = across * r, y = up * r;
            Quad(p - y, p - x, p + y, p + x, hue.mid, hue.hot);
            Star(p, r * 1.55f, hue.light);
            float angle = s.age * 17;
            Arc(p, s.dir, r * 1.27f, .059f, angle, Tau, Gold, Lemon, .93f, 7);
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
            const int segments = 36;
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
                    InkBand(pivot, pivot, previous, ray, radius - w * 2.86f, radius - w * 2.58f, Gold, opacity);
                    if (i % 6 == 0) Star(pivot + ray * d, w * 1.73f, hue.light);
                    Tile(pivot + ray * (d - w * (1.76f + Sin(i * 5 + time * 8))), Tint(hue.light, opacity));
                }
                visible = clear;
                previous = ray;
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
            float opacity = f * (s.repeat ? .43f : 1f);
            // A stationary outer circle lets the player see the exact area
            // before the inner ring contracts or the falling star lands.
            Arc(floor, s.dir, radius, .088f, spin, Tau, hue.mid, hue.hot, opacity);
            Arc(floor, s.dir, radius * .86f, .056f, -spin, Tau, Gold, Lemon, opacity, 5);
            if (s.age < s.delay)
            {
                Arc(floor, s.dir, radius * wind, .094f, 0, Tau, hue.dark, hue.mid, opacity);
                if (s.kind == DojoSpell.Fall)
                {
                    var p = floor + Y * (5.7f * (1 - wind * wind));
                    Shard(p + Y * 2.65f, p, .32f * s.scale, hue.mid, hue.hot);
                    Shard(p + Y * 1.8f, p, .15f * s.scale, Lemon, White);
                    Star(p, .64f * s.scale, Gold);
                    Arc(p, s.dir, .68f * s.scale, .082f, spin, Tau, hue.mid, White, 1, 6);
                }
            }
            int count = s.repeat ? 6 : 12;
            for (int i = 0; i < count; i++)
            {
                float a = Tau * i / count;
                var tint = Pigment(Pick(s.mods.infusion.Mask, i));
                Vector3 n = new Vector3(Cos(a), 0, Sin(a));
                if (i % 2 == 0) FlashPixel(floor + n * radius, Tint(tint.light, opacity));
                switch (s.kind)
                {
                    case DojoSpell.Rise:
                    {
                        float h = (.13f + (i % 2 == 0 ? 2.6f : 1.5f) * Sin(PI * Pow(t, .55f))) * Sqrt(s.scale);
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
                Arc(core, s.dir, r, r, 0, Tau, Indigo, hue.light, .96f);
                Star(core, r * (t > 0 ? 2.4f : .9f), Lemon);
            }
            else if (s.age >= s.delay)
            {
                if (s.kind == DojoSpell.Rise)
                {
                    Vector3 peak = floor + Y * (3.9f * Sqrt(s.scale) * Sin(PI * Pow(t, .55f)));
                    Shard(floor, peak, .39f * s.scale * f, hue.mid, hue.hot);
                    Arc(peak, s.dir, radius * .56f, .085f, spin, Tau, Gold, Lemon, opacity, 5);
                }
                else
                {
                    Arc(floor, s.dir, radius * (1 - f * f), .28f * f, spin, Tau, hue.mid, White, opacity);
                    Burst(floor, t, Sqrt(s.scale) * 1.6f, 12, hue.mid);
                }
            }
        }
    }
}
