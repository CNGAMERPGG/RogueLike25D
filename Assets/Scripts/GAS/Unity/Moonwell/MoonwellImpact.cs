using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    // Camera impulses and solo-only pacing use real time, never authority ticks.
    internal sealed class MoonwellImpact
    {
        internal const float ParryStop = .065f;
        internal float parryAt = -10;
        internal Vector2 parryAxis;
        float weightAt = -10, critAt = -10, slowAt = -10;
        Vector2 recoilAxis;

        internal void Reset() => critAt = slowAt = weightAt = parryAt = -10;

        internal bool Receive(Cue cue, int owner)
        {
            if (cue.Owner != owner) return false;
            float now = Time.unscaledTime;
            if (cue.Kind == "parry" && now - parryAt >= .24f)
            {
                parryAt = now;
                var d = cue.From - cue.To;
                parryAxis = new Vector2(d.X, d.Y).normalized;
                return true;
            }
            if (cue.Kind == "weight" && now - weightAt >= .24f)
            {
                weightAt = now;
                var d = cue.To - cue.From;
                recoilAxis = cue.Value == (int)Skill.Hammer && cue.ChainStep == 1 ?
                    new Vector2(0, 4) : new Vector2(d.X, d.Y) * 2.5f;
            }
            if (cue.Kind == "crit" && now - critAt >= .48f)
            {
                critAt = now;
                if (critAt - slowAt >= 1.4f) slowAt = critAt;
            }
            return false;
        }

        internal bool Stopped => Time.unscaledTime - parryAt < ParryStop;

        internal float SoloTicks(bool battle)
        {
            float afterStop = Time.unscaledTime - parryAt - ParryStop;
            if (afterStop <= 0) return 0;
            float rate = battle && afterStop > .10f && Time.unscaledTime - slowAt < .115f ? .38f : 1;
            float elapsed = Mathf.Min(Time.unscaledDeltaTime, afterStop);
            return Mathf.Min(.15f, elapsed) * BladeSession.Hz * rate;
        }

        internal Vector3 Offset()
        {
            float age = Time.unscaledTime - critAt;
            float parryAge = Time.unscaledTime - parryAt;
            if (parryAge < .16f)
            {
                float u = parryAge / .16f;
                float kick = 3.8f * Mathf.Cos(u * 13) * (1 - u) * (1 - u);
                return parryAxis * kick;
            }
            else if (age >= 0 && age < .16f)
            {
                float force = 6 * Mathf.Pow(1 - age / .16f, 2);
                return new Vector3(Mathf.Sin(age * 119) * force, Mathf.Cos(age * 165) * force, 0);
            }
            else if (Time.unscaledTime - weightAt < .10f)
            {
                float u = (Time.unscaledTime - weightAt) * 10;
                return (recoilAxis * (Mathf.Cos(7 * u) * (1 - u)));
            }
            return Vector3.zero;
        }
    }
}
