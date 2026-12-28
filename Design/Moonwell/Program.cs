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
    static int[] GainFor(Fighter f)
    {
        int[] gain = new int[9];
        for (int n = 0; n < BladeSession.StatReward; n++)
            foreach (int stat in new[] { 0, 1, 7, 8, 3, 2, 4, 5, 6 })
                if (f.Points[stat] + gain[stat] < BladeSession.StatCap) { gain[stat]++; break; }
        return gain;
    }
    static V Seek(V pos, V goal)
    {
        if (Court.Clear(pos, goal, 12)) return (goal - pos).Unit;
        V best = Court.Shrine;
        float cost = float.MaxValue;
        foreach (var p in new[]{Court.Map(352,275),Court.Map(619,265),Court.Map(350,475),Court.Map(613,483),
            Court.Map(1030,468),Court.Map(1290,468),Court.Map(1030,685),Court.Map(1290,667),Court.Shrine})
        {
            float score = (pos - p).Length + (goal - p).Length + (Court.Clear(p, goal, 12) ? 0 : 500);
            if (score < cost && (p - pos).Length > 9 && Court.Clear(pos, p, 12)) { cost = score; best = p; }
        }
        return (best - pos).Unit;
    }
    static Command Bot(Snapshot data)
    {
        var player = data.Players[0];
        if (data.Phase == Phase.Cleared)
            return new Command
            {
                Tick = data.Tick + 1,
                Player = 1,
                Move = Seek(player.Pos, Court.Shrine),
                Buttons = (player.Pos - Court.Shrine).Length < 60 ? Press.Interact : 0
            };
        Enemy best = null;
        float shortest = float.MaxValue;
        foreach (var e in data.Enemies)
        {
            float dist = (player.Pos - e.Pos).Length;
            if (dist < shortest) { best = e; shortest = dist; }
        }
        var aim = (best.Pos - player.Pos).Unit;
        V move = shortest > 59 ? Seek(player.Pos, best.Pos) : default;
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
            var score = id == Skill.Hunt ? 8 : id == Skill.Lightning ? 7 : id == Skill.Waves ? 6 : id == Skill.Bleed ? 5 : Blades.Passive(id) ? 3 : Blades.Active(id) ? 2 : 0;
            if (score > high) { high = score; pick = i; }
        }
        return pick;
    }
    static void FullRun()
    {
        var host = new BladeSession(213);
        Check(host.Join(1, Blades.Balanced, Greatsword, Waves, Bleed) && host.Begin(), "run");
        Snapshot data = host.Read();
        while (data.Tick < 90000)
        {
            if (data.Phase == Phase.Reward)
            {
                if (!BladeSession.SkillRoom(data.Room))
                {
                    Check(host.Allocate(1, data.Room, GainFor(data.Players[0])), "level");
                    data = host.Read(); continue;
                }
                var f = data.Players[0]; int index = Favor(data);
                var id = f.Offers[index].Id;
                int slot = BladeSession.SlotFor(f, id);
                if (slot < 0) slot = Blades.Active(id) ? 2 : 4;
                Console.WriteLine("Room " + data.Room + " cleared, hp " + f.Hp + " at " + data.Tick + " pick " + id);
                Check(host.Choose(1, data.Room, index, slot), "reward");
            }
            else if (data.Phase != Phase.Battle && data.Phase != Phase.Cleared) break;
            else { Check(host.Submit(1, Bot(data)), "cmd"); host.Step(); }
            data = host.Read();
        }
        if (data.Phase != Phase.Won) Console.WriteLine("Stopped at " + data.Players[0].Pos.X + "," + data.Players[0].Pos.Y + " enemies " + string.Join(", ", data.Enemies.Select(e => e.Pos.X + ":" + e.Pos.Y)));
        Check(data.Phase == Phase.Won, "run " + data.Room + " " + data.Phase + " tick " + data.Tick);
        Console.WriteLine("Cleared in " + data.Tick + " ticks, kills " + data.Players[0].Kills);
    }
    static void Clear(BladeSession s)
    {
        s.enemies.Clear(); s.Step();
        if (s.Read().Phase == Phase.Won) return;
        Check(s.Read().Phase == Phase.Cleared && s.players[0].Offers.Length == 0, "no instant reward");
        Tick(s, Press.Interact); Check(s.Read().Phase == Phase.Cleared, "too far"); Tick(s);
        s.players[0].Pos = Court.Shrine; Tick(s, Press.Interact);
        Check(s.Read().Phase == Phase.Reward, "shrine");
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
    static void Attacks()
    {
        foreach (Pattern attack in Enum.GetValues(typeof(Pattern)))
        {
            var session = Open();
            var f = session.players[0];
            f.Pos = Court.Shrine;
            session.enemies.RemoveRange(1, session.enemies.Count - 1);
            var e = session.enemies[0];
            e.Pos = f.Pos + new V(85, 0);
            e.Boss = attack == Pattern.Barrage || attack == Pattern.Nova;
            e.Ranged = attack == Pattern.Rain || attack == Pattern.Bolt;
            e.Cycle = attack == Pattern.Rain ? 2 : attack == Pattern.Sweep ? 1 :
                attack == Pattern.Barrage ? 3 : attack == Pattern.Nova ? 4 : 0;
            e.Cooldown = 0;
            var initial = Tick(session);
            Check(e.Attack == attack && e.Windup > 0, "select pattern " + attack);
            Check(initial.Events.Any(c => c.Kind == "warn") == (attack != Pattern.Bolt), "warning " + attack);
            if (attack == Pattern.Rain)
            {
                Check(e.Marks.Length == 4, "multi point rain");
                initial.Enemies[0].Marks[0] = default;
                Check((e.Marks[0] - f.Pos).Length < 1, "isolated marks");
            }
            var start = e.Pos;
            while (e.Windup > 0) Tick(session);
            if (attack == Pattern.Thrust)
                Check((e.Pos - start).Length > 0 && (e.Pos - start).Length < 20, "thrust travel");
            if (attack == Pattern.Barrage || attack == Pattern.Bolt)
                Check(session.Read().Shots.Length == (attack == Pattern.Barrage ? 18 : 1), "bolt count");
            else
            {
                for (int i = 0; i < 15; i++) Tick(session);
                Check(f.Hp < f.HpMax, "landed " + attack);
            }
        }
        var push = Open(Surge);
        var enemy = push.enemies[0];
        enemy.Pos = push.players[0].Pos + new V(65, 0);
        var origin = enemy.Pos;
        Tick(push, Press.E);
        Check(enemy.Travel > 0 && (enemy.Pos - origin).Length < 35 && (enemy.Pos - origin).Length > 0, "push travel");
        var waves = Open();
        var attacker = waves.players[0];
        attacker.Pos = Court.Shrine;
        var flank = waves.enemies[0];
        flank.Pos = attacker.Pos + new V(126, 125);
        flank.Cooldown = 1; flank.Speed = 0;
        Tick(waves, Press.E | Press.Attack);
        Check(flank.Hp == flank.HpMax, "wave has travel");
        for (int i = 0; i < 17; i++) Tick(waves);
        Check(flank.Hp < flank.HpMax, "wide wave hits at 45 degrees");
    }
    static void Main()
    {
        Attacks();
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
        Clear(s);
        for (int i = 1; i <= 4; i++)
        {
            var pl = s.Read().Players[i - 1];
            Check(!s.Choose(i, 1, 0, 0) && !s.Allocate(i, 2, GainFor(pl)) && !s.Allocate(i, 1, new int[9]), "invalid reward");
            Check(s.Read().Room == 1 && s.Allocate(i, 1, GainFor(pl)) && !s.Skip(i, 1), "party barrier");
        }
        Check(s.Read().Room == 2 && s.players[0].Stats[0] == Blades.Value(0, 9), "stat carry");
        Check(!Court.Open(Court.Map(500, 380)) && !Court.Clear(Court.Map(360, 380), Court.Map(600, 380)) && !Court.Open(default), "pond");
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
        Check(combo.Waves.Length == 4 && mob.Hp == 500, "travel instead of instant hit");
        for (int step = 0; step < 22 && mob.Stacks == 0; step++) combo = Tick(s);
        Check(combo.Events.Any(c => c.Kind == "crit") && combo.Events.Any(c => c.Kind == "bolt"), "crit + bolt");
        Check(mob.Stun > 0 && mob.Stacks > 0 && mob.Windup == 0, "electrocution");
        for (int n = 1; n < 5; n++) { Clear(s); Check(s.Skip(1, n), "skip"); }
        Clear(s); f = s.players[0]; f.Offers[0] = new Offer(Parry, 3);
        Check(!s.Choose(1, 5, 0, 3) && s.Choose(1, 5, 0, 2) && s.players[0].Rank(Hunt) == 0 && s.players[0].Rank(Parry) == 3, "replacement");
        for (int seed = 1; seed <= 100; seed++)
        {
            s = new BladeSession(seed); s.Join(1, Blades.Balanced, Greatsword, Waves, Bleed); s.Begin();
            for (int room = 1; room <= BladeSession.LastRoom; room++)
            {
                foreach (var e in s.enemies) Check(Court.Open(e.Pos, e.Radius), "spawn " + room + " " + e.Pos.X);
                if (room < BladeSession.LastRoom) Check(s.enemies.GroupBy(e => e.Sector).Count() == 6 && s.enemies.GroupBy(e => e.Sector).Select(g => g.Count()).Distinct().Count() == 1, "density");
                Clear(s); if (room == BladeSession.LastRoom) break; f = s.players[0];
                if (!BladeSession.SkillRoom(room)) { Check(s.Skip(1, room), "skip stats"); continue; }
                Check(f.Offers[0].Rank == f.Rank(f.Offers[0].Id) + 1 || f.Slots.Skip(1).All(id => id == None || f.Rank(id) == 5), "guarantee");
                Check(f.Offers.Select(x => x.Id).Distinct().Count() == 3, "unique");
                foreach (var o in f.Offers) Check(f.Rank(o.Id) > 0 ? o.Rank == f.Rank(o.Id) + 1 && o.Rank <= 5 : o.Rank < 5, "rank");
                int place = BladeSession.SlotFor(f, f.Offers[0].Id);
                Check(s.Choose(1, room, 0, place < 0 ? (Blades.Active(f.Offers[0].Id) ? 1 : 3) : place), "pick");
            }
            Check(s.Read().Phase == Phase.Won, "end");
        }
        Console.WriteLine("PASS 4 owners, 20 slots, 4 weapons, combo, replacement, 100 seeds x 31 rooms");
    }
}
