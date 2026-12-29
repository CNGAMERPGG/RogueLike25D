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
    static int RewardInput(Fighter f, int room)
    {
        if (f.Page == RewardPage.Fork) return f.Hp <= f.HpMax - 1.5f ? 0 : 1;
        if (f.Page != RewardPage.Shop) return -1;
        if (!f.Trained && f.Rank(f.Slots[1]) < BladeSession.RankCap(room) && f.Gold >= BladeSession.Tuition(f.Rank(f.Slots[1]))) return 3;
        foreach (var b in new[] { Blessing.Haste, Blessing.Plate, Blessing.Remedy, Blessing.Edge, Blessing.Focus, Blessing.Tempo, Blessing.Mercy, Blessing.Spring, Blessing.Heart, Blessing.Precision, Blessing.Tide })
        {
            int index = Array.IndexOf(f.Choices, b);
            if (index >= 0 && (f.Sold & (1 << index)) == 0 && f.Gold >= BladeSession.Cost(b)) return index;
        }
        return -1;
    }
    static V Seek(V pos, V goal) => (BladeSession.Waypoint(pos, goal, 12) - pos).Unit;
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
        if (data.WaveDelay > 0) return new Command { Player = 1, Tick = data.Tick + 1, Move = Seek(player.Pos, Court.Shrine) };
        Enemy best = null;
        float shortest = float.MaxValue;
        foreach (var e in data.Enemies)
        {
            float dist = (player.Pos - e.Pos).Length;
            if (dist < shortest) { best = e; shortest = dist; }
        }
        var aim = (best.Pos - player.Pos).Unit;
        V move = shortest > WeaponProfile.Of(player.Slots[0]).Reach - 8 || !Court.Clear(player.Pos, best.Pos) ? Seek(player.Pos, best.Pos) : default;
        Press pressed = shortest < WeaponProfile.Of(player.Slots[0]).Reach + best.Radius + 8 ? Press.Attack : 0;
        if (player.Slots[2] != Skill.None && shortest < 134 && player.Cd[2] <= 0) pressed |= Press.R;
        if (shortest < 190 && player.Cd[1] <= 0) pressed |= Press.E;
        if (shortest < 126 && player.Cd[0] <= 0) pressed |= Press.Weapon;
        if (player.InBasic && player.Cd[3] > .1f || player.SpinTime > 0 || player.ArtTime > 0) pressed &= Press.Attack;
        if (player.CanDodge && (best.Boss || player.Dodges == Fighter.MaxDodges) && Array.Exists(data.Enemies, e => !e.Ranged && e.Windup > 0 && e.Windup < .17f && (e.Pos - player.Pos).Length <= e.Range + 15))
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
            if (Blades.Active(id) && f.Slots[2] == Skill.None && id != f.Slots[1] ||
                Blades.Passive(id) && f.Slots[4] == Skill.None && id != f.Slots[3]) score += 5;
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
                if (data.Players[0].Page != RewardPage.Skills)
                {
                    var player = data.Players[0]; int input = RewardInput(player, data.Room);
                    bool ok = player.Page == RewardPage.Fork ? host.Claim(1, data.Room, input == 0) :
                        input < 0 ? host.Skip(1, data.Room) : input >= 3 ? host.Train(1, data.Room, input - 2) : host.Buy(1, data.Room, input);
                    Check(ok, "settlement"); data = host.Read(); continue;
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
        int floor = s.Read().Room;
        var plan = new RoomPlan(floor);
        for (int index = 1; index < plan.WaveCount; index++)
        {
            var waiting = s.Read();
            Check(waiting.Phase == Phase.Battle && waiting.Enemies.Length == 0 && waiting.Arrivals.Length == plan.WaveSize(index + 1), "defer reward");
            s.players[0].Pos = Court.Shrine;
            Tick(s, Press.Interact);
            for (int i = 1; i < BladeSession.ArrivalTicks; i++) s.Step();
            int ranged = plan.WaveSize(index + 1) >= 4 && floor >= 10 && index + 1 == plan.WaveCount ? 2 : 1;
            Check(s.enemies.Count == plan.WaveSize(index + 1) && s.enemies.Count(e => e.Ranged) == ranged && s.Read().Wave == index + 1, "next wave");
            Check(s.enemies.Select(e => e.Sector).Distinct().Count() == plan.WaveSize(index + 1), "distinct sectors");
            foreach (var e in s.enemies) Check(Court.Open(e.Pos, e.Radius), "wave spawn " + e.Pos.X + " " + e.Pos.Y);
            s.enemies.Clear(); s.Step();
        }
        Check(s.Read().Phase == Phase.Cleared && s.players[0].Offers.Length == 0, "no instant reward");
        s.players[0].Pos = Court.Map(836, 685); Tick(s, Press.Interact); Check(s.Read().Phase == Phase.Cleared, "too far"); Tick(s);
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
            var response = Tick(s, Press.E);
            if (pair.Item1 == Parry)
            {
                var spark = response.Events.Single(c => c.Kind == "parry");
                Check(spark.Owner == f.Id && (spark.To - spark.From).X > .99f && !response.Events.Any(c => c.Kind == "guard"), "directional parry only");
                Check(f.Hp == f.HpMax && f.Counter > 0 && f.Cd[1] == 0 && f.ReadyStrike, "parry");
                Tick(s, Press.Attack);
                Check(f.InBasic, "start attack before counter");
                var counter = Tick(s, Press.E);
                Check(!f.InBasic && f.Counter == 0 && f.Cd[1] == 0 && counter.Events.Any(c => c.Kind == "cut"), "counter keeps refund");
                Tick(s); Tick(s, Press.E);
                Check(f.Guard > 0 && f.Cd[1] > 0, "guard immediately after counter");
            }
            else if (pair.Item1 == Scale)
                Check(f.Stored > 0 && f.Debt > 0 && f.Hp == f.HpMax && f.Cd[1] > 0, "mitigate and defer");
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
            e.Ranged = attack == Pattern.Rain || attack == Pattern.Bolt || attack == Pattern.Fan;
            e.Stage = 3;
            if (attack == Pattern.Barrage) { e.Hp = e.HpMax * .5f; e.Chain = 2; }
            if (attack == Pattern.Nova) e.Chain = 1;
            e.Cycle = attack == Pattern.Rain ? 2 : attack == Pattern.Sweep ? 1 :
                attack == Pattern.Barrage || attack == Pattern.Nova ? 2 : attack == Pattern.Heavy ? 3 : attack == Pattern.Fan ? 1 : 0;
            e.Cooldown = 0;
            var initial = Tick(session);
            Check(e.Attack == attack && e.Windup > 0, "select pattern " + attack);
            Check(initial.Events.Any(c => c.Kind == "warn"), "warning " + attack);
            int count = attack == Pattern.Bolt ? 1 : attack == Pattern.Fan ? 3 : attack == Pattern.Barrage ? 18 : 0;
            var paths = initial.Enemies[0].ShotPaths;
            Check(paths.Length == count && initial.Shots.Length == 0, "preview before damage " + attack);
            if (count > 0)
            {
                foreach (var path in paths)
                {
                    var delta = path.End - path.Origin;
                    Check((path.Origin - e.Pos).Length < .01f && path.Direction.Dot(delta.Unit) > .999f &&
                        Court.Open(path.End, 4), "valid lane " + attack);
                    Check(delta.Length >= EnemyProfile.ProjectileSpeed * 2.5f - 6 ||
                        !Court.Open(path.End + path.Direction * 5, 4), "preview ends at cover " + attack);
                }
                var detached = session.Read().Enemies[0].ShotPaths;
                detached[0] = default;
                Check(e.ShotPaths[0].Direction.Length > .99f, "preview snapshot is isolated");
                f.Pos = Court.Move(f.Pos, new V(0, 63));
            }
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
            if (count > 0)
            {
                var after = session.Read();
                Check(after.Shots.Length == count && after.Enemies[0].ShotPaths.Length == 0, "fire and clear " + attack);
                for (int i = 0; i < count; i++)
                {
                    var shot = after.Shots[i];
                    Check((shot.Dir - paths[i].Direction).Length < .001f &&
                        (shot.Pos - paths[i].Origin - shot.Dir * (EnemyProfile.ProjectileSpeed / 60)).Length < .01f,
                        "shot follows preview after player moves " + attack + " " + i);
                }
            }
            else
            {
                for (int i = 0; i < 15; i++) Tick(session);
                Check(f.Hp < f.HpMax, "landed " + attack);
            }
        }
        Console.WriteLine("PASS telegraphs: shot, fan, boss barrage, ground marks, cover and aim lock");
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
        flank.Pos = attacker.Pos + new V(-126, 125);
        flank.Cooldown = 1; flank.Speed = 0;
        waves.Submit(1, new Command { Player = 1, Tick = 1, Buttons = Press.E | Press.Attack, Aim = new V(-1, 0) }); waves.Step();
        Check(flank.Hp == flank.HpMax, "wave has travel");
        for (int i = 0; i < 17; i++) Tick(waves);
        Check(flank.Hp == flank.HpMax, "sword beam misses flank at 45 degrees");
        waves = Duel();
        attacker = waves.players[0];
        attacker.Slots[2] = MoonDraw;
        attacker.Levels[(int)MoonDraw] = 1;
        flank = waves.enemies[0];
        flank.Pos = attacker.Pos + new V(-126, 125);
        for (int i = 0; i < 53; i++) Tick(waves, Press.R);
        Check(waves.Submit(1, new Command { Player = 1, Tick = 54, Aim = new V(-1, 0) }), "aim on release");
        waves.Step();
        Check(flank.Hp == flank.HpMax, "draw has travel");
        for (int i = 0; i < 19; i++) Tick(waves);
        Check(flank.Hp < flank.HpMax, "charged draw reaches flank at 45 degrees");
    }
    static BladeSession Duel()
    {
        var s = Open();
        s.enemies.RemoveRange(1, s.enemies.Count - 1);
        s.players[0].Pos = Court.Shrine;
        var e = s.enemies[0];
        e.Pos = Court.Shrine;
        e.Speed = 0;
        e.Cooldown = 100;
        return s;
    }
    static void Hearts()
    {
        var s = Duel(); var f = s.players[0]; var e = s.enemies[0];
        Check(f.Hp == 5 && f.HpMax == 5, "five hearts");
        foreach (bool boss in new[] { false, true })
        {
            e.Boss = boss;
            e.Pos = f.Pos;
            e.ContactLock = 0;
            e.Travel = 0;
            f.Shield = .5f;
            f.ShieldTime = 3;
            f.ArmorCharge = 100;
            for (int i = 0; i < 60; i++) Tick(s);
            Check(f.Hp == 5 && f.Shield == .5f && f.ArmorCharge == 100 &&
                f.Immunity == 0 && f.Stagger == 0, "touch is harmless, boss=" + boss);
            if (!boss) Check((e.Pos - f.Pos).Length > 28, "body separation still works");
            f.Shield = 0;
            f.ArmorCharge = 0;
            e.Pos = f.Pos;
            e.ContactLock = e.Travel = 0;
            var overlap = Tick(s);
            Check(f.Hp == 5 && f.Immunity == 0 && f.Stagger == 0 &&
                !overlap.Events.Any(c => c.Kind == "hurt" || c.Kind == "parry" || c.Kind == "evade"),
                "no touch damage or defence triggers, boss=" + boss);
        }
        s = Duel(); f = s.players[0]; e = s.enemies[0];
        // Exercise real projectile damage, immunity and armor without relying on contact.
        s.AddStationaryTestShot(1, f.Pos, .5f); Tick(s);
        Check(f.Hp == 4.5f && f.Immunity > 0, "projectile hit");
        s.AddStationaryTestShot(2, f.Pos, .5f); Tick(s);
        Check(f.Hp == 4.5f, "immune");
        for (int i = 0; i < 60; i++) Tick(s);
        s.AddStationaryTestShot(3, f.Pos, .5f); Tick(s);
        Check(f.Hp == 4, "second projectile");
        f.Immunity = 0; f.ArmorCharge = 100;
        s.AddStationaryTestShot(4, f.Pos, .5f); Tick(s);
        Check(f.Hp == 4 && f.ArmorCharge < 100, "defense ready");
        f.RegenCharge = 99.999f; Tick(s);
        Check(f.Hp == 4.5f, "half recovery");
        Clear(s);
        f.Prize = Loot.Boon; f.Choices = new[] { Blessing.Heart };
        Check(s.Claim(1, 1, false) && s.players[0].HpMax == 5.5f && s.players[0].Hp == 5f, "growth");
        Clear(s); s.players[0].HpMax = 10; s.players[0].Prize = Loot.Boon; s.players[0].Choices = new[] { Blessing.Heart };
        Check(!s.Claim(1, 2, false), "life cap");
        s = Duel(); f = s.players[0]; e = s.enemies[0];
        e.Pos = f.Pos + new V(85, 0); e.Cycle = 0; e.Cooldown = 0;
        for (int i = 0; i < 83; i++) Tick(s);
        Check(f.Hp == 4 && e.ContactLock > 0, "no double thrust");
        s = Duel(); f = s.players[0]; e = s.enemies[0];
        f.Levels[(int)Delay] = 1; s.AddStationaryTestShot(1, f.Pos, .5f); Tick(s);
        Check(f.Debt == .5f && f.Hp == 5, "deferred hit");
        for (int i = 0; i < 182; i++) Tick(s);
        Check(f.Hp == 4.5f && f.Debt == 0, "debt expires");
        Console.WriteLine("PASS hearts, growth cap, recovery, harmless overlap, projectile immunity, delay, thrust");
    }

    static void Tactics()
    {
        for (int stage = 1; stage <= 6; stage++)
        {
            var s = Open(); var f = s.players[0]; f.Pos = Court.Shrine;
            for (int j = 0; j < s.enemies.Count; j++)
            {
                var e = s.enemies[j]; e.Stage = stage; e.Cooldown = 0; e.Speed = 0; e.Alert = true;
                e.Pos = f.Pos + new V(80 * (float)Math.Cos(j), 80 * (float)Math.Sin(j));
            }
            for (int t = 0; t < 300; t++)
            {
                f.Immunity = 1; Tick(s);
                foreach (bool ranged in new[] { true, false })
                    Check(s.enemies.Count(e => e.Ranged == ranged && (e.Windup > 0 || e.Feint > 0 || e.Strike > 0 || e.Travel > 0 && !e.Pushed)) <= BladeSession.Budget(stage, ranged), "attack budget");
                if (stage == 1) Check(s.enemies.All(e => e.Attack != Pattern.Rain && e.Attack != Pattern.Heavy && e.Attack != Pattern.Fan), "intro attacks");
            }
        }
        var mid = Duel(); var guard = mid.enemies[0];
        guard.Boss = true; guard.Stage = 6; guard.Hp = guard.HpMax * .55f; guard.Cooldown = 0;
        guard.Pos = Court.Shrine + new V(80, 0);
        var second = new System.Collections.Generic.List<Pattern>();
        for (int t = 0; t < 450 && second.Count < 4; t++)
        {
            mid.players[0].Immunity = 2;
            var snap = Tick(mid);
            if (snap.Events.Any(c => c.Kind == "warn")) second.Add(guard.Attack);
        }
        Check(second.SequenceEqual(new[] { Pattern.Thrust, Pattern.Thrust, Pattern.Barrage, Pattern.Rain }), "phase two");
        var duel = Duel(); var boss = duel.enemies[0];
        boss.Boss = true; boss.Stage = 6; boss.Hp = boss.HpMax * .25f; boss.Cooldown = 0;
        boss.Pos = Court.Shrine + new V(80, 0);
        var chain = new System.Collections.Generic.List<Pattern>();
        for (int t = 0; t < 450 && boss.Vulnerable <= 0; t++)
        {
            duel.players[0].Immunity = 2;
            var snap = Tick(duel);
            if (snap.Events.Any(c => c.Kind == "warn")) chain.Add(boss.Attack);
        }
        Check(chain.SequenceEqual(new[] { Pattern.Thrust, Pattern.Sweep, Pattern.Nova, Pattern.Rain }) && boss.Vulnerable > 1.6f, "final combo");
        var counter = Duel(); var g = counter.enemies[0];
        g.Pos = Court.Shrine + new V(55, 0); g.Stage = 5; g.Block = .4f;
        Tick(counter, Press.Attack);
        for (int t = 0; t < 15 && !g.Retaliate; t++) Tick(counter);
        Check(g.Retaliate && g.Hp == g.HpMax, "block");
        for (int i = 0; i < 15; i++) Tick(counter);
        Check(g.Attack == Pattern.Sweep && g.Windup > 0, "retaliate");
        var forecast = Duel(); var caster = forecast.enemies[0];
        caster.Pos = Court.Shrine + new V(-140, 0); caster.Stage = 3; caster.Ranged = true; caster.Cycle = 0;
        for (int i = 0; i < 14; i++)
        {
            forecast.Submit(1, new Command { Player = 1, Tick = i + 1, Move = new V(0, 1), Aim = new V(1, 0) });
            forecast.Step();
        }
        caster.Cooldown = 0; caster.Decide = 0;
        Tick(forecast);
        Check(caster.Attack == Pattern.Bolt && caster.Windup > 0 && caster.Dir.Y > (forecast.players[0].Pos - caster.Pos).Unit.Y, "shot leads movement");
        Check(!Court.Clear(Court.Map(290, 573), Court.Map(440, 573)), "cover collision");
        Console.WriteLine("PASS six tiers, simultaneous attack budgets, guard counter, phase 3 punish window");
    }
    static void Regression()
    {
        var locked = (int[])Blades.Balanced.Clone(); locked[0]--; locked[7] = 1;
        Check(!new BladeSession(7).Join(1, locked, Twins, Waves, Bleed), "rare stat cannot be bought in setup");
        Check(Blades.Value(6, 4) == 120 && Blades.Value(6, 22) < 140, "walking speed");
        foreach (var pool in Court.PoolCenters)
        {
            var p = Court.Map(pool.X - 176, pool.Y);
            var goal = Court.Map(pool.X + 176, pool.Y);
            Check(!Court.Clear(p, goal), "pond blocks");
            for (int i = 0; i < 240 && (goal - p).Length > 6; i++) p = Court.Move(p, Seek(p, goal) * 2);
            Check((goal - p).Length <= 6, "route around pond " + pool.X);
        }
        var s = Duel(); var f = s.players[0];
        f.Spin = 2; f.SpinTime = .25f; f.AttackTime = .2f;
        s.AddStationaryTestShot(1, f.Pos, .5f); Tick(s);
        Check(f.Stagger > 0 && f.Spin == 0 && f.AttackTime == 0, "recoil breaks spin");
        var b = Tick(s, Press.E | Press.Weapon | Press.Dodge | Press.Attack);
        Check(f.Cd.All(x => x == 0) && !b.Events.Any(x => x.Kind == "slash"), "lockout");
        for (int i = 0; i < 14; i++) Tick(s);
        Tick(s, Press.Dodge); Check(f.Dash > 0, "recovered");
        s = Duel(); f = s.players[0]; f.Shield = .5f; f.ShieldTime = 3;
        s.AddStationaryTestShot(1, f.Pos, .5f); Tick(s);
        Check(f.Hp == 5 && f.Stagger == 0 && f.Shield == 0, "shield resists stagger");
        Check(!s.Read().Events.Any(c => c.Kind == "parry"), "shield is not a parry");
        s = Duel(); f = s.players[0]; f.Dash = .2f;
        s.enemies[0].Windup = .01f; s.enemies[0].Attack = Pattern.Sweep;
        var dodge = Tick(s);
        Check(dodge.Events.Any(c => c.Kind == "guard") && !dodge.Events.Any(c => c.Kind == "parry"), "dodge is not a parry");
        s = Open();
        for (int i = 1; i < BladeSession.LastRoom; i++)
        {
            Clear(s);
            f = s.players[0];
            if (f.Page == RewardPage.Fork) { f.Prize = Loot.Coins; f.BonusGold = 25; Check(s.Claim(1, i, false), "coins"); }
            else Check(s.Skip(1, i), "pass");
            if (i % 3 == 0)
            {
                int rank = f.Rank(Waves);
                bool allowed = rank < BladeSession.RankCap(i);
                Check(s.Train(1, i, 1) == allowed && !s.Train(1, i, 1) && !s.Train(1, i, 2), "train limits");
                Check(s.Skip(1, i), "shop done");
            }
        }
        Check(s.players[0].Rank(Waves) == 5, "starter can reach max through training alone");
        Console.WriteLine("PASS two pond routes, stagger, training, setup restrictions");
    }
    static void Arcs()
    {
        foreach (int rank in new[] { 1, 5 })
        {
            var s = Open();
            s.players[0].Levels[(int)Waves] = rank;
            Tick(s, Press.E | Press.Attack);
            for (int j = 0; j < 14 && s.Read().Waves.Length == 0; j++) Tick(s);
            var wave = s.Read().Waves.Single();
            float width = (wave.Point(Crescent.HalfAngle) - wave.Point(-Crescent.HalfAngle)).Length;
            Check(!wave.Expanding && width < (rank == 1 ? 65 : 89), "small crescent");
            for (int n = 0; n < 14; n++) wave = Tick(s).Waves.Single();
            Check(Math.Abs((wave.Point(Crescent.HalfAngle) - wave.Point(-Crescent.HalfAngle)).Length - width) < .01f, "constant width");
            Check(wave.Touches(wave.Point(.6f), 1, wave.Distance - 12) &&
                !wave.Touches(wave.Origin + new V(180, 80), 15, 160), "narrow projectile");
        }
        var caster = Open(MoonDraw);
        var origin = caster.players[0].Pos;
        for (int i = 0; i < 54; i++) Check(Tick(caster, Press.E).Waves.Length == 0, "charging");
        var draw = Tick(caster).Waves.Single();
        Check(draw.Expanding && draw.Reach == 268 && (origin - caster.players[0].Pos).Length < .01f, "stationary charged slash");
        for (int i = 0; i < 19; i++) draw = Tick(caster).Waves.Single();
        Check(draw.Radius > 190 && draw.Touches(origin + new V(180, 80), 15, draw.Distance - 10), "expanding edge");
        Check(!draw.Touches(origin + new V(40, 0), 15, draw.Distance - 10), "hollow wave");
        caster = Open(MoonDraw);
        Tick(caster, Press.E);
        Check(Tick(caster).Waves.Single().Reach < 120, "tap range");
        Console.WriteLine("PASS fixed arcs at ranks 1 and 5, charged slash and tap");
    }
    static void Arsenal()
    {
        float interval = 0, damage = 0;
        foreach (var id in new[] { Twins, Magic, Spear, Greatsword, Hammer })
        {
            var profile = WeaponProfile.Of(id);
            Check(profile.Period > interval && profile.Damage > damage, "weapon order");
            interval = profile.Period; damage = profile.Damage;
            var s = Open(Parry, Resolve, id); var f = s.players[0]; f.Pos = Court.Shrine;
            var e = s.enemies[0]; e.Pos = f.Pos + new V(profile.Reach, 0); e.Speed = 0; e.Cooldown = 99;
            f.Stats[7] = 0;
            Tick(s, Press.Attack);
            Check(f.Winding && e.Hp == e.HpMax, "windup");
            for (int j = 0; j < 25 && f.Winding; j++) Tick(s);
            Check(!f.Winding && e.Hp <= e.HpMax - damage * f.Stats[0] + .01f, "contact " + id);
            while (f.InBasic) Tick(s);
            Tick(s, Press.Weapon);
            Check(f.Cd[0] > 0, "weapon art " + id);
            if (id == Spear) Check(e.Shred > 0 && e.Travel > 0, "spear pierce");
            s = Open(Parry, Resolve, id); f = s.players[0]; f.Pos = Court.Shrine;
            e = s.enemies[0]; e.Pos = f.Pos + new V(profile.Reach + 18, 0); e.Speed = 0; e.Cooldown = 99;
            Tick(s, Press.Attack);
            for (int j = 0; j < 25; j++) Tick(s);
            Check(e.Hp == e.HpMax, "overreach " + id);
        }
        foreach (var id in new[] { Frost, Starfall, Rally })
        {
            var s = Duel(); var f = s.players[0]; var e = s.enemies[0];
            e.Pos = f.Pos + new V(85, 0); f.Slots[1] = id; f.Levels[(int)id] = 1;
            Tick(s, Press.E);
            for (int i = 0; i < 31; i++) Tick(s);
            Check(id == Rally ? f.Shield > 0 && f.RallyTime > 0 : e.Hp < e.HpMax, "mid-game " + id);
        }
        Console.WriteLine("PASS weapon speed, damage order, reach, windup, spear and mid-game actives");
    }
    static void CombatTiming()
    {
        foreach (var weapon in new[] { Twins, Magic, Spear, Greatsword, Hammer })
        foreach (var speed in new[] { 80f, 100f, 135f, 225f, 500f })
        {
            var s = Open(Waves, Resolve, weapon);
            var f = s.players[0];
            f.Stats[1] = speed;
            foreach (var e in s.enemies) { e.Speed = 0; e.Cooldown = 90; e.Pos = Court.Map(230, 500); }
            for (int step = 0; step < WeaponProfile.Count(weapon); step++)
            {
                var timing = WeaponProfile.Of(weapon, step).Timing;
                int total = timing.Duration(100f / speed), hit = timing.Impact(total);
                int previous = -1;
                for (int tick = 0; tick < total; tick++)
                {
                    var snapshot = Tick(s, Press.Attack);
                    Check(f.InBasic && f.ChainStep == step && f.ElapsedTicks == tick, "combo timeline " + weapon + " " + speed + " " + tick);
                    int frame = timing.Sample(tick, total);
                    Check(frame >= previous && frame < timing.Length, "monotonic");
                    previous = frame;
                    if (tick >= hit - timing.Drive && tick <= hit + timing.Hold)
                        Check(frame == timing.Contact + tick - hit, "preserve drive and hold");
                    Check(snapshot.Events.Count(c => c.Kind == "slash") == (tick == hit ? 1 : 0), "one hit per action");
                    Check(!snapshot.Events.Any(c => c.Kind == "weight"), "no camera recoil on miss");
                }
            }
        }
        foreach (var id in new[] { Greatsword, Hammer })
        {
            int total = Enumerable.Range(0, 2).Sum(j => WeaponProfile.Of(id, j).Timing.Duration(100f / 135));
            Check(total == (id == Greatsword ? 61 : 67), "preview cadence at +35%");
        }
        Console.WriteLine("PASS 14 actions at 80/100/135/225/500% with fixed drive and bind");
    }

    static void Chains()
    {
        foreach (var weapon in new[] { Twins, Magic, Spear, Greatsword, Hammer })
        {
            var s = Open(Waves, Resolve, weapon);
            var f = s.players[0];
            foreach (var e in s.enemies) { e.Speed = 0; e.Cooldown = 90; e.Pos = Court.Map(230, 500); }
            int count = WeaponProfile.Count(weapon), hits = 0;
            for (int j = 0; j < 300 && hits <= count; j++)
            {
                var snap = Tick(s, Press.Attack);
                foreach (var ev in snap.Events.Where(x => x.Kind == "slash"))
                {
                    Check(ev.ChainStep == hits % count && f.ElapsedTicks == WeaponProfile.Of(weapon, ev.ChainStep).Timing.Impact(f.AttackTicks), "chain hit phase " + weapon);
                    hits++;
                }
            }
            Check(hits == count + 1, "repeat chain");
            for (int j = 0; j < 90; j++) Tick(s);
            Tick(s, Press.Attack);
            Check(f.ChainStep == 0 && f.Winding, "restart combo");
            while (f.Winding) Tick(s);
            Tick(s, Press.Dodge);
            Check(!f.InBasic && f.Buffered == 0 && f.Dash > 0 && f.ChainWindow == 0, "dodge recovery");
            s = Open(Waves, Resolve, weapon); f = s.players[0];
            Tick(s, Press.Attack);
            var cancel = Tick(s, Press.Dodge);
            Check(!f.InBasic && !f.Winding && !cancel.Events.Any(c => c.Kind == "slash"), "cancel before impact");
        }
        var duel = Duel(); var player = duel.players[0];
        duel.AddStationaryTestShot(1, player.Pos, .5f);
        Tick(duel, Press.Attack);
        Check(player.Hp < 5 && player.InBasic && player.Winding, "hit cannot cancel");
        bool struck = false;
        for (int i = 0; i < 14; i++) struck |= Tick(duel).Events.Any(c => c.Kind == "slash");
        Check(struck, "impact after hit");
        Console.WriteLine("PASS all chains, both dodge cancels, releases, impact during stagger");
    }
    static void SkillCancels()
    {
        foreach (var weapon in new[] { Twins, Magic, Spear, Greatsword, Hammer })
        foreach (var key in new[] { Press.E, Press.R, Press.Weapon })
        foreach (bool recovery in new[] { false, true })
        {
            var s = Open(Waves, Resolve, weapon);
            var f = s.players[0];
            f.Slots[2] = Draw; f.Levels[(int)Draw] = 1;
            foreach (var e in s.enemies) { e.Speed = 0; e.Cooldown = 90; e.Pos = Court.Map(230, 500); }
            Tick(s, Press.Attack);
            int hit = WeaponProfile.Of(weapon).Timing.Impact(f.AttackTicks);
            for (int t = 1; t < hit; t++) Tick(s);
            if (recovery) Check(Tick(s).Events.Count(c => c.Kind == "slash") == 1, "impact before cancel");
            var snap = Tick(s, key | Press.Attack);
            Check(!f.InBasic && !f.Winding && f.ChainWindow == 0 && f.Buffered == 0 && f.Cd[3] == 0,
                "cancel " + weapon + " " + key + " recovery=" + recovery);
            Check(key == Press.Weapon ? f.Cd[0] > 0 && f.ArtTime > 0 : key == Press.E ? f.Waves > 0 : f.ChargeSlot == 2, "cast committed");
            Check(!snap.Events.Any(c => c.Kind == "slash") && f.Rhythm == (recovery ? 1 : 0), "impact counted once");
            for (int t = 0; t < 40; t++) Check(!Tick(s).Events.Any(c => c.Kind == "slash"), "no delayed impact");
        }
        var duel = Open(Shadow, Resolve, Hammer);
        var p = duel.players[0];
        foreach (var e in duel.enemies) { e.Pos = Court.Map(230, 500); e.Cooldown = 90; e.Speed = 0; }
        p.Cd[0] = 2;
        Tick(duel, Press.Attack);
        var miss = Tick(duel, Press.E | Press.R | Press.Weapon);
        Check(miss.Events.Any(c => c.Kind == "miss") && p.InBasic && p.Winding && p.Cd[1] == 0, "invalid casts keep windup");
        while (p.Cd[3] > .11f) Tick(duel);
        Tick(duel, Press.Attack);
        Check(p.Buffered == Press.Attack, "late basic queued");
        p.Slots[1] = Waves; p.Levels[(int)Waves] = 1;
        Tick(duel, Press.E);
        Check(p.Buffered == 0 && !p.InBasic && p.Waves > 0, "cancel clears queued attack");
        Check(!Tick(duel).Players[0].InBasic, "no buffered restart");
        Console.WriteLine("PASS 30 weapon/key/phase cancels, invalid skills, held and buffered attacks");
    }

    static void GuardCooldown()
    {
        var s = Open(Waves, Riposte, Hammer);
        var f = s.players[0]; f.Pos = Court.Shrine;
        f.Slots[2] = Parry; f.Levels[(int)Parry] = 1;
        f.Cd[0] = f.Cd[1] = 8;
        s.enemies.RemoveRange(1, s.enemies.Count - 1);
        var e = s.enemies[0];
        e.Pos = f.Pos + new V(100, 0); e.Ranged = true; e.Speed = 0; e.Cooldown = 0;
        Tick(s, Press.Attack);
        Check(e.Attack == Pattern.Bolt, "ranged setup");
        e.Windup = .01f;
        Tick(s, Press.R);
        Check(!f.InBasic && f.Guard > 0 && f.Cd[2] > 0, "guard cancels before projectile");
        e.Cooldown = 90;
        for (int i = 0; i < 40 && f.Counter <= 0; i++) Tick(s);
        var block = s.Read().Events.Single(c => c.Kind == "parry");
        Check(block.Owner == f.Id && (block.To - block.From).X > .99f, "ranged spark faces source");
        Check(f.Counter > 0 && f.Cd[2] == 0 && f.Cd[0] > 0 && f.Cd[1] > 0 && f.Hp == f.HpMax, "projectile refunds only R");
        for (int i = 0; i < 90; i++) Tick(s);
        Tick(s, Press.R);
        Check(f.Counter == 0 && f.Cd[2] > 0 && f.Guard > 0, "guard again after unused counter");
        for (int i = 0; i < 55; i++) Check(!Tick(s).Events.Any(c => c.Kind == "parry"), "no parry on miss");
        Check(f.Cd[2] > 0 && f.Guard == 0 && f.Counter == 0 && f.AttackTime > 0, "miss keeps cooldown and short slash");
        Console.WriteLine("PASS melee and projectile guard refunds, counter, expiry and whiff");
    }

    static void DodgeReserve()
    {
        foreach (int rank in new[] { 0, 1, 3 })
        {
            var s = Open();
            var f = s.players[0];
            foreach (var e in s.enemies) { e.Speed = 0; e.Cooldown = 90; e.Pos = Court.Map(230, 500); }
            f.Boons[(int)Blessing.Current] = rank;
            int ticks = 75 - 6 * rank;
            Check(f.Dodges == 2 && f.Cd[4] == 0, "full reserve");
            Tick(s, Press.Dodge);
            Tick(s); Tick(s, Press.Dodge);
            Check(f.Dodges == 1, "no overlapping dash");
            for (int i = 3; i < 21; i++) Tick(s);
            float left = f.Cd[4];
            Tick(s, Press.Dodge);
            Check(f.Dodges == 0 && f.Cd[4] < left && f.Dash > 0, "second charge preserves timer");
            for (int i = 22; i < 43; i++) Tick(s);
            Tick(s, Press.Attack);
            Tick(s, Press.Dodge);
            Check(f.InBasic && f.Dodges == 0 && f.Dash == 0, "empty dodge cannot cancel");
            for (int i = 45; i < ticks; i++) Tick(s);
            Check(f.Dodges == 0, "not ready early");
            Tick(s); Check(f.Dodges == 1 && f.Cd[4] > 0, "first recharge");
            for (int i = 0; i < ticks; i++) Tick(s);
            Check(f.Dodges == 2 && f.Cd[4] == 0, "second recharge");
        }
        Console.WriteLine("PASS reserve, cooldown continuity, no third cancel, three recharge speeds");
    }
    sealed class SpellProbe : ISpellActions
    {
        public readonly System.Collections.Generic.List<string> Calls = new System.Collections.Generic.List<string>();
        public void ClearProjectiles(V center, float radius)
        {
            Check(center.X == 50 && radius == 135, "clear shot radius"); Calls.Add("clear");
        }
        public System.Collections.Generic.IEnumerable<int> VisibleEnemies(V center, float radius)
        {
            Check(center.X == 50 && radius == 135, "query radius");
            return new[] { 21, 11 };
        }
        public void SpellHit(int owner, int target, float damage)
        {
            Check(owner == 8 && Math.Abs(damage - 151) < .001f, "spell source and damage");
            Calls.Add("hit" + target);
        }
        public void Freeze(int target, float seconds)
        {
            Check(Math.Abs(seconds - 1.04f) < .001f, "level 3 duration"); Calls.Add("freeze" + target);
        }
        public void Pulse(AreaPulse pulse)
        {
            Check(pulse.Owner == 8 && pulse.Center.X == 50 && pulse.Source == Frost && pulse.Radius == 135, "pulse");
            Calls.Add("pulse");
        }
    }

    static void SpellChecks()
    {
        // Test the public skill in isolation: no session, fighter, level, content loading or Unity.
        var probe = new SpellProbe();
        SkillCatalog.Get(Frost).Execute(new SpellCast(8, new V(50, 70), 3, 100), probe);
        Check(string.Join(",", probe.Calls) == "clear,hit21,freeze21,hit11,freeze11,pulse", "cast order");

        var s = Open(); var f = s.players[0]; f.Pos = Court.Shrine;
        f.Slots[2] = Frost; f.Levels[(int)Frost] = 1;
        var a = s.enemies[0]; var b = s.enemies[1];
        a.Pos = f.Pos + new V(135 + a.Radius, 0);
        b.Pos = f.Pos + new V(136 + b.Radius, 0);
        a.Hp = b.Hp = 5000; a.Cooldown = b.Cooldown = 10;
        a.Frozen = a.Stun = 1.3f;
        s.AddStationaryTestShot(1, f.Pos + new V(0, 135));
        s.AddStationaryTestShot(2, f.Pos + new V(0, 136));
        var snap = Tick(s, Press.R);
        Check(a.Hp < 5000 && a.Frozen > 1.25f && b.Hp == 5000 && b.Frozen == 0, "body radius and refresh");
        Check(snap.Shots.Length == 1 && snap.Shots[0].Id == 2, "projectile center boundary");
        Check(snap.Events.Single(c => c.Kind == Cue.Area).AsArea().Source == Frost && f.Cd[2] == 8, "area dispatch");
        Tick(s); Check(!Tick(s, Press.R).Events.Any(c => c.Kind == Cue.Area), "cooldown");
        s = Duel(); f = s.players[0]; a = s.enemies[0];
        f.Slots[1] = Frost; f.Levels[(int)Frost] = 1;
        f.Pos = Court.Map(290, 573); a.Pos = Court.Map(440, 573);
        a.Hp = 1000;
        Check(!Court.Clear(f.Pos, a.Pos) && (f.Pos - a.Pos).Length < 135, "occlusion fixture");
        Tick(s, Press.E); Check(a.Hp == 1000 && a.Frozen == 0, "pillar blocks freeze");
        s = Open(); f = s.players[0]; f.Pos = Court.Shrine;
        f.Slots[1] = Frost; f.Levels[(int)Frost] = 1;
        a = s.enemies[0]; a.Pos = f.Pos + new V(46, 0); a.Frozen = a.Stun = .4f; a.Hp = 1;
        Check(Tick(s, Press.E).Events.Count(c => c.Kind == Cue.Thaw) == 1, "death shatter");
        Check(!Tick(s).Events.Any(c => c.Kind == Cue.Thaw), "no duplicate shatter");
        Console.WriteLine("PASS isolated frost, order, radius, refresh, cooldown, cover and death");
    }
    static void StatusWindows()
    {
        var s = Open(); var f = s.players[0]; f.Pos = Court.Shrine;
        f.Slots[2] = Frost; f.Levels[(int)Frost] = 1;
        var a = s.enemies[0]; var boss = s.enemies[1];
        a.Pos = f.Pos + new V(62, 0); boss.Pos = f.Pos - new V(62, 0); boss.Boss = true;
        a.Hp = boss.Hp = 5000; a.Cooldown = boss.Cooldown = 10;
        var frost = Tick(s, Press.R);
        Check(a.Frozen > .7f && a.Frozen == a.Stun && boss.Frozen == 0 && boss.Stun == 0, "freeze respects control immunity");
        Check(frost.Events.Any(c => c.Kind == "resist") && boss.Poise > 0, "boss poise cue");
        int thaw = 0;
        for (int i = 0; i < 60; i++) thaw += Tick(s).Events.Count(c => c.Kind == "thaw");
        Check(thaw == 1 && a.Frozen == 0, "one shatter on thaw");
    }
    static void CatalogChecks()
    {
        var starters = SkillCatalog.Starters(SkillKind.Active);
        Check(starters.SequenceEqual(new[] { Surge, Parry, Thunder, Waves, Hunt, Hook, Draw, Quake, Scale, Shadow, MoonDraw }), "active order");
        Check(SkillCatalog.Starters(SkillKind.Weapon).SequenceEqual(new[] { Greatsword, Twins, Magic, Hammer, Spear }), "weapon order");
        Check(SkillCatalog.Starters(SkillKind.Passive).Count == 10, "passives");
        foreach (var def in SkillCatalog.All)
        {
            var s = new BladeSession(4);
            bool valid = s.Join(1, Blades.Balanced, def.Kind == SkillKind.Weapon ? def.Id : Magic,
                def.Kind == SkillKind.Active ? def.Id : Waves, def.Kind == SkillKind.Passive ? def.Id : Bleed);
            Check(valid == def.Starter, "starter " + def.Id);
        }
        Check(!new BladeSession(1).Join(1, Blades.Balanced, Magic, (Skill)999, Bleed), "unknown skill");
        var f = new Fighter();
        Check(SkillCatalog.Get(Frost).Draft.Weight(5, f) == 0 && SkillCatalog.Get(Frost).Draft.Weight(6, f) == 5, "midgame unlock");
        Check(SkillCatalog.Get(Hunt).Draft.Weight(6, f) == 0 && SkillCatalog.Get(Lightning).Draft.Weight(6, f) == 3, "hunt gate");
        f.Levels[(int)Hunt] = 1;
        Check(SkillCatalog.Get(Lightning).Draft.Weight(6, f) == 0 && SkillCatalog.Get(Lightning).Draft.Weight(7, f) == 3, "synergy gate");
        var hand = new DraftHand(); hand.Add(Surge);
        var other = new DraftHand(); other.Add((Skill)((int)Surge + 64));
        Check(!hand.Overlaps(other), "ID collision at +64");
        other.Add(Surge); Check(hand.Overlaps(other), "repeat blocked");
        Console.WriteLine("PASS skill catalog, starter eligibility, unlocks, stable draft IDs");
    }
    static void Main(string[] args)
    {
        if (args.Contains("--forge")) { ForgeChecks.Run(); return; }
        if (args.Contains("--client")) { ClientChecks.Run(); return; }
        if (args.Contains("--modules")) { ModuleChecks.Run(); return; }
        if (args.Contains("--combat")) { CombatChecks.Run(); return; }
        if (args.Contains("--frost")) { SpellChecks(); StatusWindows(); return; }
        CatalogChecks();
        if (args.Contains("--catalog")) { Arsenal(); return; }
        ModuleChecks.Run();
        ClientChecks.Run();
        CombatChecks.Run();
        SpellChecks(); StatusWindows();
        DodgeReserve();
        CombatTiming();
        Chains();
        SkillCancels();
        GuardCooldown();
        Arsenal();
        Arcs();
        Regression(); Hearts(); Tactics(); Attacks();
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
            Check(!s.Choose(i, 1, 0, 0) && !s.Claim(i, 2, false) && !s.Buy(i, 1, 3), "invalid reward");
            Check(s.Read().Room == 1 && s.Claim(i, 1, true) && !s.Skip(i, 1), "party barrier");
        }
        Check(s.Read().Room == 2 && s.players[0].Gold == 10 && s.players[0].Shield == 1, "stat carry");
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
        f.Pos = Court.Shrine; var mob = s.enemies[0]; mob.Pos = f.Pos + new V(166, 0); mob.Hp = 500; mob.Windup = .5f;
        var combo = Tick(s, Press.E | Press.R | Press.Weapon);
        Check(combo.Waves.Length == 4 && mob.Hp == 500, "travel instead of instant hit");
        for (int step = 0; step < 22 && mob.Stacks == 0; step++) combo = Tick(s);
        Check(combo.Events.Any(c => c.Kind == "crit") && combo.Events.Any(c => c.Kind == "bolt"), "crit + bolt");
        Check(mob.Stun > 0 && mob.Stacks > 0 && mob.Windup == 0, "electrocution");
        Check(mob.Paralyzed > 0 && combo.Events.Any(c => c.Kind == "conduct"), "shock pulse");
        for (int t = 0; t < 24; t++) Tick(s);
        Check(mob.Paralyzed == 0 && mob.Shock > 0 && mob.Stacks > 0, "control ends before reaction cooldown");
        for (int n = 1; n < 5; n++) { Clear(s); Check(s.Skip(1, n), "skip"); if (n == 3) Check(s.Skip(1, n), "exit"); }
        Clear(s); f = s.players[0]; f.Offers[0] = new Offer(Parry, 3);
        Check(!s.Choose(1, 5, 0, 3) && s.Choose(1, 5, 0, 2) && s.players[0].Rank(Hunt) == 0 && s.players[0].Rank(Parry) == 3, "replacement");
        for (int seed = 1; seed <= 100; seed++)
        {
            s = new BladeSession(seed); s.Join(1, Blades.Balanced, Greatsword, Waves, Bleed); s.Begin();
            for (int room = 1; room <= BladeSession.LastRoom; room++)
            {
                foreach (var e in s.enemies) Check(Court.Open(e.Pos, e.Radius), "spawn " + room + " " + e.Pos.X);
                if (room < BladeSession.LastRoom) Check(s.enemies.Count == new RoomPlan(room).WaveSize(1) && s.enemies.Count(e => e.Ranged) == 1, "density");
                Clear(s); if (room == BladeSession.LastRoom) break; f = s.players[0];
                if (f.Page == RewardPage.Fork)
                {
                    Check(!BladeSession.SkillRoom(room) && (f.Prize != Loot.Boon || !Blessings.Rare(f.Choices[0])), "fork");
                    Check(s.Claim(1, room, false), "take prize");
                }
                if (!f.Chosen && f.Page == RewardPage.Skills)
                {
                    Check(f.Offers[0].Rank == f.Rank(f.Offers[0].Id) + 1 || f.Slots.Skip(1).All(id => id == None || f.Rank(id) >= BladeSession.RankCap(room)), "guarantee");
                    Check(!f.LastDraft.Overlaps(f.OlderDraft), "repeated draft");
                    Check(f.Offers.Select(x => x.Id).Distinct().Count() == 3, "unique");
                    foreach (var o in f.Offers) Check(f.Rank(o.Id) > 0 ? o.Rank == f.Rank(o.Id) + 1 && o.Rank <= BladeSession.RankCap(room) : o.Rank < BladeSession.RankCap(room), "rank");
                    int place = BladeSession.SlotFor(f, f.Offers[0].Id);
                    Check(s.Choose(1, room, 0, place < 0 ? (Blades.Active(f.Offers[0].Id) ? 1 : 3) : place), "pick");
                }
                if (room % 3 == 0)
                {
                    Check(f.Page == RewardPage.Shop && f.Choices.Distinct().Count() == f.Choices.Length, "market");
                    Check(f.Choices.Count(Blessings.Rare) <= (room < 8 ? 0 : 1) && f.DryRolls <= 2, "rare");
                    int gold = f.Gold;
                    if (f.Gold >= 10 && seed % 2 == 1) Check(s.Refresh(1, room) && !s.Refresh(1, room) && f.Gold == gold - 10, "refresh");
                    for (int j = f.Choices.Length - 1; j >= 0; j--)
                    {
                        int cost = BladeSession.Cost(f.Choices[j]);
                        int cash = f.Gold;
                        Check(s.Buy(1, room, j) == (cash >= cost) && !s.Buy(1, room, j) && f.Gold == (cash >= cost ? cash - cost : cash), "purchase");
                    }
                    Check(s.Skip(1, room), "shop exit");
                }
                Check(s.Read().Room == room + 1 && f.Stats[7] <= 25 && f.Stats[8] <= 198, "caps");
            }
            Check(s.Read().Phase == Phase.Won, "end");
        }
        Console.WriteLine("PASS 4 owners, 20 slots, 5 weapons, combo, replacement, 100 seeds x 24 rooms");
    }
}

// Trial.csproj only. Keep test arrangement out of the Unity runtime API.
namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        internal void AddStationaryTestShot(int id, V position, float damage = 0) =>
            shots.Add(new Shot { Id = id, Pos = position, Damage = damage, Life = 2 });
    }
}
