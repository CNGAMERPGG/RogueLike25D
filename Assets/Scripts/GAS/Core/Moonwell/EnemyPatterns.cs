namespace RogueLike25D.Moonwell
{
    // Preview the next move without advancing a combo, reserving an attack or rolling a feint.
    public static class EnemyPatterns
    {
        static readonly Pattern[][] BossPlan = {
            new[]{Pattern.Thrust, Pattern.Sweep, Pattern.Nova},
            new[]{Pattern.Thrust, Pattern.Thrust, Pattern.Barrage, Pattern.Rain},
            new[]{Pattern.Thrust, Pattern.Sweep, Pattern.Nova, Pattern.Rain}
        };

        public static Pattern Select(Enemy e, float distance, bool allyAttacking, float stillSeconds, bool rainPending)
        {
            Pattern next;
            if (e.Boss)
            {
                int phase = e.PhaseNumber;
                int cycle = e.Chain == phase ? e.Cycle : 0;
                var plan = BossPlan[phase - 1];
                next = plan[cycle % plan.Length];
                if (phase < 3 && (next == Pattern.Sweep || next == Pattern.Nova) && distance > e.SweepRadius)
                    next = Pattern.Thrust;
            }
            else if (e.Ranged)
            {
                bool trap = e.Stage >= 4 && allyAttacking || e.Stage >= 6 && stillSeconds > .8f;
                next = e.Stage >= 2 && !rainPending && e.Attack != Pattern.Rain && (e.Cycle % 3 == 2 || trap) ? Pattern.Rain :
                     e.Stage >= 3 && distance < 249 && e.Cycle % 3 == 1 ? Pattern.Fan : Pattern.Bolt;
            }
            else
            {
                next = e.Retaliate || e.FollowUp ? Pattern.Sweep :
                      e.Stage >= 3 && distance < 101 && e.Cycle % 4 == 3 ? Pattern.Heavy :
                      distance > e.SweepRadius || distance > 55 && e.Cycle % 2 == 0 ? Pattern.Thrust : Pattern.Sweep;
            }
            return next;
        }
    }
}
