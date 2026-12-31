using System.Collections.Generic;

namespace Moonwell.Dojo3D
{
    // Every copy has one destination. Element selection observes the original
    // input independently, including copies already spent on a recipe.
    internal readonly struct DojoAllocation
    {
        internal readonly int Skill, Effect, Power, Reserve;
        internal DojoAllocation(int skill, int effect, int power, int reserve)
        {
            Skill = skill;
            Effect = effect;
            Power = power;
            Reserve = reserve;
        }
    }

    // Immutable result for one ordered group. Neither input timing nor targets
    // participate in compilation. The HUD and combat read the same snapshot.
    internal sealed class DojoPlan
    {
        internal DojoWandCast WandCast { get; }
        internal string Id { get; }
        internal string Clip { get; }
        internal string RecipeId { get; }
        internal DojoWeaponRules.Pair Pair { get; }
        internal string Dominant { get; }
        internal int Rank { get; }
        internal int MotionRank { get; }
        internal bool RankedMotion { get; }
        internal DojoElement Primary { get; }
        internal int PrimaryRank { get; }
        internal DojoAffixes Affixes { get; }

        readonly Dictionary<string,DojoAllocation> usage;
        internal DojoAllocation Use(string key) => usage.TryGetValue(key, out var value) ? value : default;
        internal bool Enabled(string key)
        {
            var use = Use(key);
            return use.Skill + use.Effect + use.Power > 0;
        }

        static int Copies(DojoRow[] rows, string key)
        {
            foreach (var r in rows) if (r.id == key) return r.rank;
            return 0;
        }

        internal DojoPlan(DojoRow[] rows, DojoWeaponRules rules)
        {
            usage = new Dictionary<string,DojoAllocation>(rows.Length);
            string first = null, strike = null;
            foreach (var row in rows)
            {
                if (DojoTerms.Basic(row.id)) first ??= row.id;
                if (DojoTerms.Strike(row.id)) strike ??= row.id;
            }
            var pair = rules.MatchPair(rows, rules.Wand ? first : strike);
            if (pair != null)
                strike = Copies(rows, pair.left) >= Copies(rows, pair.right) ? pair.left : pair.right;

            // The movement code still projects onto two legacy rows. A profile
            // can opt into a pair-specific clip without changing that save key.
            var recipe = rules.Match(rows, strike, movementOnly: pair != null);
            Pair = recipe == null || recipe.SupportsPairs ? pair : null;
            Id = recipe?.result ?? Pair?.id ?? (rules.Wand ? first : strike) ?? first ?? "empty";
            var main = Pair != null ? strike : DojoMotion.Main(Id);
            var motion = DojoMotion.Motion(Id);
            RecipeId = Pair == null ? recipe?.id : motion == null ? Pair.id : motion + "-" + Pair.id;
            Rank = recipe?.fixedRank > 0 ? recipe.fixedRank : first == null ? 1 : Copies(rows, main);
            MotionRank = motion == null ? 1 : Copies(rows, motion);
            if (rules.Wand && DojoTerms.Strike(main))
            {
                string other = Pair == null ? null : main == Pair.left ? Pair.right : Pair.left;
                WandCast = new DojoWandCast(rules, main, Rank, Pair, other == null ? 0 : Copies(rows, other));
                Clip = rules.Clip(main,Rank);
            }
            else Clip = Pair?.Clip(main, Rank, recipe) ?? rules.Clip(Id, Rank, recipe);

            bool attack = DojoTerms.Strike(main);
            Dominant = attack ? main : null;
            RankedMotion = attack && motion != null && (Pair != null || recipe?.clip?.Contains("{rank}") == true);
            if (attack)
            {
                // An equal amount never displaces the earlier configured element.
                foreach (var key in rules.ElementOrder)
                {
                    int n = Copies(rows, key);
                    if (n <= PrimaryRank) continue;
                    PrimaryRank = n;
                    Primary = DojoTerms.ElementOf(key);
                }
            }
            Affixes = Allocate(rows, rules, recipe, main, motion, attack);
        }

        DojoAffixes Allocate(DojoRow[] rows, DojoWeaponRules rules, DojoWeaponRules.Recipe recipe,
            string main, string motion, bool attack)
        {
            // A scalable action uses all its ranks. A fixed-rank recipe only
            // spends its listed cost, allowing a different use for the excess.
            int Cost(DojoRow row)
            {
                if (row.id == motion || row.id == main && !(recipe?.fixedRank > 0)) return row.rank;
                // The partner contributes one copy for the path. Keep its
                // remaining copies available if the player changes dominance.
                if (Pair?.Contains(row.id) == true) return rules.Wand ? row.rank : 1;
                return recipe != null && recipe.counts.TryGetValue(row.id, out int cost) ? cost : 0;
            }

            var mods = new DojoAffixes { profile = rules, powerBonus = recipe?.damageBonus ?? 0 };
            if (attack)
            {
                mods.wave = recipe?.grantWave ?? 0;
                foreach (var row in rows)
                    if (DojoTerms.EffectOf(row.id) == DojoEffect.Wave)
                        mods.wave = System.Math.Min(DojoSlot.MaxRank, mods.wave + row.rank - Cost(row));
            }

            int expansion = 0, spare = 0, waveBudget = mods.wave - (recipe?.grantWave ?? 0);
            foreach (var row in rows)
            {
                int skill = Cost(row);
                int remaining = row.rank - skill;
                int effect = 0, power = 0;
                if (remaining > 0 && Id != "empty")
                {
                    var type = DojoTerms.EffectOf(row.id);
                    if (type == DojoEffect.Poise) effect = Add(ref mods.poise, remaining);
                    else if (attack)
                    {
                        switch (type)
                        {
                            case DojoEffect.Wave:
                                effect = System.Math.Min(waveBudget, remaining);
                                waveBudget -= effect;
                                break;
                            case DojoEffect.Expand:
                                effect = Add(ref expansion, remaining);
                                break;
                            case DojoEffect.Pull: effect = Add(ref mods.pull, remaining); break;
                            case DojoEffect.Delay: effect = Add(ref mods.delay, remaining); break;
                            case DojoEffect.Sunder: effect = Add(ref mods.sunder, remaining); break;
                            case DojoEffect.Multi: effect = Add(ref mods.multi, remaining); break;
                            case DojoEffect.Seeker when rules.Wand: effect = Add(ref mods.seeker, remaining); break;
                            case DojoEffect.Echo when rules.Wand: effect = Add(ref mods.echo, remaining); break;
                            default:
                                if (DojoTerms.Strike(row.id) && rules.PowerPerSpare > 0) power = remaining;
                                if (Attaches(DojoTerms.ElementOf(row.id), rules)) effect = remaining;
                                break;
                        }
                    }
                }
                spare += power;
                usage.Add(row.id, new DojoAllocation(skill, effect, power, remaining - effect - power));
            }

            mods.powerBonus += spare * rules.PowerPerSpare;
            if (attack)
            {
                mods.infusion = new DojoInfusion(expansion);
                foreach (var row in rows)
                {
                    var e = DojoTerms.ElementOf(row.id);
                    if (Attaches(e, rules)) mods.infusion = mods.infusion.With(e, row.rank);
                }
            }
            return mods;
        }

        bool Attaches(DojoElement e, DojoWeaponRules rules) =>
            e != DojoElement.None && (!rules.DominantOnly || e == Primary);

        static int Add(ref int value, int remaining)
        {
            int applied = System.Math.Min(DojoSlot.MaxRank - value, remaining);
            value += applied;
            return applied;
        }
    }
}
