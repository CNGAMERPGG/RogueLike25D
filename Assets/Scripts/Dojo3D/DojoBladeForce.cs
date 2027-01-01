using UnityEngine;
using static UnityEngine.Mathf;
using E = Moonwell.Dojo3D.DojoElement;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoFX
    {
        int bladeTier = 1;

        // A small, tapered ink stroke. The vertices share the same pixel grid as
        // the sword. Long splinters still cost two triangles at any camera zoom.
        void Nib(Vector3 start, Vector3 end, float rootWidth, float tipWidth, Color32 color)
        {
            var a = Snap(start);
            var b = Snap(end);
            var side = Vector3.Cross(b - a, forward);
            if (side.sqrMagnitude < .00001f) return;
            side.Normalize();
            Quad(a - side * rootWidth, a + side * rootWidth,
                b + side * tipWidth, b - side * tipWidth, color, color);
        }

        // Follow the real socket every frame. The shimmer moves from guard to
        // tip, but the different elements keep their own places along the steel.
        void DrawForgedBlade()
        {
            var start = Vector3.Lerp(bladeBase, bladeEnd, .12f) + nudge;
            var ray = bladeEnd - start;
            var side = Vector3.Cross(ray, forward).normalized;
            if (side.sqrMagnitude < .001f) side = across;
            float w = Max(.036f, cell * .58f);
            int count = 3 + bladeTier;
            float phase = Repeat(time * 1.74f, 1);
            for (int i = 0; i < count; i++)
            {
                float t = (i + .55f) / count;
                var element = Pick(blade, i);
                var anchor = start + ray * t;
                float sway = Sin(i * 2.41f + beat * .83f);
                var drift = (side * ((i & 1) == 0 ? 1 : -1) + ray.normalized * .42f).normalized;
                float length = (.22f + .065f * bladeTier) * (.85f + .25f * sway);
                ForceAccent(element, anchor, drift, length, 1, i, bladeTier);
            }
            for (int i = 0; i < count; i++)
            {
                var hue = Pigment(Pick(blade, i));
                var a = start + ray * ((float)i / count);
                var b = start + ray * ((float)(i + 1) / count);
                float flare = Clamp01(1 - Abs((i + .5f) / count - phase) * 5);
                SegmentBand(a, b, w * (2.5f + flare), Tint(hue.dark, .78f));
                SegmentBand(a, b, w * 1.75f, hue.mid);
                SegmentBand(a, b, w, hue.hot);
                if (bladeTier > 1)
                {
                    var offset = side * (w * (3.7f + flare));
                    Nib(a + offset, b + offset, w * .82f, w * .39f, Tint(hue.light, .88f));
                }
            }
            Tile(start + ray * phase, White, 2, 2);
        }

        // No free-floating sigils. All four profiles spring directly from the
        // cutting edge, with inertia following the direction of each strike.
        void ForceAccent(E element, Vector3 p, Vector3 flow, float length,
            float opacity, int seed, int tier)
        {
            if (length < .075f || opacity < .07f || element == E.None) return;
            var hue = Pigment(element);
            var dark = Tint(hue.dark, opacity);
            var mid = Tint(hue.mid, opacity);
            var light = Tint(hue.light, opacity);
            var hot = Tint(hue.hot, opacity);
            float sign = (seed & 1) == 0 ? 1 : -1;
            float sway = Sin(seed * 1.73f + beat * .77f);
            var side = Vector3.Cross(flow, forward).normalized;
            if (side.sqrMagnitude < .001f) side = across;
            side *= sign;
            float w = Max(cell * .53f, length * .063f);
            var ray = flow * length;

            switch (element)
            {
                case E.Fire:
                {
                    // Bent, torn flame with a short yellow root and a free cinder.
                    var knee = p + ray * .46f + up * (length * .21f) + side * (sway * w);
                    var end = p + ray * .92f + up * (length * (.38f + .16f * sway));
                    Nib(p, knee, w * 3.2f, w * 2.4f, dark);
                    Nib(knee, end, w * 2.6f, 0, dark);
                    Nib(p, knee, w * 2.3f, w * 1.5f, mid);
                    Nib(knee, end, w * 1.7f, 0, mid);
                    Nib(p, knee, w * 1.35f, w * .48f, light);
                    Nib(p, p + (knee - p) * .72f, w * .8f, 0, hot);
                    Tile(end + up * (w * 2) + side * (w * 2 * sway), mid);
                    if (tier == 3)
                    {
                        var fork = knee + ray * .26f + side * (w * 4.3f);
                        Nib(knee, fork, w * 1.6f, 0, light);
                        Tile(fork + ray * .17f, hot);
                    }
                    break;
                }
                case E.Frost:
                {
                    // Hard chipped facets with a bright ridge facing the camera.
                    var tip = Snap(p + ray);
                    var root = Snap(p - ray * .09f);
                    var ridge = Snap(p + ray * .28f);
                    var wing = side * (w * 2.45f);
                    Quad(root, ridge - wing, tip, ridge + wing, dark, mid);
                    Quad(root, ridge, tip, ridge + wing, mid, light);
                    Nib(ridge, tip, w, 0, hot);
                    Tile(tip + side * (3 * w), light);
                    if (tier > 1)
                    {
                        var chip = p + ray * .54f - wing * 1.67f;
                        Nib(chip, chip + ray * .38f, w * 1.2f, 0, light);
                        if (tier == 3) Tile(chip - wing, hot, 1, 2);
                    }
                    break;
                }
                case E.Thunder:
                {
                    // Elbows move on the ink clock, not once per rendered frame.
                    var arc = side * ((1.4f + .72f * sway) * w);
                    var a = p + ray * .39f + arc;
                    var b = p + ray * .57f - arc;
                    var end = p + ray + arc * .67f;
                    SegmentBand(p, a, w * 2.05f, dark);
                    SegmentBand(a, b, w * 1.85f, mid);
                    Nib(b, end, w * 2.1f, 0, mid);
                    Nib(p, a, w, w, hot);
                    Nib(a, b, w, w, hot);
                    Nib(b, end, w, 0, hot);
                    if (tier > 1)
                    {
                        var elbow = a + arc * 1.57f + ray * .13f;
                        Nib(a, elbow, w, w * .67f, light);
                        Nib(elbow, elbow + ray * .24f, w * .8f, 0, hot);
                        if (tier == 3) Tile(b - arc, hot, 2);
                    }
                    break;
                }
                case E.Wind:
                {
                    var bend = side * (length * .13f);
                    var knee = p + ray * .65f + bend;
                    var tip = p + ray * 1.27f;
                    Nib(p, knee, 0, w * 1.39f, mid);
                    Nib(knee, tip, w * 1.39f, 0, hot);
                    Nib(p - bend, knee - bend, w * .77f, 0, light);
                    var leaf = knee + bend * (1.42f + sway * .59f);
                    Nib(leaf, leaf + ray * .17f + side * w, w, 0, Tint(Ink(0xC5F265), opacity));
                    if (tier == 3) Nib(knee + bend, tip + bend * .42f, w, 0, light);
                    break;
                }
            }
        }
    }
}
