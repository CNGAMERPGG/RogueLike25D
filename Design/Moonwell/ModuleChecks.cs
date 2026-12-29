using System;
using System.Collections.Generic;
using System.Linq;
using RogueLike25D.Moonwell;

static class ModuleChecks
{
    static void Check(bool ok, string rule)
    {
        if (!ok) throw new Exception("Module failure: " + rule);
    }

    public static void Run()
    {
        Rooms();
        Tactics();
        RunWithoutSession();
        Console.WriteLine("PASS isolated Moonwell modules");
    }

    static void RunWithoutSession()
    {
        var f = new Fighter { Id = 1, Points = (int[])Blades.Balanced.Clone(), Pos = Court.Shrine };
        CombatAttributes.Initialize(f);
        var party = new List<Fighter> { f };
        var e = new Enemy { Id = 12, Stage = 1, Ranged = true, Hp = 500, HpMax = 500, Pos = f.Pos + new V(40, 0) };
        var foes = new List<Enemy> { e };
        int shots = 0, pushes = 0;
        CombatCue sink = (kind, from, to, value, owner, step) => { };
        var combat = new CombatRules(party, foes, n => n - 1, (a, b) => true, sink);
        var ai = new EnemyTactics(party, foes, combat, n => n - 1, sink, (source, dir, damage) => shots++);
        ai.BeginRoom();
        ai.Tick(1);
        var profile = new EnemyProfile(false, true, Pattern.Bolt);
        Check(e.Windup == profile.Tell && shots == 0, "telegraph matches attack profile");
        for (int i = 2; i <= 25; i++) ai.Tick(i);
        Check(shots == 1, "one projectile delivered to caller");

        var weapons = new WeaponCombat(foes, combat, sink, (owner, d) => { },
            (owner, victim, offset) => pushes++, (owner, circle) => { });
        f.Slots[0] = Skill.Hammer;
        f.Fury = 50;
        f.Hp -= 1;
        e.Windup = .3f;
        float damage = f.StatValue(Stat.Attack) * (2.15f * (.86f + .004f * f.Fury));
        Check(weapons.TryArt(f) && !weapons.TryArt(f) && pushes == 1 &&
            Math.Abs(e.Hp - (500 - damage)) < .001f && f.Hp == f.HpMax - .5f && f.Fury == 8,
            "hammer consumes pre-hit fury, heals once and respects cooldown");
        var other = new Fighter { Id = 2, Hp = 5 };
        other.Slots[0] = Skill.Twins;
        Check(weapons.TryArt(other) && other.Spin == 3 && f.Spin == 0, "independent weapon owners");
    }

    static void Tactics()
    {
        var shooter = new Enemy { Stage = 6, Cycle = 1, Ranged = true };
        Check(EnemyPatterns.Select(shooter, 200, false, 1, false) == Pattern.Rain &&
              EnemyPatterns.Select(shooter, 200, false, 1, true) == Pattern.Fan &&
              shooter.Cycle == 1, "ranged trap, overlapping rain and read-only preview");
        var boss = new Enemy { Boss = true, HpMax = 100, Hp = 10, Chain = 2, Cycle = 3 };
        Check(EnemyPatterns.Select(boss, 100, false, 0, false) == Pattern.Thrust &&
              boss.Chain == 2 && boss.Cycle == 3, "boss phase preview resets sequence without advancing it");
        var guard = new Enemy { Stage = 3, Cycle = 3 };
        Check(EnemyPatterns.Select(guard, 80, false, 0, false) == Pattern.Heavy, "heavy attack");
        guard.Retaliate = true;
        Check(EnemyPatterns.Select(guard, 80, false, 0, false) == Pattern.Sweep, "retaliation priority");
    }

    static void Rooms()
    {
        var party = new[] { new Fighter { Id = 1, Hp = 4, Pos = Court.Shrine } };
        var spawned = new List<Enemy>();
        int id = 100;
        var director = new RoomDirector(-71, party, () => id++, spawned.Add);
        director.Start(16);
        Check(spawned.Count == 3 && director.Plan.Stage == 4, "room setup");
        spawned.Clear();
        Check(director.QueueNextWave() && !director.QueueNextWave() && id == 103, "one pending wave, no early IDs");
        var expected = director.CopyArrivals();
        director.CopyArrivals()[0] = default;
        party[0].Pos = expected[0];
        for (int i = 1; i < RoomPlan.ArrivalTicks; i++) Check(!director.TickArrival(), "early arrival");
        Check(director.TickArrival() && !director.TickArrival() && spawned.Select(e => e.Pos).SequenceEqual(expected),
            "warning positions persist after movement");
        Check(spawned[0].Id == 103 && id == 106 && director.CopyArrivals().Length == 0, "arrival consumes IDs once");
        int[] totals = { 3, 3, 4, 5, 5, 5, 6, 6, 6, 7, 7, 7, 8, 8, 9, 9, 10, 10, 10, 12, 12, 13, 13, 1 };
        Check(RoomPlan.LastRoom == totals.Length, "journey length");
        for (int floor = 1; floor <= totals.Length; ++floor)
        {
            var route = new RoomPlan(floor);
            int total = 0;
            for (int wave = 1; wave <= route.WaveCount; wave++) total += route.WaveSize(wave);
            Check(total == totals[floor - 1] && route.WaveCount == (floor <= 3 || route.Boss ? 1 : floor < 15 ? 2 : 3), "encounter pacing");
        }
        var plan = new RoomPlan(RoomPlan.LastRoom);
        Check(plan.WaveCount == 1 && plan.WaveSize(1) == 1 && plan.CreateEnemy(1, 0, 7, default, 2).Hp == 7100 * 1.65f,
            "boss party scaling");
    }
}
