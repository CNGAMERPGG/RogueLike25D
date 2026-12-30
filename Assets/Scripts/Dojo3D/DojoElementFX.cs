using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Moonwell.Dojo3D.DojoElements;
using E = Moonwell.Dojo3D.DojoElement;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoFX
    {
        struct ElementCue
        {
            public E elements;
            public Vector3 point, end;
            public float start, life, scale;
            public string mark;
        }

        struct WaveCue
        {
            public E elements;
            public Vector3 point, dir;
            public float radius, progress;
            public DojoWave shape;
        }

        readonly List<ElementCue> effects = new List<ElementCue>(64);
        readonly List<WaveCue> waves = new List<WaveCue>(24);
        E blade;
        Vector3 bladeBase, bladeEnd;

        void BeginElementStep()
        {
            blade = E.None;
            waves.Clear();
            for (int i = effects.Count - 1; i >= 0; i--)
                if (time - effects[i].start >= effects[i].life) effects.RemoveAt(i);
            PrepareInk();
        }

        // Current pose and projectile geometry are replaced by each substep. Render
        // only the last sample, while short-lived hits survive skipped render frames.
        internal void Blade(E elements, Vector3 hilt, Vector3 tip)
        {
            blade = elements; bladeBase = hilt; bladeEnd = tip;
            dirty = true;
        }

        internal void Wave(DojoWave shape, E elements, Vector3 center, Vector3 direction,
            float radius, float progress)
        {
            if (radius <= 0 || waves.Count == 24) return;
            waves.Add(new WaveCue { shape = shape, elements = elements, point = center,
                dir = Facing(direction), radius = radius, progress = Clamp01(progress) });
            dirty = true;
        }

        internal void ElementHit(E elements, Vector3 center, float scale)
        {
            if (elements == E.None) return;
            float life = elements switch
            {
                Blizzard or Tornado or Storm => 1.5f,
                Shatter or Overload => .44f,
                Steam => .59f,
                _ => .30f
            };
            AddEffect(null, elements, center, default, life, scale);
        }

        internal void Chain(Vector3 from, Vector3 to) =>
            AddEffect("chain", E.Thunder, from, to, .23f, 1);

        internal void ModMark(string id, Vector3 center, float scale, float life = .24f) =>
            AddEffect(id, E.None, center, default, life, scale);

        void AddEffect(string mark, E elements, Vector3 center, Vector3 end, float life, float scale)
        {
            // Multiple contacts of one sweep often cover the same floor. Keep damage
            // independent but coalesce near-identical flashes, preserving spin phase.
            for (int i = effects.Count - 1; i >= 0; --i)
            {
                var prev = effects[i];
                // Simultaneous storms at several posts can make N² real damage links.
                // Keep the first path to each endpoint in a pulse, not a solid web.
                if (mark == "chain" && prev.mark == mark && time - prev.start < .10f &&
                    (prev.end - end).sqrMagnitude < .04f) return;
                if (prev.mark != mark || prev.elements != elements ||
                    (prev.point - center).sqrMagnitude > .36f || (prev.end - end).sqrMagnitude > .36f) continue;
                if (life > 1f)
                {
                    prev.life = time - prev.start + life;
                    prev.scale = scale;
                    prev.point = center;
                    effects[i] = prev;
                    return;
                }
                if (time - prev.start < .08f) return;
            }
            if (effects.Count == 64) effects.RemoveAt(0);
            effects.Add(new ElementCue { mark = mark, elements = elements, point = center, end = end,
                scale = Clamp(scale, .5f, 2f), start = time, life = life });
            dirty = true;
        }

        void DrawElements()
        {
            // Budget the shared 16-bit mesh. The blade, live projectiles and actual
            // lightning links have priority over repeated impact decorations.
            for (int i = waves.Count - 1; i >= 0 && points.Count < 39000; --i)
                DrawWave(waves[i]);
            for (int i = effects.Count - 1; i >= 0 && points.Count < 48000; --i)
            {
                var c = effects[i];
                if (c.mark == "chain")
                    Lightning(c.point, c.end, beat + i, .19f * (1 - (time - c.start) / c.life), true);
            }
            for (int i = effects.Count - 1; i >= 0; --i)
            {
                var c = effects[i];
                if (c.mark == "chain") continue;
                float age = time - c.start;
                if (points.Count >= 55000)
                {
                    FlashPixel(c.point + Y, ElementColor(Pick(c.elements, i)));
                    continue;
                }
                if (c.mark != null) DrawMark(c, age / c.life);
                else DrawReaction(c, age);
            }
            if (blade != E.None && (bladeEnd - bladeBase).sqrMagnitude > .01f)
                DrawBlade();
        }

        void DrawBlade()
        {
            var start = Vector3.Lerp(bladeBase, bladeEnd, .12f) + nudge;
            var ray = bladeEnd - start;
            int n = Span(ray);
            for (int i = 0; i <= n; i++)
            {
                var p = start + ray * ((float)i / n);
                var hue = Pigment(Pick(blade, i / 4));
                Tile(p, hue.mid, 2, 2);
                Tile(p, hue.hot);
            }
            int count = Clamp(n / 4, 2, 4);
            for (int i = 0; i < count; i++)
            {
                var p = start + ray * ((i + .51f) / count);
                var direction = (up * (.8f + .4f * Sin(beat + i)) + across * (i % 2 == 0 ? -.75f : .75f)).normalized;
                Detail(Pick(blade, i), p, direction, .49f + .18f * Sin(i * 2 + beat), i);
            }
        }

        void DrawWave(WaveCue w)
        {
            float r = w.radius;
            Vector3 dir = w.dir, side = Vector3.Cross(Y, dir);
            if (w.shape == DojoWave.Ground)
            {
                var p = w.point + Y * .08f;
                Wheel(p, r, Pigment(w.elements), 0, Tau, 2);
                Wheel(p, r * .82f, Pigment(Pick(w.elements, 1)), w.progress, Tau, 1, 7);
                for (int i = 0; i < 12; i++)
                {
                    var ray = Radial(i * Tau / 12);
                    Detail(Pick(w.elements, i), p + ray * r, Y, .84f, i);
                }
                return;
            }
            if (w.shape == DojoWave.Thrust)
            {
                var back = w.point - dir * Max(.84f, r * 1.6f);
                Splinter(back, w.point + dir * .52f, r * .32f, Pigment(w.elements));
                for (int i = 0; i < 6; i++)
                {
                    float t = .33f + .33f * (i / 2);
                    var p = Vector3.Lerp(w.point, back, t) + side * (i % 2 == 0 ? r : -r) * t;
                    Line(w.point, p, Pigment(Pick(w.elements, i)).mid);
                    Detail(Pick(w.elements, i), p, -dir, .78f, i);
                }
                return;
            }
            bool vertical = w.shape == DojoWave.Rise;
            if (vertical) side = Y;
            int n = Clamp(CeilToInt(r * density * 2.8f), 18, 112);
            for (int i = 0; i <= n; i++)
            {
                float u = i * 2f / n - 1f;
                var p = w.point + side * (u * r) - dir * ((vertical ? .43f : .62f) * u * u * r);
                var element = Pick(w.elements, i / 6);
                var hue = Pigment(element);
                float width = 1 - u * u;
                var inward = -(dir + side * u).normalized;
                Tile(p + inward * (.22f * width), hue.dark, 2, 2);
                Tile(p + inward * (.11f * width), hue.mid, 2, 2);
                Tile(p, i % 4 == 1 ? hue.light : hue.hot);
                if (i % 5 == 2) Detail(element, p + inward * .10f, inward, .60f + .65f * width, i);
            }
        }

        static Vector3 Radial(float angle) => new Vector3(Cos(angle), 0, Sin(angle));

        void Wheel(Vector3 center, float radius, Ramp hue, float start, float length,
            int thickness, int skip = 0, float climb = 0, bool shadow = false)
        {
            int n = Clamp(CeilToInt(radius * Abs(length) * density), 10, 240);
            for (int i = 0; i <= n; ++i)
            {
                if (skip > 0 && i % skip < 2) continue;
                float u = (float)i / n;
                var p = center + Radial(start + length * u) * radius + Y * (climb * u);
                Tile(p, shadow ? hue.dark : i % 12 < 6 ? hue.mid : hue.light, thickness, thickness);
            }
        }

        void DrawMark(ElementCue c, float t)
        {
            var p = c.point + Y * .1f;
            float f = 1 - t;
            switch (c.mark)
            {
                case "poise":
                    for (int i = 0; i < 4; ++i)
                        Wheel(p + Y * (.73f + t), .7f + t * .29f, Flame, i * PI * .5f, 1.21f, 2);
                    break;
                case "sunder":
                    p += Y * (1.24f + t * .34f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var v = p + dx * (side * (2 + 3 * t));
                        Tile(v, Ember, 3, 4);
                        Tile(v + dy, Gold, 3);
                        Tile(v - dy * 2 - dx * side, Gold, 2);
                    }
                    break;
                case "pull":
                    for (int i = 0; i < 7; i++)
                    {
                        var arm = Radial(i * Tau / 7 + t * .49f);
                        Line(p + arm * f * c.scale * 1.8f, p + arm * f * c.scale * .9f, Air.light);
                    }
                    break;
                case "delay":
                    Wheel(p, c.scale, Flame, -PI * .5f, Tau * f, 1, 8);
                    Line(p, p + Radial(Tau * t) * (.53f * c.scale), Lemon);
                    break;
                case "multi":
                    for (int i = 0; i < 3; i++)
                    {
                        var at = p + Y * .88f + dx * ((i-1) * 3);
                        Line(at - (up + across) * .37f * f, at + (up + across) * .46f * f, Lemon);
                    }
                    break;
            }
        }

        void DrawReaction(ElementCue c, float age)
        {
            float t = age / c.life, f = 1 - t, release = 1 - f * f;
            float s = c.scale, radius = 2.4f * s;
            var floor = c.point + Y * .09f;
            var center = floor + Y * .94f;
            float spin = age * 6f;
            float sustain = Min(1, Min(.46f + age * 4f, (c.life - age) * 3.6f));
            switch (c.elements)
            {
                case Shatter:
                    for (int i = 0; i < 10; i++)
                    {
                        var ray = Radial(Tau * i / 10);
                        var p = floor + ray * (radius * (.22f + release * .42f));
                        var tip = p + (ray + Y * (i % 2 == 0 ? 1.6f : .89f)) * (s * .89f * Sin(PI * (.14f + t * .86f)));
                        Splinter(p, tip, .28f * s, Ice);
                        if (i % 2 == 0 && t < .7f) Lightning(center, tip, beat + i, .19f, true);
                        Tile(tip + ray * .29f + Y * f * .36f, Ice.light, 2, 2);
                    }
                    break;
                case Overload:
                    Wheel(floor, radius * (.14f + release * .86f), Flame, 0, Tau, t < .56f ? 2 : 1, 13);
                    for (int j = 0; j < 12; j++)
                    {
                        float a = Tau * j / 12;
                        var ray = across * Cos(a) + up * Sin(a);
                        var tip = center + ray * s * (j % 2 == 0 ? 1.75f : 1.14f) * (.3f + .7f * release);
                        Splinter(Vector3.Lerp(center, tip, t * t), tip, s * .34f * f, Flame);
                    }
                    for (int sign = -1; sign <= 1; sign += 2)
                        Lightning(center, center + across * sign * radius * (.66f + release * .34f), beat, .29f * f, true);
                    break;
                case Steam:
                    Wheel(floor, radius * release, Normal, t, Tau, 1, 15);
                    for (int i = 0; i < 8; i++)
                    {
                        var ray = Radial(i * Tau / 8);
                        var p = floor + ray * radius * (.18f + .58f * release);
                        var drift = Y * (.34f + t * (1.32f + .34f * (i % 3)));
                        Puff(p + drift, s * (.32f + .31f * Sin(t * PI)) * Min(1f, f * 4f));
                        Detail(ray.x < 0 ? E.Frost : E.Fire, p, Y, 1.24f * f, i);
                    }
                    break;
                case Storm:
                    var cloud = center + Y * (1.57f + .24f * Sin(t * PI));
                    for (int i = 0; i < 3; i++)
                    {
                        Wheel(cloud + Y * (.38f * i), (.36f + i * .24f) * radius, Air,
                            spin + i * 1.9f, 5.3f, i == 1 ? 3 : 2, 0, .33f);
                    }
                    if (Repeat(age, .375f) < .20f) Lightning(cloud, center, beat, .27f, true);
                    Wheel(floor, radius * (.5f + release * .5f), Air, -spin, Tau, 1, 11);
                    break;
                case Blizzard:
                    Wheel(center, radius * .81f, Air, spin, Tau, 2, 17);
                    Wheel(center, radius, Air, spin * .73f, Tau, 1, 14);
                    for (int i = 0; i < 6; ++i)
                    {
                        float angle = spin + i * Tau / 6;
                        var a = center + Radial(angle) * (.77f * radius);
                        var b = center + Radial(angle + .58f * sustain) * (.96f * radius);
                        Splinter(a, b, s * .24f * sustain, Ice);
                    }
                    break;
                case Tornado:
                    // A narrow foot and open, stepped spirals leave the target visible.
                    for (int i = 0; i < 4; i++)
                    {
                        var start = floor + Y * (.61f * i * sustain);
                        float width = radius * (.17f + .18f * i) * (.33f + .67f * sustain);
                        float a = spin * 1.67f + i * 2.1f;
                        Wheel(start, width, Flame, a, 5f, 5, 0, sustain, true);
                        Wheel(start + dy, width, Flame, a, 5f, 3, 0, sustain);
                        Wheel(start, width + .27f * s, Air, a + PI, 3.8f, 2, 0, sustain);
                        Detail(E.Fire, start + Radial(a + 5f) * width + Y * sustain, Y, s * sustain, i);
                    }
                    break;
                default:
                    if (s > 1f)
                        Wheel(floor, 1.45f * s * (.52f + .48f * release), Pigment(c.elements), spin, Tau, 1, 9);
                    for (int i = 0; i < 6; i++)
                    {
                        var ray = Radial(Tau * i / 6);
                        var p = center + ray * (s * (.18f + release * .63f)) + Y * (.19f * (i % 3) - t * .3f);
                        Detail(Pick(c.elements, i), p, ray, s * f, i);
                    }
                    break;
            }
        }

        void Puff(Vector3 center, float radius)
        {
            int limit = Min(15, RoundToInt(radius * density));
            for (int j = -limit; j <= limit; j++)
            {
                int width = RoundToInt(Sqrt(limit * limit - j * j));
                Color32 tier = j > limit / 3 ? White : j > -limit / 2 ? Ink(0xDADFF0) : Ink(0x9CAAC7);
                Tile(center + dy * j, tier, width * 2 + 1);
            }
        }
    }
}
