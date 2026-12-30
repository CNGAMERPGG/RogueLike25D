using UnityEngine;
using static UnityEngine.Mathf;
using E = Moonwell.Dojo3D.DojoElement;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoFX
    {
        // Orthographic camera-facing strokes share the dojo's depth-tested dynamic mesh.
        // One ink cell covers two pixels of the world render target at the default zoom.
        readonly Camera pixelView;
        Vector3 across, up, forward, dx, dy, nudge;
        float cell, density;
        int beat;

        readonly struct Ramp
        {
            public readonly Color32 dark, mid, light, hot;
            public Ramp(int a, int b, int c, int d)
            {
                dark = Ink(a); mid = Ink(b); light = Ink(c); hot = Ink(d);
            }
        }

        static readonly Ramp Normal = new Ramp(0x0D798E, 0x28DADB, 0x9EFFF7, 0xFFFFE6);
        static readonly Ramp Bolt = new Ramp(0x6320B9, 0xBA70FF, 0xE1AEFF, 0xFFF1FF);
        static readonly Ramp Ice = new Ramp(0x196FD5, 0x49CAFF, 0xA7F0FF, 0xF2FFFF);
        static readonly Ramp Flame = new Ramp(0xCA2436, 0xFF7228, 0xFFE045, 0xFFF8B2);
        static readonly Ramp Air = new Ramp(0x1E997E, 0x63E89E, 0xADF9B7, 0xE0FFCE);

        static Ramp Pigment(E e)
        {
            if ((e & E.Thunder) != 0) return Bolt;
            if ((e & E.Frost) != 0) return Ice;
            if ((e & E.Fire) != 0) return Flame;
            if ((e & E.Wind) != 0) return Air;
            return Normal;
        }

        internal static Color32 ElementColor(E e) =>
            e == E.Thunder || e == E.Frost || e == E.Fire || e == E.Wind ? Pigment(e).mid : White;

        // Distribute every active element along the stroke rather than blending into grey.
        static E Pick(E e, int index)
        {
            int bits = (int)e;
            if ((bits & (bits - 1)) == 0) return e;
            int count = 0;
            for (int n = bits; n != 0; n &= n - 1) count++;
            for (int i = index % count; i > 0; --i) bits &= bits - 1;
            return (E)(bits & -bits);
        }

        void PrepareInk()
        {
            var rot = pixelView ? pixelView.transform.rotation : Quaternion.Euler(38f, 0f, 0f);
            across = rot * Vector3.right;
            up = rot * Y;
            forward = rot * Vector3.forward;
            // Snap relative to world space so camera following never re-seeds a pattern.
            float pixel = pixelView ? 2f * pixelView.orthographicSize / Max(1, pixelView.pixelHeight) : 18.4f / 432;
            cell = pixel * Max(1, RoundToInt(.085f / pixel));
            density = 1f / cell;
            dx = across * cell;
            dy = up * cell;
            nudge = forward * -.065f;
            beat = FloorToInt(time * 14);
        }

        Vector3 Snap(Vector3 world)
        {
            float x = Vector3.Dot(world, across) * density;
            float y = Vector3.Dot(world, up) * density;
            return world + dx * (Round(x) - x) + dy * (Round(y) - y);
        }

        void InkBand(Vector3 a, Vector3 b, Vector3 x, Vector3 y, float inner, float outer,
            Color32 c, float opacity)
        {
            var tone = Tint(c, opacity);
            Quad(Snap(a + x * inner), Snap(b + y * inner), Snap(b + y * outer), Snap(a + x * outer), tone, tone);
        }

        void Tile(Vector3 center, Color32 ink, int width = 1, int height = 1)
        {
            var a = Snap(center) + nudge - dx * (width / 2 + .5f) - dy * (height / 2 + .5f);
            var b = a + dx * width;
            Quad(a, b, b + dy * height, a + dy * height, ink, ink);
        }

        int Span(Vector3 delta) => Clamp(CeilToInt(Max(Abs(Vector3.Dot(delta, across)),
            Abs(Vector3.Dot(delta, up))) * density), 1, 128);

        void Line(Vector3 a, Vector3 b, Color32 ink, int diameter = 1)
        {
            int n = Span(b - a);
            for (int i = 0; i <= n; ++i)
                Tile(Vector3.LerpUnclamped(a, b, (float)i / n), ink, diameter, diameter);
        }

        void FlashPixel(Vector3 center, Color32 ink)
        {
            Tile(center, ink, 3);
            Tile(center, ink, 1, 3);
            Tile(center, White);
        }

        void Lightning(Vector3 a, Vector3 b, int seed, float kink, bool fork = false)
        {
            var delta = b - a;
            var ortho = Vector3.Cross(delta, forward).normalized;
            int count = Clamp(CeilToInt(delta.magnitude * 3), 3, 13);
            var p = a;
            for (int i = 1; i <= count; i++)
            {
                float offset = ((seed + i) % 2 == 0 ? 1 : -1) * (.75f + .25f * Sin(7 * seed + 4 * i));
                var next = i == count ? b : a + delta * ((float)i / count) + ortho * (offset * kink);
                Line(p, next, Bolt.mid, 2);
                Line(p, next, Bolt.hot);
                if (fork && i == count / 2)
                {
                    var elbow = next + ortho * (offset * kink * 1.6f) + delta * .1f;
                    Line(next, elbow, Bolt.light);
                    Line(elbow, elbow + delta * .16f, Bolt.mid);
                }
                p = next;
            }
        }

        // Diamond silhouette in two facets. The same shape makes small blade chips
        // and the orbiting ice knives. The ridge always faces the viewer.
        void Splinter(Vector3 a, Vector3 b, float width, Ramp hue)
        {
            int n = Span(b - a);
            var side = Vector3.Cross(b - a, forward).normalized;
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                var p = Vector3.LerpUnclamped(a, b, t);
                float half = width * Max(0f, Min(t * 3.2f, (1f - t) * 1.46f));
                if (half > cell * .55f)
                {
                    Line(p - side * half, p, hue.dark);
                    Line(p, p + side * half, hue.mid);
                }
                Tile(p, t > .33f ? hue.hot : hue.light);
            }
        }

        void Detail(E e, Vector3 pos, Vector3 dir, float size, int seed)
        {
            float sign = seed % 2 == 0 ? -1f : 1f;
            float drift = Sin(beat * 2.8f + seed);
            var start = pos + nudge;
            var end = start + dir * (.54f * size);
            switch (e)
            {
                case E.Thunder:
                    Lightning(start, end + up * (.26f * sign * size), seed + beat, size * .12f);
                    break;
                case E.Frost:
                    Splinter(start, end + up * (.26f * size), .15f * size, Ice);
                    Tile(end + dy * (sign * 2.5f), Ice.light);
                    break;
                case E.Fire:
                    end = Vector3.Lerp(start, end, .7f) + up * (size * (.29f + .12f * drift));
                    var elbow = (start + end) * .5f + dx * (drift * 1.7f);
                    Line(start, elbow, Flame.mid, 2);
                    Line(elbow, end, Flame.dark, 2);
                    Line(start, elbow, Flame.light);
                    Tile(end + dy * 2 + dx * sign, Flame.mid);
                    break;
                case E.Wind:
                    var turn = (start + end) * .5f + dy * sign;
                    Line(start, turn, Air.light);
                    Line(turn, end, Air.mid);
                    Tile(end + dy * sign * 2, Ink(0xB9F666), 2);
                    break;
            }
        }
    }
}
