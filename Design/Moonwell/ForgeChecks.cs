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
    static void WeaveChecks()
    {
        var input = WeaveLink.Input;
        var hit = WeaveLink.Hit;
        var end = WeaveLink.End;
        WeaveCard C(WeaveMove move, WeaveLink link = WeaveLink.Input, WeaveMod mod = WeaveMod.None) => new WeaveCard(move, link, mod);
        var wave = WeaveMove.Wave;
        var spin = WeaveMove.Spin;
        var blade = WeaveMove.Weapon;
        Check(!WeavePlan.Valid(new[] { C(wave,hit) }), "orphan");
        Check(!WeavePlan.Valid(new[] { C(wave), C(wave,hit), C(wave,hit), C(wave,end) }), "chain bound");
        Check(!WeavePlan.Valid(new[] { C((WeaveMove)99) }), "invalid card");
        var session=Create();
        var f=session.players[0];
        var cards=WeavePlan.Example(0);
        Check(session.EditWeave(1,cards),"set weave");
        cards[0]=C(blade);
        session.Read().Players[0].Forge.Weave.Cards[0]=C(blade);
        var order=new System.Collections.Generic.List<WeaveMove>();
        for(int t=1;t<=100;t++)
        {
            Tick(session,t,Press.Attack);
            foreach(var cue in session.CopyEvents())if(cue.Kind=="weave")order.Add((WeaveMove)cue.Value);
        }
        Check(order.Take(4).SequenceEqual(new[]{WeaveMove.Sweep,WeaveMove.Thrust,spin,WeaveMove.Sweep}),"left rotation and isolation");

        (int links,float x,float loss) RunChain(WeaveCard[] chain, float distance,bool edit=false)
        {
            var test=Create();
            var hero=test.players[0];
            foreach(var mob in test.enemies)mob.Pos=hero.Pos+new V(distance,0);
            Check(test.EditWeave(1,chain),"set chain");
            int links=0;
            float x=0;
            bool changed=false;
            for(int t=1;t<=75;t++)
            {
                Tick(test,t,t==1?Press.Attack:0);
                if(edit&&!changed&&test.Read().Waves.Length>0)
                {
                    changed=true;test.EditWeave(1,new[]{C(blade)});
                }
                foreach(var cue in test.CopyEvents())if(cue.Kind=="weave"&&cue.ChainStep>0)
                {
                    links++;x=cue.From.X-Court.Shrine.X;
                    if(edit)Check((WeaveMove)cue.Value==spin,"old projectile keeps payload");
                }
            }
            return (links,x,100000-test.enemies[0].Hp);
        }
        var ranged=RunChain(new[]{C(wave),C(spin,hit)},118,true);
        var close=RunChain(new[]{C(spin),C(wave,hit)},118);
        Check(ranged.links==1&&ranged.x>100&&ranged.loss>0&&close.links==0&&close.loss==0,"swap carrier changes damage");
        var miss=RunChain(new[]{C(wave),C(spin,hit)},-80);
        var expired=RunChain(new[]{C(wave),C(spin,end)},-80);
        Check(miss.links==0&&expired.links==1&&expired.x>120,"end vs miss");
        var many=RunChain(new[]{C(spin,input,WeaveMod.Triple),C(wave,hit),C(WeaveMove.Quake,end)},45);
        Check(many.links==2,"multiple targets and triple do not duplicate child");
        var empty=Create();
        empty.EditWeave(1,new[]{C(spin),C(wave,hit)});
        empty.players[0].Fury=0;
        for(int t=1;t<25;t++)Tick(empty,t,t==1?Press.Attack:0);
        Check(empty.players[0].Forge.Weave.Fallback&&empty.players[0].Fury>=8&&empty.enemies[0].Hp<100000,"fallback hit and energy");
        Console.WriteLine("PASS weave order, carry origin, impact/expiration, triple, independent flight, energy fallback");
    }
    static void WeaveBarChecks()
    {
        var native = new WeaveCard(WeaveMove.Native);
        var frost = new WeaveCard(WeaveMove.Frost, WeaveLink.Hit);
        var left = WeavePlan.Example(0);
        var right = new[] { new WeaveCard(WeaveMove.Wave), frost, native };
        var step = new[] { native, new WeaveCard(WeaveMove.Frost, WeaveLink.Perfect) };
        var s = Create(1, 4, 0);
        var f = s.players[0];
        var b = f.Forge;
        Check(s.EditWeave(1, left, right, step), "equip three bars");
        Check(!s.EditWeave(1, WeavePlan.Example(1), WeavePlan.Default(1), new[] { native, frost })
            && b.Bar(0).Cards[0].Move == WeaveMove.Sweep && b.Bar(1).Cards.Length == 3, "reject invalid set atomically");
        Check(!WeavePlan.Valid(new[] { native }, 0) && !WeavePlan.Valid(step, 1), "native and perfect are lane specific");
        var copy = s.Read().Players[0].Forge;
        right[0] = default; step[1] = default;
        copy.Bar(1).Cards[1] = default; copy.Bar(2).Cards[0] = default;
        Check(b.Bar(1).Cards[0].Move == WeaveMove.Wave && b.Bar(1).Cards[1].Move == WeaveMove.Frost &&
            b.Bar(2).Cards[0].Move == WeaveMove.Native && b.Bar(2).Cards[1].Link == WeaveLink.Perfect, "detached bar inputs and snapshots");

        // Enough for the custom chain, but not for the equipped right-click art.
        foreach (var mob in s.enemies) mob.Pos = f.Pos + new V(118, 0);
        f.Fury = WeavePlan.Cost(b.Bar(1).Cards, 0);
        Tick(s, 1, Press.Weapon);
        Check(f.Fury < 1 && f.Cd[1] > 0 && f.Waves == 0 && b.Bar(1).Cursor == 2, "custom art cost and cooldown");
        float cooldown = f.Cd[1];
        Check(s.EditWeave(1, WeavePlan.Example(1), b.Bar(1).Cards, b.Bar(2).Cards) &&
            f.Cd[1] == cooldown && b.Bar(1).Cursor == 2, "left edit preserves right progress");
        f.Fury = 60;
        int pulses = 0;
        for (int t = 2; t <= 40; t++)
        {
            Tick(s, t, t == 25 ? Press.Weapon : 0);
            pulses += s.CopyEvents().Count(c => c.Kind == "weaveFrost");
        }
        Check(pulses == 1 && f.Waves == 0 && b.Bar(1).Serial == 1 && b.Bar(0).Serial == 0 &&
            b.Bar(2).Serial == 0, "right on-hit chain, independent cursors and cooldown");

        var after = new[] { native, new WeaveCard(WeaveMove.Frost, WeaveLink.End) };
        s = Create(1, 4, 0);
        f = s.players[0];
        Check(s.EditWeave(1, left, after, WeavePlan.Default(2)), "native right and payload");
        f.Fury = f.Forge.ArtCost + after[1].Cost;
        pulses = 0;
        for (int t = 1; t <= 20; t++)
        {
            Tick(s, t, t == 1 ? Press.Weapon : 0);
            pulses += s.CopyEvents().Count(c => c.Kind == "weaveFrost");
        }
        Check(f.Waves > 0 && pulses == 1 && f.Fury < 2, "native art and continuation each billed once");

        void Dodge(WeaveCard[] bar, bool threatened, int fury, bool expectFrost)
        {
            var trial = Create(1, 4, 0);
            var hero = trial.players[0];
            var start = hero.Pos;
            hero.Fury = fury;
            Check(trial.EditWeave(1, left, WeavePlan.Default(1), bar), "equip step");
            if (threatened) trial.ForgeTestShot();
            int hits = 0;
            for (int t = 1; t <= 20; t++)
            {
                Tick(trial, t, t == 1 ? Press.Dodge : 0);
                foreach (var cue in trial.CopyEvents()) if (cue.Kind == "weaveFrost")
                {
                    hits++;
                    Check((cue.From - start).Length > 50, "step follow-up emitted at landing");
                }
            }
            Check((hero.Pos - start).Length > 50 && (threatened ? hero.Dodges == 2 && hero.Cd[4] == 0 : hero.Dodges == 1 && hero.Cd[4] > 0), "only actual dodge refunds a charge");
            Check(hits == (expectFrost ? 1 : 0) && (expectFrost || hero.Fury >= fury), "step trigger and cost");
        }
        var perfect = new[] { native, new WeaveCard(WeaveMove.Frost, WeaveLink.Perfect) };
        Dodge(perfect, false, 40, false);
        Dodge(perfect, true, 40, true);
        Dodge(WeavePlan.Default(2), true, 40, false);
        Dodge(after, false, 40, true);
        Dodge(new[] { new WeaveCard(WeaveMove.Frost) }, false, 40, true);
        Dodge(new[] { new WeaveCard(WeaveMove.Frost) }, false, 0, false);
        var landing = Create(1, 4, 0);
        var dodger = landing.players[0];
        Check(landing.EditWeave(1, left, WeavePlan.Default(1), perfect), "equip landing check");
        dodger.Dodges = 1; dodger.Cd[4] = 1;
        Tick(landing, 1, Press.Dodge);
        landing.ForgeTestShot(); landing.ForgeTestShot();
        int landingPulses = 0;
        for (int t = 2; t <= 20; ++t)
        {
            Tick(landing, t, 0);
            landingPulses += landing.CopyEvents().Count(c => c.Kind == "weaveFrost");
        }
        Check(dodger.Dodges == 1 && dodger.Cd[4] > 0 && landingPulses == 1, "two shots during a single dodge refund only one charge and one follow-up");
        Console.WriteLine("PASS three weave bars, atomic edits, art cooldown, landing, perfect dodge and safe fallback");
    }

    static void ParryChecks()
    {
        var native = new WeaveCard(WeaveMove.Native);
        var parry = new WeaveCard(WeaveMove.Parry);
        var follow = new WeaveCard(WeaveMove.Frost, WeaveLink.PerfectParry);
        var left = WeavePlan.Default(0); var right = WeavePlan.Default(1); var step = WeavePlan.Default(2);
        var invalid = Create(1, 4, 0);
        Check(!invalid.EditWeave(1, new[] { parry }, new[] { native, follow }, step), "non-guard art cannot perfect parry");
        Check(!invalid.EditWeave(1, new[] { new WeaveCard(WeaveMove.Sweep), follow }, right, step), "no orphan perfect parry link");
        Check(!invalid.EditWeave(1, left, right, new[] { parry }), "no parry in dodge bar");
        Check(!invalid.EditWeave(1, new[] { new WeaveCard(WeaveMove.Parry, WeaveLink.Input, WeaveMod.Triple) }, right, step), "no copied parry");

        void Guard(bool primary, int impact, bool perfect, bool rear = false, int art = 4, bool twice = false)
        {
            var s = Create(1, art, 0); var f = s.players[0];
            var cards = new[] { art == 4 ? parry : native, follow };
            var key = primary ? 0 : 1;
            Check(s.EditWeave(1, primary ? cards : left, primary ? right : cards, step), "equip guard " + art);
            f.Immunity = 0; var hp = f.Hp;
            int guards = 0, pulses = 0;
            bool blocked = !rear && impact <= 30;
            string label = $"parry key={key} art={art} impact={impact} rear={rear}";
            for (int t = 1; t <= impact + 2; ++t)
            {
                if (t == impact) { s.ForgeTestShot(rear); if (twice) s.ForgeTestShot(); }
                Tick(s, t, primary ? Press.Attack : Press.Weapon);
                foreach (var cue in s.CopyEvents())
                {
                    if (cue.Kind == "parry") { ++guards; Check(cue.Value == (perfect ? 1 : 0), label + " grade"); }
                    if (cue.Kind == "weaveFrost") ++pulses;
                }
                if (t == impact && blocked) Check(f.Cd[primary ? 3 : 1] == 0, label + " cooldown");
            }
            Check((blocked ? f.Hp == hp : f.Hp < hp) && guards == (blocked ? 1 : 0), label + " damage and feedback");
            Check(pulses == (perfect ? 1 : 0) && f.Forge.Bar(key).Serial == 1, label + " followup and held input");
        }
        Guard(true, 1, true, twice: true);
        Guard(false, 9, true);
        Guard(false, 10, false);
        Guard(true, 32, false);
        Guard(false, 1, false, rear: true);
        Guard(false, 1, true, art: 2);
        Guard(false, 10, false, art: 7);
        Guard(true, 30, false);
        Guard(false, 31, false);

        // Keep a native counter functional when the player swaps a guard out for a different art.
        var original = new[] { native, follow };
        var repaired = WeavePlan.ForArt(original, 4);
        Check(repaired[0].Move == WeaveMove.Parry && original[0].Move == WeaveMove.Native &&
            WeavePlan.Valid(repaired, 1, 4), "guard replacement is copy-on-write");

        var empty = Create(1, 4, 0);
        var fighter = empty.players[0];
        fighter.Fury = 0;
        Check(empty.EditWeave(1, left, repaired, step), "zero-fury guard");
        Tick(empty, 1, Press.Weapon);
        Check(fighter.Guard > 0 && fighter.Cd[1] > 0, "conditional cost must not prevent guard");
        empty.ForgeTestShot();
        Check(empty.Submit(1, new Command { Tick = 2, Player = 1, Aim = new V(-1, 0) }), "reverse aim");
        empty.Step();
        Check(empty.CopyEvents().Count(c => c.Kind == "parry" && c.Value == 1) == 1 &&
            fighter.Cd[1] == 0, "defense uses the original aim, not the live cursor");
        Tick(empty, 3, 0);
        Check(empty.CopyEvents().Count(c => c.Kind == "weaveFrost") == 1, "counter pays from successful block");

        var shoulder = Create(1, 4, 7);
        Check(shoulder.EditWeave(1, left, right, new[] { native, new WeaveCard(WeaveMove.Frost, WeaveLink.Perfect) }), "shoulder link");
        Tick(shoulder, 1, Press.Dodge);
        shoulder.ForgeTestShot();
        Tick(shoulder, 2, 0);
        Tick(shoulder, 3, 0);
        Check(shoulder.players[0].Dodges == 2 && shoulder.CopyEvents().Count(c => c.Kind == "weaveFrost") == 1, "delayed shoulder parry refunds and links once");

        void Avoid(Pattern pattern, bool aimed)
        {
            var trial = Create(1, 4, 0);
            var hero = trial.players[0];
            Check(trial.EditWeave(1, left, right, step), "equip origin check");
            var enemy = trial.enemies[0];
            enemy.Pos = hero.Pos - new V(48, 0);
            enemy.Stun = 0; enemy.Windup = .01f; enemy.Attack = pattern;
            enemy.Dir = new V(aimed ? 1 : -1, 0);
            if (pattern == Pattern.Rain) enemy.Marks = new[] { hero.Pos };
            int confirmations = 0;
            for (int i = 1; i <= 12; i++)
            {
                Tick(trial, i, i == 1 ? Press.Dodge : 0);
                confirmations += trial.CopyEvents().Count(c => c.Kind == "evade");
            }
            Check(confirmations == (aimed ? 1 : 0) && hero.Dodges == (aimed ? 2 : 1), $"origin {pattern} aimed={aimed}");
        }
        Avoid(Pattern.Sweep, false);
        Avoid(Pattern.Sweep, true);
        Avoid(Pattern.Thrust, true);
        Avoid(Pattern.Rain, true);
        Console.WriteLine("PASS guard windows, held input, origin hit tests, counter cost, shoulder and replacement");
    }

    static void TraitChecks()
    {
        var left = new[] { new WeaveCard(WeaveMove.Sweep) };
        var right = WeavePlan.Default(1);
        var step = WeavePlan.Default(2);
        var traits = WeaveTraits.Empty();
        Check(traits.Length == 9 && traits.All(x => x == -1), "empty trait slots");
        int offset = 0;
        for (int bar = 0; bar < 4; ++bar)
        {
            Check(WeaveTraits.Start(bar) == offset && WeaveTraits.Limit(bar) == (bar == 3 ? 3 : 2), "trait slot layout");
            Check(WeaveTraits.Count(bar) == 16, "exclusive trait count");
            for (int id = 0; id < WeaveTraits.Count(bar); ++id)
            {
                var card = WeaveTraits.Get(bar, id);
                Check(!string.IsNullOrWhiteSpace(card.Name) && !string.IsNullOrWhiteSpace(card.Text), "trait label");
            }
            traits[offset] = bar == 1 ? 2 : 0;
            offset += WeaveTraits.Limit(bar);
        }

        var s = Create(2, 4, 0);
        var b = s.players[0].Forge;
        Check(s.EditWeave(1, left, right, step, traits), "equip per-bar traits");
        traits[0] = 1;
        s.Read().Players[0].Forge.Traits[0] = 2;
        Check(s.EditWeave(1, left, right, step) && b.Trait(0, 0) && !b.Trait(0, 1) && b.Trait(3, 0),
            "old overload preserves isolated trait data");
        foreach (int invalid in new[] { 0, -2, 16 })
        {
            var bad = (int[])b.Traits.Clone();
            bad[WeaveTraits.Start(3) + 2] = invalid;
            Check(!s.EditWeave(1, WeavePlan.Example(1), right, step, bad) &&
                b.Bar(0).Cards.Length == 1 && b.Traits.Last() == -1, "reject trait edit atomically");
        }
        Check(!s.EditWeave(1, left, right, step, new int[8]), "reject truncated traits");

        // The second enemy is outside sweep range. Only the weapon's piercing follow-up reaches it.
        s.enemies[0].Pos = Court.Shrine + new V(45, 0);
        var rear = s.enemies[1];
        rear.Pos = Court.Shrine + new V(128, 0);
        s.enemies[2].Pos = Court.Shrine + new V(-180, 0);
        int t = 0;
        for (int strike = 1; strike <= 3; ++strike)
        {
            while (b.Weave.Serial < strike && t < 180) Tick(s, ++t, Press.Attack);
            Check(b.Weave.Serial == strike && s.CopyEvents().Count(c => c.Kind == "wave") == (strike == 3 ? 3 : 0),
                "three crescents only on third left cast");
            if (strike == 1) Check(rear.Hp < rear.HpMax, "weapon pierce on woven sweep");
        }
        s = Create(2, 4, 0);
        var f = s.players[0];
        Check(s.EditWeave(1, left, right, step, b.Traits), "art and dodge traits");
        for (int i = 1; i < s.enemies.Count; ++i) s.enemies[i].Pos = Court.Shrine + new V(-180, 0);
        Tick(s, 1, Press.Weapon);
        Check(Math.Abs(f.Cd[1] - f.Forge.ArtPeriod * .9f) < .001f, "art refund for one close foe");
        var origin = f.Pos;
        Tick(s, 2, Press.Dodge);
        Check(f.Forge.Echo > 1 && (f.Forge.AfterImage - origin).Length < .01f, "dodge decoy at departure");

        // The art enhancement must change the actual hit radius, not just the effect.
        var ice = new[] { new WeaveCard(WeaveMove.Frost) };
        var custom = WeaveTraits.Empty();
        custom[WeaveTraits.Start(1)] = 3;
        s = Create(2, 4, 0);
        Check(s.EditWeave(1, left, ice, step, custom), "expanded right strike");
        var edge = s.enemies[0];
        edge.Pos = Court.Shrine + new V(105 + edge.Radius, 0);
        Tick(s, 1, Press.Weapon);
        Check(edge.Hp < edge.HpMax && s.CopyEvents().Any(c => c.Kind == "weaveFrost" && c.Value > 119),
            "expanded right collision and visual");

        // Release a held art before full charge. Its bonus wave fires exactly once.
        custom[WeaveTraits.Start(1)] = 0;
        custom[WeaveTraits.Start(1) + 1] = 1;
        s = Create(2, 4, 0);
        Check(s.EditWeave(1, left, ice, step, custom), "held right traits");
        int bonusWaves = 0, streams = 0;
        for (t = 1; t <= 40; t++)
        {
            Tick(s, t, t <= 30 ? Press.Weapon : 0);
            if (t == 30) Check(Math.Abs(s.Read().Players[0].Forge.MoonCharge - .5f) < .001f, "charge progress");
            if (t >= 31) Check(s.players[0].Forge.MoonCharge == 0, "released charge");
            bonusWaves += s.CopyEvents().Count(c => c.Kind == "wave");
            streams += s.CopyEvents().Count(c => c.Kind == "cut");
        }
        Check(bonusWaves == 1 && streams == 2, "charge release and channel cadence");

        // Rotate every new trait through its first socket while also using the secondary slots.
        for (int id = 0; id < 16; ++id)
        {
            s = Create(2, 4, 0);
            f = s.players[0];
            for (int bar = 0; bar < 4; ++bar)
                for (int j = 0; j < WeaveTraits.Limit(bar); ++j)
                    traits[WeaveTraits.Start(bar) + j] = (id + j) % 16;
            Check(s.EditWeave(1, left, new[] { new WeaveCard(WeaveMove.Wave) }, step, traits), "trait mix " + id);
            for (t = 1; t <= 150; ++t)
                Tick(s, t, t <= 35 ? Press.Weapon : t == 65 ? Press.Dodge : Press.Attack);
            Check(f.Pos.Valid && f.Fury >= 0 && f.Fury <= 100 && f.Dodges >= 0 && f.Dodges <= 2 &&
                f.Forge.Weave.Serial > 0 && f.Forge.WeaveArt.Serial > 0 && f.Forge.WeaveStep.Serial > 0, "trait combat " + id);
        }
        Console.WriteLine("PASS 64 exclusive traits, snapshots, isolation, piercing, third strike, refund and decoy");
    }

    internal static void Run()
    {
        WeaveChecks();
        WeaveBarChecks();
        ParryChecks();
        TraitChecks();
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
        internal void ForgeTestShot(bool rear = false)
        {
            float side = rear ? -1 : 1;
            shots.Add(new Shot { Id = 600 + shots.Count, Pos = players[0].Pos + new V((tick == 2 ? 48 : 15) * side, 0), Dir = new V(-side, 0), Life = 3, Damage = 1 });
        }
    }
}
