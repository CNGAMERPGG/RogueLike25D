using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoFX
    {
        static readonly Ramp Danger = new Ramp(0x94142E, 0xFF4939, 0xFF9C4A, 0xFFE8A1);

        // Called for each sparring partner between Step and Flush. No shared attack timer
        // or queued trails: interrupting a windup removes its warning in the same step.
        internal void Enemy(SentinelPhase phase, SentinelSkill skill, Vector3 origin, Vector3 facing,
            Vector3 body, Vector3 tip, float progress)
        {
            float p = Clamp01(progress);
            var dir = Facing(facing);
            var side = Vector3.Cross(Y, dir);
            var foot = new Vector3(body.x, .10f, body.z);

            if (phase == SentinelPhase.Broken || phase == SentinelPhase.Down || phase == SentinelPhase.Respawn)
            {
                EnemyRecovery(phase, foot, p);
                return;
            }

            if (phase != SentinelPhase.Windup && phase != SentinelPhase.Strike)
            {
                // A small, open notch indicates facing without obscuring elemental marks.
                var front = foot + dir * .83f;
                Line(front - dir * .19f - side * .22f, front, Danger.mid);
                Line(front - dir * .19f + side * .22f, front, Danger.mid);
                return;
            }

            // Use the locked origin even when the attacker moves three metres in a thrust.
            origin.y = foot.y;
            var center = skill == SentinelSkill.Slam ? origin + dir * SentinelRules.SlamOffset : origin;
            bool winding = phase == SentinelPhase.Windup;
            if (winding || p <= .5f)
            {
                float fill = winding ? p * .84f : .84f + p * .32f;
                if (skill == SentinelSkill.Thrust)
                    ThrustWarning(origin, dir, side, fill);
                else
                    RadialWarning(center, dir, side, skill == SentinelSkill.Slam, fill);
                if (fill > .73f) FlashPixel(tip, fill > .9f ? Danger.hot : Danger.light);
            }
            if (winding || p < .28f || p >= .85f) return;

            float heat = Min(InverseLerp(.28f, .5f, p), InverseLerp(.85f, .5f, p));
            float after = InverseLerp(.5f, .85f, p);
            Star(tip, .34f * heat, Danger.light);
            switch (skill)
            {
                case SentinelSkill.Sweep:
                    SweepStroke(origin + Y * .9f, dir, p, heat);
                    break;
                case SentinelSkill.Thrust:
                    var start = origin + Y * 1.05f;
                    var end = start + dir * (SentinelRules.ThrustRange * InverseLerp(.28f, .5f, p));
                    Shard(start, end, .25f * heat, Danger.dark, Danger.mid);
                    Shard(start + dir * .5f, end, .10f * heat, Danger.light, White);
                    if (p >= .5f) Burst(end, after, .88f, 8, Danger.light);
                    break;
                case SentinelSkill.Slam:
                    if (p >= .5f) SlamImpact(center, dir, after);
                    break;
            }
        }

        void RadialWarning(Vector3 center, Vector3 dir, Vector3 side, bool slam, float fill)
        {
            float half = slam ? PI : SentinelRules.SweepHalfAngle * Deg2Rad;
            float radius = slam ? SentinelRules.SlamRadius : SentinelRules.SweepReach;
            var edge = fill > .92f ? Danger.hot : Danger.light;
            Arc(center, dir, radius, radius, -half, 2 * half, Danger.dark, Danger.mid, .26f);
            Arc(center, dir, radius, .13f, -half, 2 * half, Danger.mid, edge, 1f);
            Arc(center, dir, radius * fill, radius * fill, -half, 2 * half, Danger.mid, Danger.light, .23f);
            Arc(center, dir, radius * fill, .09f, -half, 2 * half, edge, Danger.hot, .95f);
            if (!slam)
            {
                var mid = center + dir * (radius * Cos(half));
                var offset = side * (radius * Sin(half));
                Line(center, mid + offset, Danger.mid);
                Line(center, mid - offset, Danger.mid);
                return;
            }
            // Converging cardinal marks differentiate an impact from a sweeping edge.
            for (int i = 0; i < 4; ++i)
            {
                var axis = Radial(i * PI * .5f);
                var point = center + axis * Lerp(1.4f, .16f, fill);
                Line(point, point + axis * .33f, edge);
            }
        }

        void ThrustWarning(Vector3 start, Vector3 dir, Vector3 side, float fill)
        {
            var width = side * SentinelRules.ThrustWidth;
            var end = start + dir * SentinelRules.ThrustRange;
            var front = Vector3.Lerp(start, end, fill);
            var edge = fill > .92f ? Danger.hot : Danger.light;
            Quad(start - width, start + width, end + width, end - width, Tint(Danger.dark, .3f), Tint(Danger.mid, .26f));
            Quad(start - width, start + width, front + width, front - width, Tint(Danger.mid, .23f), Tint(Danger.light, .23f));
            Line(start - width, end - width, Danger.mid);
            Line(start + width, end + width, Danger.mid);
            Line(end - width, end + width, edge);
            Line(front - width, front + width, Danger.hot);
            for (int i = 1; i <= 3; ++i)
            {
                var point = Vector3.Lerp(start, end, i * .25f);
                var ink = fill >= i * .25f ? Danger.hot : Danger.mid;
                Line(point - dir * .29f - side * .36f, point, ink);
                Line(point - dir * .29f + side * .36f, point, ink);
            }
        }

        void SweepStroke(Vector3 center, Vector3 dir, float p, float heat)
        {
            // Right to left, crossing the centreline at the actual hit frame.
            float half = SentinelRules.SweepHalfAngle * Deg2Rad;
            float head = Lerp(half, -half, InverseLerp(.28f, .72f, p));
            float length = Min(half - head, 1.65f * heat);
            float radius = SentinelRules.SweepReach;
            Arc(center, dir, radius, .49f, head, length, Danger.dark, Danger.mid, .78f * heat);
            Arc(center, dir, radius, .13f, head, length, Danger.light, Danger.hot, heat);
            Arc(center, dir, radius * .76f, .08f, head, length, Danger.mid, Danger.light, heat, 4);
        }

        void SlamImpact(Vector3 center, Vector3 dir, float t)
        {
            float fade = 1f - t;
            float radius = SentinelRules.SlamRadius * (1f - fade * fade * fade);
            Arc(center, dir, radius, .32f * fade, 0, Tau, Danger.mid, Danger.hot, fade);
            Arc(center, dir, radius * .86f, .12f, 0, Tau, Danger.dark, Danger.light, fade, 4);
            Burst(center, t, 1.5f, 14, Danger.mid);
            for (int i = 0; i < 7; ++i)
            {
                float a = i * Tau / 7;
                var elbow = center + Radial(a + .24f) * (radius * .39f);
                var end = center + Radial(a) * (radius * (.67f + .12f * (i % 3)));
                Line(center, elbow, Tint(Danger.hot, fade));
                Line(elbow, end, Tint(Danger.mid, fade));
            }
        }

        void EnemyRecovery(SentinelPhase phase, Vector3 foot, float p)
        {
            if (phase == SentinelPhase.Broken)
            {
                if (p < .2f) Burst(foot + Y * 1.2f, p * 5, 1.4f, 11, Gold);
                for (int i = 0; i < 3; ++i)
                    FlashPixel(foot + Y * 2.06f + Radial(Tau * (p * 2 + i / 3f)) * .52f, Gold);
                return;
            }
            if (phase == SentinelPhase.Down)
            {
                if (p < .14f) Burst(foot + Y * .44f, p / .14f, 1.35f, 12, Danger.mid);
                Arc(foot, Vector3.forward, .95f, .08f, 0, Tau, Danger.dark, Danger.mid, .55f);
                Arc(foot, Vector3.forward, .95f, .08f, 0, Tau * p, Sea, Mint, .9f);
                return;
            }
            Arc(foot, Vector3.forward, .95f - p * .58f, .12f, 0, Tau, Sea, Mint, 1f - p);
            for (int i = 0; i < 9; ++i)
            {
                float t = Clamp01(p * 1.5f - (i % 3) * .25f);
                var spark = foot + Radial(i * 2.4f) * (1.05f - .52f * t) + Y * (t * 2.32f);
                Tile(spark, Tint(Mint, Sin(PI * t)), 1, 2);
            }
        }
    }
}
