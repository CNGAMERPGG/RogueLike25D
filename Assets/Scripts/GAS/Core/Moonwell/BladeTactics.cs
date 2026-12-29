using System;
using System.Collections.Generic;
using static RogueLike25D.Moonwell.CombatClock;

namespace RogueLike25D.Moonwell
{
    // One instance per match. No command buffer, room state or player skill dispatch.
    public sealed class EnemyTactics
    {
        const float Dt = Step;
        readonly List<Fighter> players;
        readonly List<Enemy> enemies;
        readonly EnemyEffects effects;
        readonly Func<int, int> Roll;
        readonly EnemyAttacks attacks;

        public EnemyTactics(List<Fighter> players, List<Enemy> enemies, CombatRules rules,
            Func<int, int> roll, CombatCue emit, Action<Enemy, V, float> fire)
        {
            this.players = players ?? throw new ArgumentNullException(nameof(players));
            this.enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            effects = rules?.Effects ?? throw new ArgumentNullException(nameof(rules));
            Roll = roll ?? throw new ArgumentNullException(nameof(roll));
            attacks = new EnemyAttacks(players, enemies, rules.Vitals, Roll,
                emit ?? throw new ArgumentNullException(nameof(emit)), fire ?? throw new ArgumentNullException(nameof(fire)));
        }

        // Forget positions and attack reservations. Learned habits survive room transitions.
        public void BeginRoom()
        {
            nextMelee = nextRanged = nextWindup = 0;
            foreach (var f in players) RestartTracking(f);
        }

        public void Tick(int tick)
        {
            foreach (var e in enemies) if (e.Hp > 0) Think(e, tick);
        }

        public void Observe(IReadOnlyList<Cue> cues)
        {
            foreach (var f in players) Observe(f, cues);
        }

        void Think(Enemy e, int tick)
        {
            effects.Tick(e);
            e.Moving = false;
            if (e.Hp <= 0) return;
            e.ContactLock = Down(e.ContactLock);
            if (e.Travel > 0) { attacks.TickTravel(e); return; }
            if (e.Stun > 0) return;
            Act(e, tick);
        }
        // Observations are recorded after the tick. No command buffer is exposed to AI.
        internal sealed class Memory
        {
            public V Last, Motion, DodgeDir;
            public float Cuts, Waves, Spins, Hunt, Still, Flight, Reaction, Repeat;
        }
        readonly Dictionary<int, Memory> observed = new Dictionary<int, Memory>();
        int nextMelee, nextRanged, nextWindup;
        void RestartTracking(Fighter f)
        {
            if (!observed.TryGetValue(f.Id, out var m)) observed[f.Id] = m = new Memory();
            m.Last = f.Pos; m.Motion = default; m.Still = 0; m.Flight = 0;
        }
        void Observe(Fighter f, IReadOnlyList<Cue> cues)
        {
            var m = observed[f.Id];
            var delta = f.Pos - m.Last;
            m.Last = f.Pos;
            m.Motion = m.Motion * .88f + (delta.Length < 7 ? delta * (.12f * Hz) : default);
            m.Still = delta.Length < .2f ? Math.Min(m.Still + Dt, 2) : 0;
            const float decay = .998f;
            m.Cuts *= decay; m.Waves *= decay; m.Spins *= decay; m.Hunt *= decay;
            m.Flight *= decay; m.Reaction *= decay; m.Repeat *= decay;
            for (int i = 0; i < cues.Count; i++)
            {
                var c = cues[i];
                if (c.Owner != f.Id) continue;
                if (c.Kind == "slash") m.Cuts = Math.Min(6, m.Cuts + 1);
                if (c.Kind == "wave") m.Waves = Math.Min(5, m.Waves + 1);
                if (c.Kind == "spin") m.Spins = Math.Min(3, m.Spins + 1);
                if (c.Kind == "hit" || c.Kind == "crit")
                {
                    foreach (var foe in enemies)
                        if (foe.Ranged && (foe.Pos - c.From).Length < 1) { m.Hunt = Math.Min(5, m.Hunt + 1); break; }
                }
                if (c.Kind != "dash" || f.Dash <= 0) continue;
                var dir = (c.To - c.From).Unit;
                m.Repeat = dir.Dot(m.DodgeDir) > .8f ? Math.Min(3, m.Repeat + 1) : 0;
                m.DodgeDir = dir;
                foreach (var foe in enemies)
                    if (foe.Target == f.Id && foe.Windup > foe.Tell * .5f) { m.Reaction = Math.Min(3, m.Reaction + 1); break; }
            }
            if (m.Motion.Length > 115 && enemies.Exists(e => !e.Ranged && e.Target == f.Id && (f.Pos - e.Pos).Unit.Dot(m.Motion) > 95))
                m.Flight = Math.Min(3, m.Flight + Dt);
        }

        public static int Budget(int stage, bool ranged) => ranged ? (stage >= 4 ? 2 : 1) : (stage >= 6 ? 3 : stage >= 2 ? 2 : 1);
        internal static bool Committed(Enemy e) => e.Windup > 0 || e.Feint > 0 || e.Travel > 0 && !e.Pushed || e.Strike > 0;
        bool CanAttack(Enemy e, int tick)
        {
            if (e.Boss) return true;
            if (tick < nextWindup || tick < (e.Ranged ? nextRanged : nextMelee)) return false;
            int count = 0;
            foreach (var ally in enemies)
                if (ally != e && ally.Hp > 0 && ally.Ranged == e.Ranged && Committed(ally)) count++;
            return count < Budget(e.Stage, e.Ranged);
        }
        void Reserve(Enemy e, int tick)
        {
            nextWindup = tick + 9;
            if (e.Ranged) nextRanged = tick + 22;
            else nextMelee = tick + (e.Stage >= 4 ? 15 : 20);
        }
        static float ReactionTime(Enemy e) => e.Boss ? .18f : .5f - .064f * (e.Stage - 1);
        internal static V Side(V n) => new V(-n.Y, n.X);
        internal static V Predict(Enemy e, Fighter f, Memory m, float seconds)
        {
            if (e.Stage < 3) return f.Pos;
            float accuracy = e.Stage == 3 ? .38f : e.Stage == 4 ? .52f : e.Stage == 5 ? .65f : .75f;
            var lead = m.Motion * (seconds * accuracy);
            if (e.Stage == 6 && m.Repeat > .65f && m.Reaction > .5f) lead = lead * .5f + m.DodgeDir * 43;
            return Court.Move(f.Pos, lead.Unit * Math.Min(113, lead.Length), 12, false);
        }

        static Fighter Closer(Fighter a, Fighter b, V origin) =>
            a == null || (b.Pos - origin).Length < (a.Pos - origin).Length ? b : a;
        void Act(Enemy e, int tick)
        {
            e.Cooldown = Down(e.Cooldown); e.Strike = Down(e.Strike); e.DefenseCd = Down(e.DefenseCd);
            e.Block = Down(e.Block); e.Sidestep = Down(e.Sidestep); e.Vulnerable = Down(e.Vulnerable);
            if (e.Strike > 0 || e.Block > 0 || e.Vulnerable > 0) return;
            if (e.Retaliate && e.Cooldown > 0) return;
            if (e.Feint > 0)
            {
                if ((e.Feint = Down(e.Feint)) > 0) return;
                var victim = players.Find(p => p.Id == e.Target && p.Hp > 0);
                if (victim != null) attacks.AimAttack(e, victim, e.Attack, observed[victim.Id]);
                else e.Cooldown = .4f;
                return;
            }
            if (e.Windup > 0)
            {
                if ((e.Windup = Down(e.Windup)) <= 0) attacks.Release(e);
                return;
            }
            Fighter focus = null;
            foreach (var f in players) if (f.Hp > 0) focus = Closer(focus, f, e.Pos);
            if (focus == null) return;
            var offset = focus.Pos - e.Pos;
            if (!e.Alert && offset.Length > 310 && enemies.Count > 3) return;
            e.Alert = true;
            e.Decide = Down(e.Decide);
            if ((e.Decide <= 0 || focus.Id != e.Target) && e.Sidestep <= 0)
            {
                e.Target = focus.Id;
                e.Decide = ReactionTime(e);
                ChooseAction(e, focus, offset.Length, tick);
                if (Committed(e) || e.Block > 0) return;
            }
            Walk(e);
        }

        void ChooseAction(Enemy e, Fighter f, float dist, int tick)
        {
            var m = observed[f.Id];
            var dir = (f.Pos - e.Pos).Unit;
            if (dir.Length < .1f) dir = e.Dir;
            e.Dir = dir;
            var side = Side(dir) * (e.Sector % 2 == 0 ? 1 : -1);
            bool sight = Court.Clear(e.Pos, f.Pos);
            bool meleeBusy = false;
            Enemy guard = null, shooter = null;
            foreach (var ally in enemies)
            {
                if (ally == e || ally.Hp <= 0) continue;
                if (ally.Ranged) shooter = ally;
                else
                {
                    if (Committed(ally) && ally.Target == f.Id) meleeBusy = true;
                    if (guard == null || (ally.Pos - f.Pos).Length < (guard.Pos - f.Pos).Length) guard = ally;
                }
            }
            // Compare available actions, then commit to one goal for a reaction interval.
            float best = 10;
            var intent = Intent.Pursue;
            var goal = f.Pos;
            void Score(Intent action, float value, V point)
            {
                if (value <= best) return;
                if (action != Intent.Attack && action != Intent.Block && !Court.Open(point, e.Radius)) return;
                best = value; intent = action; goal = point;
            }
            bool ready = e.Cooldown <= 0 && sight && CanAttack(e, tick);
            if (ready && dist <= (e.Boss ? (e.PhaseNumber == 1 ? e.Range : 435) : e.Range))
                Score(Intent.Attack, e.Retaliate || e.FollowUp || e.Boss ? 150 : 78, e.Pos);
            if (e.FollowUp && dist > e.SweepRadius) e.FollowUp = false;
            if (e.Retaliate && dist > e.SweepRadius) e.Retaliate = false;
            if (!e.Boss)
            {
                bool advanced = e.Stage >= 6;
                bool threatened = f.SpinTime > 0 || f.Spin > 0;
                var retreat = Court.Move(e.Pos, dir * (-84) + side * 39, e.Radius, false);
                if (e.Ranged && e.Stage >= 2)
                {
                    if (dist < 143 && sight) Score(Intent.Retreat, dist < 78 && (retreat - e.Pos).Length > 25 ? 84 : 51, retreat);
                    if (dist < 83 && e.Stage >= 3 && e.DefenseCd <= 0 && (retreat - e.Pos).Length > 32)
                        Score(Intent.Hop, 110, retreat);
                    if (dist < 290 && sight) Score(Intent.Strafe, 30, Court.Move(e.Pos, side * 74, e.Radius, false));
                    if (e.Stage >= 4 && shooter != null && dist < 370 && sight)
                        Score(Intent.Crossfire, 44, f.Pos + (f.Pos - shooter.Pos).Unit * 219 + side * 53);
                    if (advanced && guard != null && dist < 174 && (guard.Pos - e.Pos).Length < 270 && e.Hp < e.HpMax * .7f)
                        Score(Intent.Lure, 58, guard.Pos + dir * (-77));
                    if (e.Stage >= 5 && f.Waves > 0 && dist < 325 && e.Cooldown > .3f)
                    {
                        foreach (var c in CoverCenters)
                        {
                            var point = c + (c - f.Pos).Unit * 83;
                            if ((point - e.Pos).Length < 145 && !Court.Clear(f.Pos, point))
                                Score(Intent.Cover, 45 + (advanced ? m.Waves * 3 : 0), point);
                        }
                    }
                }
                if (!e.Ranged)
                {
                    if (e.Stage >= 2 && dist < 226 && (meleeBusy || !ready))
                        Score(Intent.Flank, 33, f.Pos + side * 91 - dir * 31);
                    if (e.Stage >= 3 && f.Aim.Dot(dir) > .35f && dist < 220 && dist > 95)
                        Score(Intent.Ambush, 42, f.Pos - f.Aim * 73);
                    if (e.Stage >= 4 && dist < 295 && m.Motion.Dot(dir) > 65)
                        Score(Intent.Intercept, 51, Predict(e, f, m, .9f) + side * 28);
                    if (e.Stage >= 4 && shooter != null && (shooter.Pos - f.Pos).Length < 205 && dist < 270 && dist > 128)
                        Score(Intent.Screen, advanced ? 41 + 6 * m.Hunt : 43, shooter.Pos + (f.Pos - shooter.Pos).Unit * 53);
                    if (e.Stage >= 5 && e.DefenseCd <= 0 && dist < 117 && sight && f.Aim.Dot(dir) < -.3f && !e.FollowUp &&
                        Roll(100) < (advanced ? 18 + 5 * m.Cuts : 21)) Score(Intent.Block, 88, e.Pos);
                    if (e.Stage >= 2 && dist < 86 && e.Cooldown > .3f && !e.Retaliate)
                        Score(Intent.Retreat, 44, retreat);
                    if (advanced && dist < 120 && threatened && m.Spins > .6f) Score(Intent.Retreat, 85, retreat);
                    if (advanced && dist > 135 && dist < 340 && m.Flight > .38f)
                        Score(Intent.Intercept, 57, Predict(e, f, m, .95f) + side * 62);
                    if (advanced && dist > 125 && dist < 237 && m.Waves > 1 && f.Waves > 0) Score(Intent.Flank, 49, f.Pos + side * 93);
                }
            }
            e.Intent = intent; e.Goal = goal; e.PathTime = 0;
            if (intent == Intent.Attack)
            {
                Reserve(e, tick);
                attacks.Prepare(e, f, dist, meleeBusy, m);
            }
            if (intent == Intent.Block) { e.Block = .58f; e.DefenseCd = 4; e.Decide = .58f; }
            if (intent == Intent.Hop) { e.Sidestep = .19f; e.DefenseCd = 4.5f; e.Decide = .2f; }
        }
        static readonly V[] CoverCenters = { Court.Map(488, 374), Court.Map(1165, 578), Court.Map(374, 573), Court.Map(1294, 343) };
        void Walk(Enemy e)
        {
            var delta = e.Goal - e.Pos;
            if (delta.Length < 5) return;
            if ((e.PathTime = Down(e.PathTime)) <= 0 || (e.Pos - e.Waypoint).Length < 4) { e.Waypoint = CourtNavigation.Waypoint(e.Pos, e.Goal, e.Radius); e.PathTime = .18f; }
            var dir = (e.Waypoint - e.Pos).Unit;
            if (e.Intent == Intent.Pursue && delta.Length < e.Radius + 22) dir = default;
            foreach (var other in enemies) if (other != e)
            {
                var away = e.Pos - other.Pos;
                if (away.Length < e.Radius + other.Radius + 8) dir += away.Unit * .87f;
            }
            if (dir.Length < .1f) return;
            var old = e.Pos;
            e.Pos = Court.Move(old, dir.Unit * (Dt * (e.Sidestep > 0 ? 334 : e.Speed)), e.Radius);
            e.Moving = (e.Pos - old).Length > .01f;
            if (!e.Moving) e.PathTime = 0;
        }
    }
}
