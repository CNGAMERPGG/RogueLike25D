using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    internal static partial class DojoWavePath
    {
        // Each phase is independently sampleable. Show the exact start pose of
        // the return during its warning, including the projected air shadow.
        static void Moving(in DojoWaveSpec w, DojoWaveFrame f, float t, DojoWavePhase phase)
        {
            bool back = phase != DojoWavePhase.Main;
            if (phase == DojoWavePhase.Warning) t = 0;

            // A wall can shorten or deflect a slide. Use actual endpoints, never
            // the animation's planned travel. A stationary cut still has a width.
            Vector3 path = w.ground - w.origin;
            float length = path.magnitude;
            Vector3 along = length > .001f ? path / length : w.dir;
            Vector3 side = Vector3.Cross(Vector3.up, along);
            Vector3 middle = (w.origin + w.ground) * .5f;
            bool pinch = back && w.rank == 6;
            float width = phase == DojoWavePhase.Warning ? .06f : .1f + .024f * w.scale;

            if (phase == DojoWavePhase.Trace)
            {
                Vector3 pin = w.route == DojoWaveRoute.F2 ? middle : w.ground;
                Vector3 seam = side * (.53f * w.size * (1 - .85f * t));
                pin.y = .095f;
                f.Line(pin - seam, pin + seam, width * (1 - .5f * t));
                return;
            }

            switch (w.route)
            {
                case DojoWaveRoute.F1: // Lift the entire skid mark sideways.
                {
                    float push = back ? 1 - t : Clamp01((t - .14f) / .86f);
                    Vector3 span = along * Max(length * .5f, w.size * .42f);
                    Vector3 offset = (back ? side : -side) * push;
                    middle.y = .14f + .65f * push;
                    for (int sign = 1; sign >= (pinch ? -1 : 1); sign -= 2)
                        MArc(f, middle + offset * (.38f * w.distance * sign), span,
                            -offset * (.3f * w.size * sign), width);
                    break;
                }
                case DojoWaveRoute.F2: // Cross two canted bows at the exact midpoint.
                {
                    if (back)
                    {
                        MSeamCut(f, middle, side, along, w.size, width, t, w.rank);
                        break;
                    }
                    float spread = Max(0, .52f * w.size - length * .5f);
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Vector3 c = middle + (path * .5f + side * spread) * (sign * (1 - t));
                        c.y = .87f;
                        MArc(f, c, (side * .82f + along * (.37f * sign)) * w.size,
                            along * (.21f * sign * w.size), width);
                    }
                    break;
                }
                case DojoWaveRoute.F5: // Pursuit extends just one blade beyond the feet.
                {
                    Vector3 tip = w.ground + along * 1.05f;
                    if (back) MReverse(f, tip, along, side, w.size, width, t, w.rank);
                    else MPoint(f, w.origin, w.ground, tip, t, w.size, width, false);
                    break;
                }
                case DojoWaveRoute.J1:
                {
                    Vector3 c = w.ground + w.dir * (.68f * w.distance * t);
                    c.y = .09f + (w.height + 1.04f) * (1 - t * t);
                    for (int sign = 1; sign >= (pinch ? -1 : 1); sign -= 2)
                    {
                        float wing = (back ? 1 : -1) * (1 - t) * sign;
                        MArc(f, c + w.right * (w.size * wing),
                            w.right * w.size + Vector3.up * (.34f * wing),
                            -w.dir * (.42f * w.size), width, true);
                    }
                    break;
                }
                case DojoWaveRoute.J4:
                    MFissures(w, f, t, back, width);
                    break;
                case DojoWaveRoute.J5:
                {
                    Vector3 tip = w.center + w.dir * (.62f * w.distance);
                    if (back) MReverse(f, tip, w.dir, w.right, w.size, width, t, w.rank);
                    else MPoint(f, w.ground + Vector3.up * (1 + w.height), w.center, tip,
                        t, w.size, width, true);
                    break;
                }
                case DojoWaveRoute.I1:
                    MWall(w, f, t, back, width);
                    break;
                case DojoWaveRoute.I2: // Two edges, never a solid corridor.
                {
                    if (back)
                    {
                        MSeamCut(f, w.ground, side, along, w.size, width, t, w.rank);
                        break;
                    }
                    Vector3 pin = w.ground + Vector3.up * .82f;
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Vector3 start = w.origin + side * (sign * w.size) + Vector3.up * .32f;
                        f.Line(Vector3.Lerp(start, pin, t * t),
                            Vector3.Lerp(start, pin, .16f + .84f * t), width);
                    }
                    break;
                }
                case DojoWaveRoute.I3: // dir already points back down the entry line.
                {
                    float reach = Max(0, Vector3.Dot(w.origin - w.ground, w.dir));
                    float p = back ? 1 - t : t;
                    Vector3 c = w.ground + w.dir * (reach * p);
                    c.y = .78f;
                    float wing = pinch ? w.size * .42f * p : 0;
                    for (int sign = 1; sign >= (pinch ? -1 : 1); sign -= 2)
                        MArc(f, c + w.right * (sign * wing), w.right * (.48f * w.size),
                            w.dir * ((back ? .2f : -.2f) * w.size), width);
                    break;
                }
                case DojoWaveRoute.I6:
                    MFan(w, f, t, back, width);
                    break;
            }
        }

        static void MArc(DojoWaveFrame f, Vector3 center, Vector3 span, Vector3 bend,
            float width, bool shadow = false)
        {
            if (span.sqrMagnitude + bend.sqrMagnitude < .00001f)
            {
                f.Line(center, center, width, shadow);
                return;
            }
            Vector3 a = center - span + bend;
            for (int i = 1; i <= 12; i++)
            {
                float x = i / 6f - 1;
                Vector3 b = center + span * x + bend * (x * x);
                f.Line(a, b, width, shadow);
                a = b;
            }
        }

        // A single crosscut closes a twin-line attack. The final tier stops
        // precisely on the seam that becomes the lingering scar.
        static void MSeamCut(DojoWaveFrame f, Vector3 pin, Vector3 side, Vector3 along,
            float size, float width, float t, int rank)
        {
            float offset = (1 - t * (rank == 6 ? 1 : 2)) * size;
            pin.y = .34f;
            MArc(f, pin + side * offset, along * (.54f * size), side * (.25f * size), width);
        }

        static void MReverse(DojoWaveFrame f, Vector3 tip, Vector3 along, Vector3 side,
            float size, float width, float t, int rank)
        {
            // A short backsweep across the tip, not another full thrust.
            Vector3 c = tip - along * (size * t * 1.62f);
            c.y = .26f;
            bool pinch = rank == 6;
            float offset = pinch ? 1.15f * size * (1 - t) : 0;
            for (int sign = 1; sign >= (pinch ? -1 : 1); sign -= 2)
                MArc(f, c + side * (sign * offset), side * (1.45f * size), along * (.72f * size), width);
        }

        // One moving edge split at the landing point. Measuring the tail along
        // both legs avoids cutting the corner from air to ground in one frame.
        static void MPoint(DojoWaveFrame f, Vector3 start, Vector3 knee, Vector3 tip,
            float t, float size, float width, bool airborne)
        {
            float y = airborne ? .1f : .65f;
            start.y += y;
            knee.y = tip.y = y;
            float first = Vector3.Distance(start, knee);
            float last = Max(.001f, Vector3.Distance(knee, tip));
            float head = (first + last) * t;
            float tail = Max(0, head - 2.1f * size);
            if (tail <= first && first > .001f)
            {
                Vector3 a = Vector3.Lerp(start, knee, tail / first);
                Vector3 b = Vector3.Lerp(start, knee, head / first);
                f.Line(a, b, width, airborne);
            }
            if (head >= first || first <= .001f)
                f.Line(Vector3.Lerp(knee, tip, (tail - first) / last),
                    Vector3.Lerp(knee, tip, (head - first) / last), width);
        }

        static void MFissures(in DojoWaveSpec w, DojoWaveFrame f, float t, bool back, float width)
        {
            // Fixed vertices: as cracks grow, only each front changes. On the
            // return, bands travel inward; rank six also sends a matching
            // band out from the root. They meet halfway down each branch.
            Vector3 root = w.ground + Vector3.up * .09f;
            bool pinch = back && w.rank == 6;
            float to = back ? 1 - t * (pinch ? .5f : 1) : t;
            float from = back ? Max(pinch ? .5f : 0, to - .25f) : 0;
            for (int ray = -1; ray <= 1; ray++)
            {
                Vector3 dir = w.dir * (ray == 0 ? 1 : .85f) + w.right * (.53f * ray);
                Vector3 axis = dir * (w.size * (ray == 0 ? 1.94f : 1.66f));
                Vector3 a = root;
                for (int i = 1; i <= 8; i++)
                {
                    float u = i * .125f;
                    float tooth = i == 8 ? 0 : ((i + ray) % 2 == 0 ? .033f : -.033f);
                    Vector3 b = root + axis * u + w.right * (tooth * w.size);
                    if (u >= from) MFracture(f, a, b, i, from, to, width);
                    if (pinch && u - .125f <= 1 - from)
                        MFracture(f, a, b, i, 1 - to, 1 - from, width);
                    if (u >= to) break;
                    a = b;
                }
            }
        }

        static void MFracture(DojoWaveFrame f, Vector3 a, Vector3 b, int i, float from, float to, float width) =>
            f.Line(Vector3.Lerp(a, b, from * 8 - i + 1), Vector3.Lerp(a, b, to * 8 - i + 1), width);

        static void MWall(in DojoWaveSpec w, DojoWaveFrame f, float t, bool back, float width)
        {
            float push = back ? 1 : Clamp01((t - .17f) / .83f);
            Vector3 c = w.ground + w.dir * (.34f + w.distance * .27f * push) + Vector3.up * .94f;
            Vector3 half = w.right * w.size;
            if (!back)
            {
                float draw = Clamp01(t / .17f);
                MArc(f, c - half * (1 - draw), half * draw, Vector3.zero, width);
                return;
            }
            // Sweep across the wall, or pinch from both ends at full rank.
            bool pinch = w.rank == 6;
            for (int sign = 1; sign >= (pinch ? -1 : 1); sign -= 2)
            {
                Vector3 end = c + half * ((1 - t * (pinch ? 1 : 2)) * sign);
                f.Line(end, end - w.dir * 1.16f + Vector3.up * .24f, width);
            }
        }

        static void MFan(in DojoWaveSpec w, DojoWaveFrame f, float t, bool back, float width)
        {
            float p = back ? 1 - t : t;
            Vector3 root = w.ground + w.dir * (.28f * w.distance * p) + Vector3.up * .09f;
            bool pinch = back && w.rank == 6;
            if (pinch && p < .001f)
            {
                f.Line(root, root + Vector3.up * .24f, width);
                return;
            }
            float open = .08f + .92f * Sqrt(p);
            float radius = (2 + .64f * w.size) * open;
            Vector3 a = root;
            for (int i = -6; i <= 6; i++)
            {
                float angle = i * .17f * (pinch ? p : 1);
                Vector3 b = root + w.right * (w.size * 1.24f * Sin(angle) * open)
                    + Vector3.up * (radius * Cos(angle));
                if (i > -6) f.Line(a, b, width);
                if (i % 3 == 0) f.Line(root, b, width);
                a = b;
            }
        }
    }
}
