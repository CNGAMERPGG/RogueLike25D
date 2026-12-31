using UnityEngine;
using Move = Moonwell.Dojo3D.DojoActor.Move;

namespace Moonwell.Dojo3D
{
    // -1 waits for full recovery. Zero joins early with the full next wind-up.
    // Positive values skip part of that wind-up while the blade is in position.
    internal static class DojoChain
    {
        internal static float Lead(string from, string to, int rank, DojoTransitionRules rules = null) =>
            (rules ?? DojoWeaponRules.Default.Transitions).Lead(from, to, rank);

        internal static float Trim(Move prior, Move next, int fromRank, float time, float blend,
            DojoTransitionRules rules = null)
        {
            rules ??= DojoWeaponRules.Default.Transitions;
            float lead = rules.Lead(prior.key, next.key, next.rank);
            if (lead <= 0 || next.cuts.Length == 0) return 0;
            // A late press gradually loses the advantage as the blade returns.
            float late = Mathf.InverseLerp(prior.join + rules.FadeDelay, prior.duration, time);
            return Mathf.Clamp(lead * rules.RecoveryScale(fromRank) * (1-late), 0,
                Mathf.Max(0, next.cuts[0].a - blend));
        }
    }
}
