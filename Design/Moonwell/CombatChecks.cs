using System;
using System.Collections.Generic;
using System.Linq;
using RogueLike25D.Moonwell;
using static RogueLike25D.Moonwell.Skill;

// No scene, input, simulation loop or shared RNG needed for the combat rules.
static class CombatChecks
{
    static void Check(bool ok, string rule)
    {
        if (!ok) throw new Exception("Combat rule failed: " + rule);
    }

    static Fighter Player(int id)
    {
        var f = new Fighter { Id = id, Points = (int[])Blades.Balanced.Clone() };
        CombatAttributes.Initialize(f);
        f.Slots[0] = Greatsword;
        return f;
    }

    static Enemy Target(int id, int x) =>
        new Enemy { Id = id, Pos = new V(x, 0), Hp = 1000, HpMax = 1000 };

    public static void Run()
    {
        var f = Player(1);
        var ally = Player(2);
        var target = Target(101, 45);
        var hidden = Target(102, 50);
        var near = Target(103, 95);
        var far = Target(104, 160);
        var events = new List<string>();
        int rolls = 0;
        var rules = new CombatRules(new[] { f, ally }, new[] { target, hidden, far, near },
            n => { rolls++; return n - 1; }, (a, b) => a.X != 50 && b.X != 50,
            (kind, from, to, value, owner, step) => events.Add(kind));

        f.Levels[(int)Bleed] = f.Levels[(int)Lightning] = f.Levels[(int)Siphon] = 1;
        f.LeechHits = 3;
        f.DrainCharge = 80;
        f.Hp -= 1;
        target.Block = 1;
        rules.Hits.Resolve(f, target, 10, HitKind.Blade);
        Check(events.SequenceEqual(new[] { "block" }) && rolls == 0 && target.Retaliate &&
            f.LeechHits == 3 && target.Stacks == 0 && target.Hp == 1000, "block before roll and enchants");

        events.Clear();
        FighterBuffs.ApplyHunt(f);
        EnemyEffects.ApplyBleed(ally, near, 1);
        rules.Hits.Resolve(f, target, 10, HitKind.Blade);
        Check(string.Join(",", events) == "hunt,crit,drain,recover,hit,bolt,conduct,bolt,hit" &&
            rolls == 0 && target.Stacks == 2 && f.Hp == f.HpMax - .5f, "guaranteed crit and drain order");
        Check(near.Hp < 1000 && near.Shock == 0 && hidden.Hp == 1000 && far.Hp == 1000,
            "one jump to nearest visible target without recursion");

        float before = near.Hp;
        f.Hunt = 0;
        FighterBuffs.ApplyThunder(f);
        rules.Hits.Resolve(f, target, 10, HitKind.Wave);
        Check(rolls == 1 && f.LeechHits == 4 && target.Stacks == 3 && target.Shock > 0 &&
            near.Hp == before, "wave inherits bleed but cannot fork, drain or bypass shock cooldown");
        rules.Hits.Resolve(f, far, 10, HitKind.Spell);
        Check(rolls == 2 && far.Hp == 990 && far.Stacks == 0, "spell skips weapon passives");

        EnemyEffects.ApplyBleed(f, target, 3);
        float strongest = target.BleedDamage;
        target.BleedTick = .01f;
        EnemyEffects.ApplyBleed(ally, target, 0);
        Check(target.Stacks == 3 && target.BleedDamage == strongest && target.BleedTick == .01f,
            "bleed refresh preserves potency, cap and tick");
        target.Hp = 1;
        events.Clear();
        rules.Effects.Tick(target);
        Check(ally.Kills == 1 && f.Kills == 0 && rules.Damage.Apply(f, target, 10) == 0 &&
            events.SequenceEqual(new[] { "hit", "break" }) && rolls == 2, "single kill credited to latest source");

        rules.Effects.Shred(far, 2, .25f);
        Check(DamageResolver.Calculate(f, far, 20) == 25 && far.Hp == 990, "damage preview is read-only");
        FighterBuffs.ApplyRally(f);
        f.Levels[(int)Delay] = 1;
        rules.Vitals.Hurt(f, 1, new V(1, 0));
        Check(f.Shield == 0 && f.Debt == .5f && f.Hp == f.HpMax - .5f, "shield precedes delayed damage");
        CheckAdapter();
        Console.WriteLine("PASS combat rules, event order, RNG, ownership, element actions");
    }

    static void CheckAdapter()
    {
        var s = new BladeSession(1);
        s.players.Add(Player(7));
        var e = Target(81, 45);
        s.enemies.Add(e);
        var elements = s.TestElements;
        elements.Shred(e.Id, 1, .25f);
        elements.ApplyBleed(7, e.Id, 2);
        elements.Strike(7, e.Id, 20);
        Check(e.BleedOwner == 7 && e.Hp == 975 && e.Paralyzed > 0, "element skill by owner and target ID");
    }
}

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        internal IElementActions TestElements => (IElementActions)spellActions;
    }
}
