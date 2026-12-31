namespace Moonwell.Dojo3D
{
    // Baked poses are selected separately from the spell program. Either
    // participating gesture can take the lead without rewriting saved rows.
    internal readonly struct DojoWandCast
    {
        internal readonly string Key, Pattern, Name;
        internal readonly int Tier, Rank, Support;
        internal bool Fused => Pattern != null;
        internal bool LinksTo(DojoWandCast next, DojoTransitionRules transitions) =>
            Key != null && next.Key != null && transitions.Lead(Key,next.Key,next.Rank) >= 0;
        internal static bool Known(string id) => id is
            "prism" or "geyser" or "strafing" or "gravity" or "gate" or
            "meteor" or "tide" or "eclipse" or "well" or "nova";

        internal DojoWandCast(DojoWeaponRules rules,string gesture,int rank,DojoWeaponRules.Pair pair,int support)
        {
            Key=rules.WandKey(gesture);
            Rank=rank;
            Tier=rules.Transitions.Tier(rank);
            Pattern=pair?.id;
            Name=pair?.label;
            Support=support;
        }
    }
}
