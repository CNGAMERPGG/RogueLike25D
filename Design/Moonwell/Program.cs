using System;
using System.Linq;
using RogueLike25D.Moonwell;
using static RogueLike25D.Moonwell.Skill;

class Program
{
    static void Check(bool ok, string why) { if (!ok) throw new Exception(why); }
    static BladeSession Open(Skill id = Waves, Skill passive = Bleed, Skill weapon = Greatsword)
    {
        var s = new BladeSession(27);
        Check(s.Join(1, Blades.Balanced, weapon, id, passive) && s.Begin(), "start"); return s;
    }
    static Snapshot Tick(BladeSession s, Press button = 0)
    {
        Check(s.Submit(1, new Command { Player = 1, Tick = s.Read().Tick + 1, Buttons = button, Aim = new V(1, 0) }), "input");
        s.Step(); return s.Read();
    }
    static Command Bot(Snapshot data)
    {
        var player = data.Players[0];
        Enemy best = null;
        float shortest = float.MaxValue;
        foreach (var e in data.Enemies)
        {
            float dist = (player.Pos - e.Pos).Length;
            if (dist < shortest) { best = e; shortest = dist; }
        }
        var aim = (best.Pos - player.Pos).Unit;
        V move = shortest > 59 ? aim : default;
        if (!Court.Clear(player.Pos, best.Pos, 12))
        {
            V center = best.Pos.X > 900 ? new V(1026, 460) : new V(634, 473);
            move = (center - player.Pos).Unit;
        }
        Press pressed = Press.Attack;
        if (shortest < 190 && player.Cd[1] <= 0) pressed |= Press.E;
        if (shortest < 126 && player.Cd[0] <= 0) pressed |= Press.Weapon;
        if (player.Cd[4] <= 0 && Array.Exists(data.Enemies, e => !e.Ranged && e.Windup > 0 && e.Windup < .17f && (e.Pos - player.Pos).Length <= e.Range + 15))
            pressed |= Press.Dodge;
        return new Command { Tick = data.Tick + 1, Player = 1, Move = move, Aim = aim, Buttons = pressed };
    }
    static int Favor(Snapshot data)
    {
        var f = data.Players[0];
        int pick = 0, high = -1;
        for (int i = 0; i < 3; i++)
        {
            var id = f.Offers[i].Id;
            var score = id == Skill.Lightning ? 7 : id == Skill.Waves ? 6 : id == Skill.Bleed ? 5 : Blades.Passive(id) ? 3 : Blades.Active(id) ? 2 : 0;
            if (score > high) { high = score; pick = i; }
        }
        return pick;
    }
    static void FullRun()
    {
        var host = new BladeSession(213);
        Check(host.Join(1, Blades.Balanced, Greatsword, Waves, Bleed) && host.Begin(), "run");
        Snapshot data = host.Read();
        while (data.Tick < 24000)
        {
            if (data.Phase == Phase.Reward)
            {
                var f = data.Players[0]; int index = Favor(data);
                var id = f.Offers[index].Id;
                int slot = BladeSession.SlotFor(f, id);
                if (slot < 0) slot = Blades.Active(id) ? 2 : 4;
                Console.WriteLine("Room " + data.Room + " cleared, hp " + f.Hp + " at " + data.Tick + " pick " + id);
                Check(host.Choose(1, data.Room, index, slot), "reward");
            }
            else if (data.Phase != Phase.Battle) break;
            else { Check(host.Submit(1, Bot(data)), "cmd"); host.Step(); }
            data = host.Read();
        }
        Check(data.Phase == Phase.Won, "run " + data.Room + " " + data.Phase + " tick " + data.Tick);
        Console.WriteLine("Cleared in " + data.Tick + " ticks, kills " + data.Players[0].Kills);
    }
    static void Defense()
    {
        foreach (var pair in new[] { (Parry, Riposte), (Scale, Delay), (Surge, Barrier), (Waves, Resolve) })
        {
            var s = Open(pair.Item1, pair.Item2);
            var f = s.players[0];
            var enemy = s.enemies[0];
            enemy.Pos = f.Pos + new V(66, 0);
            enemy.Aim = f.Pos;
            enemy.Windup = .01f;
            if (pair.Item2 == Resolve)
            {
                f.Fury = 100;
                Tick(s, Press.Weapon);
                Check(f.Empowered && f.Fury >= 10 && f.Fury < 100, "resolve");
                continue;
            }
            Tick(s, Press.E);
            if (pair.Item1 == Parry)
            {
                Check(f.Hp == f.HpMax && f.Counter > 0 && f.ReadyStrike, "parry");
                Tick(s);
                Tick(s, Press.E);
                Check(f.Counter == 0 && f.Cd[1] > 0, "recast during cooldown");
            }
            else if (pair.Item1 == Scale)
                Check(f.Stored > 0 && f.Debt > 0 && f.Hp < f.HpMax, "mitigate and defer");
            else Check(f.Shield > 0 && enemy.Windup == 0, "interrupt and shield");
        }
    }
    static void Main()
    {
        Defense();
        FullRun();
        var s = new BladeSession(37);
        Check(!s.Begin() && !s.Join(1, new int[9], Twins, Surge, Wake), "budget");
        for (int i = 1; i <= 4; i++) Check(s.Join(i, Blades.Balanced, Twins, Surge, Wake), "join");
        Check(!s.Join(5, Blades.Balanced, Twins, Surge, Wake) && s.Begin(), "party size");
        var cmd = new Command { Player = 2, Tick = 1, Move = new V(1, 0) };
        Check(!s.Submit(1, cmd) && s.Submit(2, cmd) && !s.Submit(2, cmd), "authority");
        var before = s.Read(); before.Players[0].Slots[0] = Hammer; s.Step();
        Check(!s.Submit(2, cmd) && s.Read().Players[0].Slots[0] == Twins && s.Read().Players[1].Pos.X > before.Players[1].Pos.X, "snapshot and stale");
        cmd.Tick++; cmd.Move.X = float.NaN; Check(!s.Submit(2, cmd), "finite");
        s.enemies.Clear(); s.Step();
        for (int i = 1; i <= 4; i++)
        {
            var state = s.Read(); var pl = state.Players[i - 1];
            var slot = BladeSession.SlotFor(pl, pl.Offers[0].Id);
            Check(state.Room == 1 && state.Phase == Phase.Reward && !s.Choose(i, 2, 0, slot) && s.Choose(i, 1, 0, slot) && !s.Choose(i, 1, 0, slot), "barrier");
        }
        Check(s.Read().Room == 2, "party ready");
        Check(!Court.Open(new V(500, 380)) && !Court.Clear(new V(360, 380), new V(600, 380)) && !Court.Open(default), "pond");
        for (int i = 1; i <= 10; i++)
        {
            s = Open((Skill)i, (Skill)(10 + i), (Skill)(21 + i % 4));
            s.enemies[0].Pos = s.players[0].Pos + new V(70, 0);
            var snap = Tick(s, Press.E);
            Check(snap.Players[0].Cd[1] > 0 && snap.Events.Any(c => c.Kind == "skill"), "ability " + i);
            Tick(s); Tick(s, Press.Weapon); Check(s.players[0].Cd[0] > 0, "weapon");
        }
        s = Open();
        var f = s.players[0]; f.Slots[2] = Hunt; f.Slots[4] = Lightning; f.Levels[(int)Hunt] = f.Levels[(int)Lightning] = 1;
        var mob = s.enemies[0]; mob.Pos = f.Pos + new V(193, 0); mob.Hp = 500; mob.Windup = .5f;
        var combo = Tick(s, Press.E | Press.R | Press.Weapon);
        foreach (string kind in new[] { "crit", "spin", "wave", "bolt" }) Check(combo.Events.Any(c => c.Kind == kind), kind);
        Check(mob.Stun > 0 && mob.Stacks > 0 && mob.Windup == 0, "electrocution");
        s.enemies.Clear(); s.Step(); f.Offers[0] = new Offer(Parry, 3);
        Check(!s.Choose(1, 1, 0, 3) && s.Choose(1, 1, 0, 2) && s.players[0].Rank(Hunt) == 0 && s.players[0].Rank(Parry) == 3, "replacement");
        for (int seed = 1; seed <= 100; seed++)
        {
            s = new BladeSession(seed); s.Join(1, Blades.Balanced, Greatsword, Waves, Bleed); s.Begin();
            for (int room = 1; room <= 10; room++)
            {
                foreach (var e in s.enemies) Check(Court.Open(e.Pos, e.Radius), "spawn " + room + " " + e.Pos.X);
                s.enemies.Clear(); s.Step(); if (room == 10) break; f = s.players[0];
                Check(f.Offers.Select(x => x.Id).Distinct().Count() == 3, "unique");
                foreach (var o in f.Offers) Check(f.Rank(o.Id) > 0 ? o.Rank == f.Rank(o.Id) + 1 && o.Rank <= 5 : o.Rank < 5, "rank");
                int place = BladeSession.SlotFor(f, f.Offers[0].Id);
                Check(s.Choose(1, room, 0, place < 0 ? (Blades.Active(f.Offers[0].Id) ? 1 : 3) : place), "pick");
            }
            Check(s.Read().Phase == Phase.Won, "end");
        }
        Console.WriteLine("PASS 4 owners, 20 slots, 4 weapons, combo, replacement, 100 seeds x 10 rooms");
    }
}
