using UnityEngine;
using Move = Moonwell.Dojo3D.DojoActor.Move;

namespace Moonwell.Dojo3D
{
    // The recovery exit belongs to a pair of attacks, not to a key or slot.
    // -1: finish the whole move. 0: join early with the full next wind-up.
    // Positive: the blade is already in position for part of the next wind-up.
    internal static class DojoChain
    {
        internal static float Lead(string from, string to, int rank) => (from, to) switch
        {
            ("slash","reverse") => rank < 3 ? .32f : .15f,
            ("reverse","slash") => rank < 3 ? .17f : .22f,
            ("rise","cleave") => rank < 3 ? .40f : .32f,
            ("cleave","rise") => rank < 3 ? .15f : .19f,
            ("reverse","rise") => rank < 3 ? .14f : .09f,
            ("thrust","slash") or ("thrust","rise") => .12f,
            ("cleave","slash") => .07f,
            ("reverse","thrust") or ("cleave","thrust") or ("thrust","reverse") => 0,
            ("iaiWide","slash") or ("iaiUp","cleave") => 0,
            _ => -1
        };

        internal static float Trim(Move prior, Move next, int fromRank, float time, float blend)
        {
            float lead = Lead(prior.key, next.key, next.rank);
            if (lead <= 0) return 0;
            // Upgraded finishers end farther from the next starting pose.
            // Let the advantage fade if the player waits for the blade to return.
            float tier = fromRank >= 6 ? .55f : fromRank >= 3 ? .8f : 1;
            float late = Mathf.InverseLerp(prior.join + .065f, prior.duration, time);
            return Mathf.Clamp(lead * tier * (1-late), 0, Mathf.Max(0, next.cuts[0].a - blend));
        }
    }
}
