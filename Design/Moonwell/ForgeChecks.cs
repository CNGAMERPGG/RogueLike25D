using System;
using System.Linq;
using RogueLike25D.Moonwell;
internal static class ForgeChecks
{
    static void Check(bool ok, string msg) { if (!ok) throw new Exception(msg); }
    static BladeSession Create(int w = 1, int a = 0, int d = 5, params int[] mods)
    {
        var s = new BladeSession(14);
        var b = new ForgeBuild { Weapon = w, Art = a, Step = d, Lab = true };
        if (mods.Length > 0) b.Mods = mods;
        Check(s.Join(1, Blades.Balanced, Skill.Greatsword, Skill.Waves, Skill.Bleed) && s.EquipForge(1, b) && s.Begin(), "join");
        var f = s.players[0];
        f.Pos = Court.Shrine;
        foreach (var e in s.enemies) { e.Hp = e.HpMax = 100000; e.Pos = f.Pos + new V(38, 0); e.Stun = 1000; e.Cooldown = 20; }
        return s;
    }
    static void Tick(BladeSession s, int j, Press keys)
    {
        Check(s.Submit(1, new Command { Tick = j, Player = 1, Aim = new V(1, 0), Buttons = keys }), "tick " + j);
        s.Step();
    }
    static void ConditionChecks()
    {
        var session = Create(1, 3);
        var f = session.players[0];
        var plan = ForgeRule.Default();
        plan[3].Enabled = false;
        plan[0].Gate = 4;
        Check(session.EditRules(1, plan), "valid setup");
        plan[0].Gate = 0;
        Check(f.Forge.Flow.Rules[0].Gate == 4, "authority isolation");
        int tick = 0;
        void Until(int count)
        {
            while (f.Forge.Flow.Counts[0] < count && tick < 900) Tick(session, ++tick, Press.Attack);
            Check(f.Forge.Flow.Counts[0] == count, "advance a single action");
        }
        Until(3);
        Check(f.Forge.Flow.Depth == 3 && f.Forge.Flow.Ready[0] == 0 &&
            session.CopyEvents().Any(c => c.Kind == "slash"), "depth fallback");
        plan[0].Join = 1;
        plan[0].Second = new RuleTest(TestKind.Wounded, 1);
        Check(session.EditRules(1, plan), "and");
        Until(6);
        Check(f.Forge.Flow.Ready[0] == 0, "unmet second condition");
        plan[0].Join = 2;
        Check(session.EditRules(1, plan), "or");
        Until(9);
        Check(f.SpinTime > 0 && f.Cd[1] == 0 && !session.CopyEvents().Any(c => c.Kind == "slash"), "third replaces basic");
        int ready = f.Forge.Flow.Ready[0];
        plan[0].First.Value = 0;
        Check(!session.EditRules(1, plan), "invalid frequency");
        Check(session.EditRules(1, ForgeRule.Default()) && f.Forge.Flow.Ready[0] == ready, "edits retain cooldown");
        Check(f.Forge.Flow.Counts[3] == 8, "one weapon test per connected attack, never per damage segment");
        Console.WriteLine("PASS conditions, depth, AND/OR, return fallback, cooldown and counters");
    }
    internal static void Run()
    {
        ConditionChecks();
        var s = Create(1, 0, 5, 0, 2, 1, -1, -1, -1, -1, -1, -1, -1, -1);
        Tick(s, 1, Press.Weapon);
        Check(s.enemies[0].Stacks > 0 && s.enemies[0].Frozen > 0 && s.enemies[0].Shock > 0, "three elements");
        Check(s.players[0].Forge.Count == 0, "right count");
        Console.WriteLine("Tri-element reaction OK");
        s = Create(8, 0, 5, 0, -1, -1, -1, -1, -1, -1, 1, 13, 14, 15);
        for (int t = 1; t < 250; t++) Tick(s, t, Press.Attack);
        Check(s.players[0].Forge.Count >= 5, "fifth hit");
        bool boom = false;
        for (int t = 250; t < 900; t++) { Tick(s, t, Press.Attack); boom |= s.CopyEvents().Any(e => e.Kind == "nova"); }
        Check(boom, "nuke"); Console.WriteLine("Nuke OK");
        s = Create(17, 2, 7);
        var shield = s.players[0];
        s.ForgeTestShot();
        Tick(s, 1, Press.Weapon);
        Check(shield.Cd[1] == 0 && s.CopyEvents().Any(c => c.Kind == "parry"), "refund guard");
        Tick(s, 2, 0);
        s.ForgeTestShot();
        Tick(s, 3, Press.Dodge);
        Check(shield.Dodges == 2, "step guard refund");
        s = Create(0, 0, 0, 0, -1, -1, -1, -1, -1, -1, 9, 16, 17, 18);

        Check(s.players[0].Forge.DodgeAuto && s.players[0].Forge.Parallel, "auto+manual");
        s.players[0].Forge.Mods[10] = 23;
        s.ForgeTestShot();
        Tick(s, 1, 0);
        Check(s.players[0].Dodges == 1, "danger trigger");
        s = Create(0, 1, 0);
        Tick(s, 1, Press.Weapon);
        for (int t = 2; t < 40; t++) Tick(s, t, Press.Weapon);
        Check(s.players[0].ChargeSlot == 1, "hold charge");
        Tick(s, 40, 0); Check(s.Read().Waves.Length > 0, "release wave");
        Tick(s, 41, Press.Dodge); for (int t = 42; t < 59; t++) Tick(s, t, 0);
        Tick(s, 59, Press.Dodge); Check(s.players[0].Dodges == 0, "two charges");
        for (int t = 60; t < 90; t++) Tick(s, t, 0); Tick(s, 90, Press.Dodge);
        Check(s.players[0].Dodges == 0 && s.players[0].Dash == 0, "no free third");
        var detached = s.Read().Players[0].Forge;
        detached.Mods[0] = 11; Check(s.players[0].Forge.Mods[0] != 11, "immutable snapshot");
        Console.WriteLine("guard, charges, wave, snapshot OK");
        for (int i = 0; i < 124; i++)
        {
            int[] mods = { i % 40, (i + 1) % 40, (i + 2) % 40, i % 32, (i + 1) % 32, i % 28, (i + 1) % 28, i % 24, (i + 1) % 24, (i + 2) % 24, (i + 3) % 24 };
            s = Create(i % 48, i % 24, i % 16, mods);
            var f = s.players[0];
            for (int t = 1; t <= 460; t++)
            {
                f.Hp = f.HpMax;
                Tick(s, t, Press.Attack | (t % 185 < 80 && t % 185 > 20 ? Press.Weapon : 0) | (t % 96 == 0 ? Press.Dodge : 0));
                Check(f.Pos.Valid && f.Dodges >= 0 && f.Dodges <= 2 && f.Fury >= 0 && f.Fury <= 100, "resource " + i);
            }
            Check(f.Forge.Count > 0, "attack " + i);
        }
        Console.WriteLine("124 combinations OK");
        s = Create();
        int j = 0;
        while (s.CurrentPhase != Phase.Won && j < 9000)
        {
            var f = s.players[0];
            if (s.CurrentPhase == Phase.Reward)
            {
                if (f.Page == RewardPage.Skills)
                {
                    Check(f.Forge.Deals.Length == 3, "draft");
                    Check(!s.ForgePick(1, s.CurrentRoom, 0, 99), "reject invalid");
                    Check(s.ForgePick(1, s.CurrentRoom, 0, 0), "accept valid");
                }
                else Check(s.Skip(1, s.CurrentRoom), "skip");
            }
            else
            {
                foreach (var e in s.enemies) e.Hp = 0;
                f.Pos = Court.Shrine; Tick(s, ++j, s.CurrentPhase == Phase.Cleared ? Press.Interact : 0);
            }
        }
        Check(s.CurrentPhase == Phase.Won, "clear"); Console.WriteLine("20 rooms OK");
    }
}

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        internal void ForgeTestShot()
        {
            shots.Add(new Shot { Id = 600, Pos = players[0].Pos + new V(tick == 2 ? 48 : 15, 0), Dir = new V(-1, 0), Life = 3, Damage = 1 });
        }
    }
}
