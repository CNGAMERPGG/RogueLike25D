using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        readonly Dictionary<int, ForgeFighter> forge = new Dictionary<int, ForgeFighter>();
        internal bool EquipForge(int owner, ForgeBuild setup)
        {
            var f = players.Find(p => p.Id == owner);
            if (phase != Phase.Setup || f == null || setup == null || !setup.Valid()) return false;
            WeaveState InitialBar(int bar) => setup.Weave == null ? null : new WeaveState
            {
                Cards = setup.Bar(bar) == null ? WeavePlan.Default(bar) : (WeaveCard[])setup.Bar(bar).Cards.Clone()
            };
            f.Forge = new ForgeBuild
            {
                Loom = setup.Loom?.Copy(),
                Flow = new RuleState { Rules = (ForgeRule[])setup.Flow.Rules.Clone() },
                Traits = (int[])setup.Traits.Clone(),
                Weave = InitialBar(0), WeaveArt = InitialBar(1), WeaveStep = InitialBar(2),
                Weapon = setup.Weapon,
                Art = setup.Art,
                Step = setup.Step,
                Lab = setup.Lab,
                Split = setup.Split,
                Mods = (int[])setup.Mods.Clone(),
                CallChance = 50 + Roll(21),
                AutoChance = 65 + Roll(16)
            };
            if (f.Forge.Loom != null) f.Forge.Loom.Seed(Roll(1000000));
            if (f.Forge.Loom?.IsJourney == true) f.Gold = 100;
            f.Fury = 40;
            Array.Clear(f.Levels, 0, f.Levels.Length);
            f.Slots = new[] { f.Forge.Pose, Skill.None, Skill.None, Skill.None, Skill.None };
            return true;
        }
        internal bool PurchaseTrait(int owner, int bar, int id)
        {
            var f = players.Find(p => p.Id == owner);
            if (f?.Forge?.Loom?.IsJourney != true || f.Hp <= 0) return false;
            if (phase != Phase.Battle && phase != Phase.Cleared &&
                !(phase == Phase.Reward && f.Page == RewardPage.Shop && !f.Chosen)) return false;
            return f.Forge.Loom.BuyTrait(f.Forge, bar, id, ref f.Gold);
        }

        void BeginForgeRoom()
        {
            forge.Clear();
            foreach (var f in players) if (f.Forge != null)
                {
                    f.Slots[0] = f.Forge.Pose;
                    f.Forge.Recall = f.Forge.Echo = f.Forge.AnchorLife = f.Forge.Saved = f.Forge.GuardMeter = 0;
                    f.Forge.Sanctuary = false;
                    f.Forge.UsedManualArt = false;
                    f.Forge.MoonCharge = 0;
                    if (!f.Forge.Has(6, 14)) f.Forge.Storage = 0;
                    f.Forge.Deals = Array.Empty<int>();
                    // RoomDirector starts the next floor after this transfer of the loadout.
                    if (f.Forge.Loom?.IsJourney == true) f.Forge.Loom.Reach(f.Forge, room + 1);
                    f.Forge.Loom?.EnterRoom(f.Forge);
                    f.Fury = Math.Max(f.Fury, 40);
                    forge.Add(f.Id, new ForgeFighter(this, f));
                }
        }
        void ForgeDeal(Fighter f)
        {
            var b = f.Forge;
            f.Page = RewardPage.Skills;
            if (b.Loom != null) { b.Deals = DealLoom(b); return; }
            var offers = new List<int>();
            int Draw(int g)
            {
                var ids = new List<int>();
                int count = ForgeCatalog.Count(g);
                int cap = room >= 10 || b.Lab || g < 3 ? count : room >= 5 ? count * 3 / 4 : count / 2;
                for (int i = 0; i < cap; i++)
                {
                    if (g < 3 ? b.Index(g) == i : b.Has(g, i)) continue;
                    if (g == 4 && i == 23 && b.Art != 1 && b.Art != 14 && b.Art != 23) continue;
                    if (g == 4 && i == 21 && b.Art != 2 && b.Art != 7 && b.Step != 7 && b.Family != 5) continue;
                    if (!offers.Contains(100 * g + i)) ids.Add(100 * g + i);
                }
                return ids.Count > 0 ? ids[Roll(ids.Count)] : -1;
            }
            // A compatible improvement, a new action and a logic or equipment choice.
            int focus = room % 3;
            int upgrade = Draw(3 + focus);
            if (b.Weapon == 1 && (room == 5 || room == 10))
            {
                if (!b.Has(3, 0)) upgrade = 300;
                else if (!b.Has(3, 2)) upgrade = 302;
                else if (!b.Has(3, 1)) upgrade = 301;
            }
            offers.Add(upgrade);
            offers.Add(Draw((room + 1) % 3));
            int third = Draw(6);
            int[] plan = b.Weapon == 8 ? new[] { 1, 15, 13, 14 } : b.Has(6, 9) || b.Has(6, 10) || b.Has(6, 16) || b.Has(6, 17) ?
                new[] { 9, 16, 17, 18 } : new[] { room % 2 == 0 ? 9 : 10 };
            if (room % 2 == 0 || b.Weapon == 8 || b.Has(6, 9) || b.Has(6, 10))
                foreach (int id in plan) if (!b.Has(6, id) && (id < 12 || room >= 5)) { third = 600 + id; break; }
            offers.Add(third);
            b.Deals = offers.ToArray();
        }
        internal bool ForgePick(int owner, int revision, int index, int slot)
        {
            var f = Customer(owner, revision, RewardPage.Skills);
            if (f?.Forge == null || index < 0 || index >= f.Forge.Deals.Length) return false;
            var b = f.Forge;
            if (b.Loom != null) return AcceptLoom(f, new LoomDeal(b.Deals[index]), slot);
            int code = b.Deals[index], g = code / 100, i = code % 100;
            if (g < 3)
            {
                if (slot != 0) return false;
                if (g == 0) { b.Weapon = i; b.Flow.BasicCount = 0; b.Storage = b.Count = b.Depth = 0; }
                if (g == 1)
                {
                    b.Art = i; b.Level = 1;
                    if (b.WeaveArt != null) b.WeaveArt.Cards = WeavePlan.ForArt(b.WeaveArt.Cards, i);
                }
                if (g == 2) { b.Step = i; b.StepLevel = 1; }
            }
            else
            {
                if (slot < 0 || slot >= ForgeBuild.Limit(g, room, b.Lab) || b.Has(g, i)) return false;
                b.Mods[ForgeBuild.Start(g) + slot] = i;
            }
            if (rooms.Plan.SkillReward) return Complete(f);
            OrdinaryFork(f); return true;
        }
        void BeforeForgeAI()
        {
            if (forge.Count == 0) return;
            foreach (var e in enemies)
            {
                e.Wet = Down(e.Wet); e.Frost = Down(e.Frost); e.Burn = Down(e.Burn);
                if (e.Slow > 0) e.Speed *= .5f;
            }
            foreach (var runner in forge.Values) runner.Lure();
        }
        void AfterForgeAI()
        {
            if (forge.Count == 0) return;
            foreach (var e in enemies)
                if (e.Slow > 0) { e.Speed *= 2; e.Slow = Down(e.Slow); }
            foreach (var runner in forge.Values) runner.Restore();
        }

        // All mutable timers, projectiles and pending damage belong to one room and one owner.
        sealed partial class ForgeFighter
        {
            readonly BladeSession s;
            readonly Fighter f;
            readonly ForgeBuild b;
            int W => b.Weapon;
            int A => b.Art;
            int D => b.Step;
            int K => b.Family;
            bool M(int i) => b.Has(3, i);
            bool R(int i) => b.Has(4, i);
            bool S(int i) => b.Has(5, i);
            bool L(int i) => b.Has(6, i);
            float Atk => f.StatValue(Stat.Attack);
            float Power => f.StatValue(Stat.Power);
            float ArtPower => Atk * (1 + .2f * (b.Level - 1));
            V P => f.Pos;
            V Aim => f.Aim;
            int T => s.tick;
            List<Enemy> Foes => s.enemies;
            EnemyEffects Fx => s.combat.Effects;
            public ForgeFighter(BladeSession session, Fighter who) { s = session; f = who; b = f.Forge; }
            void Show(string kind, V p, V q = default, float value = 0) => s.Emit(kind, p, q, value, f.Id);
            static V Side(V v) => new V(-v.Y, v.X);
            static bool Near(Enemy e, V p, float r) => e.Hp > 0 && (e.Pos - p).Length <= r + e.Radius && Court.Clear(p, e.Pos);
            static bool On(Enemy e, V a, V z, float width) => Near(e, Court.Nearest(e.Pos, a, z), width);
            Enemy Closest(V p, float range = 400, Enemy except = null)
            {
                Enemy best = null;
                foreach (var e in Foes) if (e != except && Near(e, p, range))
                    { float n = (e.Pos - p).Length; if (n <= range) { best = e; range = n; } }
                return best;
            }
            float Hit(Enemy e, float n, bool crit = false) => s.combat.Damage.Apply(f, e, n, crit);
            void Heal(float n = .5f) { if (f.Hp > 0 && f.Hp < f.HpMax) { f.Hp = Math.Min(f.HpMax, f.Hp + n); Show("recover", P, default, n); } }
            void Shield() { f.Shield = Math.Min(2, f.Shield + .5f); f.ShieldTime = 5; }
            void Gain(float n) => FighterBuffs.Gain(f, n);
            void Bleed(Enemy e, int n = 1) { for (int i = 0; i < n; i++) EnemyEffects.ApplyBleed(f, e, 1); Show("bleed", e.Pos); }
            readonly HashSet<int> burning = new HashSet<int>();
            void Burn(Enemy e) { burning.Add(e.Id); e.Burn = 4; Show("quake", e.Pos, default, 23); }
            void Cold(Enemy e)
            {
                if (e.Frozen > 0) return;
                if (e.Frost > 0 || e.Stacks > 0 || e.Wet > 0) { Fx.Freeze(e, .6f); e.Frost = 0; Show("quake", e.Pos, default, 31); }
                else e.Frost = 3;
            }
            void Bolt(Enemy e)
            {
                if (e.Wet > 0 && e.Stacks == 0 && e.Shock <= 0) { Fx.Paralyze(e, .3f); e.Shock = .8f; Show("conduct", e.Pos); }
                s.combat.Reactions.Strike(f, e, .22f * Atk + .28f * Power);
            }
            void Blast(V p, float radius, float damage, Action<Enemy> more = null)
            {
                Show("quake", p, default, radius);
                foreach (var e in Foes) if (Near(e, p, radius)) { more?.Invoke(e); Hit(e, damage); }
            }
            void Ray(V a, V z, float width, float damage, Action<Enemy> more = null)
            {
                Show("cut", a, z);
                foreach (var e in Foes) if (On(e, a, z, width)) { more?.Invoke(e); Hit(e, damage); }
            }
            readonly List<(int due, Action fire)> jobs = new List<(int, Action)>();
            void Later(int ticks, Action fire) => jobs.Add((T + ticks, fire));
            void Delay(V p, int ticks, float radius, float damage)
            {
                Show("star", p, default, radius);
                Later(ticks, () => Blast(p, radius, damage));
            }
            void Wave(V p, V dir, float n, bool expand = false)
            {
                s.crescents.Add(new WaveCast
                {
                    Source = f,
                    Victims = new HashSet<int>(),
                    Damage = n,
                    Shape = new Crescent { Owner = f.Id, Origin = p, Dir = dir, Distance = 20, Reach = expand ? 290 : 244, FixedRadius = expand ? 0 : 43 }
                });
                Show("wave", p);
            }
            void Move(V delta) => s.DashTo(f, delta);
            void Push(Enemy e, V delta) { if (!e.Boss) s.Push(f, e, delta); }
            int ClearShots(V a, V z, float r, int max = 100)
            {
                int count = 0;
                for (int i = s.shots.Count - 1; i >= 0 && count < max; i--)
                {
                    var q = s.shots[i]; if ((Court.Nearest(q.Pos, a, z) - q.Pos).Length > r) continue;
                    s.shots.RemoveAt(i); count++; Show("block", q.Pos);
                }
                return count;
            }
        }
    }
}
