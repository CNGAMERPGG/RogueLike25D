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
            Check(WeaveTraits.Count(bar) == (bar == 3 ? 21 : 16), "exclusive trait count");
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
        foreach (int invalid in new[] { 0, -2, WeaveTraits.Count(3) })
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
        Console.WriteLine("PASS 69 exclusive traits, snapshots, isolation, piercing, third strike, refund and decoy");
    }

    static void LoomChecks()
    {
        var b = new ForgeBuild { Art = 3 };
        var loom = WeaveLoom.Begin(b);
        Check(b.Valid() && loom.Size(0) == 5 && loom.Grade(0, 0) == 0, "starter");
        Check(loom.Take(b, LoomPerk.Reverse) && b.Weave.Cursor == 1 &&
              WeavePlan.Next(b.Weave.Cards, 1, true) == 0, "reverse the groups, not their payloads");
        var copy = b.Copy();
        Check(copy.Loom.Take(copy, LoomPerk.Polish, 0) && loom.Grade(0, 0) == 0, "grade snapshot detached");
        var nova = new WeaveCard(WeaveMove.Nova);
        Check(!loom.Allows(nova.Move) && loom.Take(b, LoomPerk.Nova) && loom.Allows(nova.Move), "new unlock");
        Check(loom.Error(new[] { nova }, 0, b.Art) != null && !loom.Take(b, LoomPerk.Polish, 12), "reject early gold and stale slot");
        var counter = new[] { new WeaveCard(WeaveMove.Parry), new WeaveCard(WeaveMove.Nova, WeaveLink.PerfectParry) };
        Check(loom.Error(counter, 1, b.Art) == null && loom.CanFire(counter, 1, 1, 2)
            && !loom.CanFire(counter, 1, 1, 0), "conditional +2");
        var weapon = new WeaveCard(WeaveMove.Weapon);
        var triple = new WeaveCard(WeaveMove.Wave, WeaveLink.Input, WeaveMod.Triple, WeaveMod.Split);
        Check(triple.Cost == 20 && !loom.Allows(triple.Extra), "modifier multiplier");
        Check(loom.Take(b, LoomPerk.DoubleMod) && loom.Take(b, LoomPerk.Split) && loom.Allows(triple.Extra), "dual modifiers");
        var price = b.Copy();
        price.WeaveArt = new WeaveState { Cards = new[] { new WeaveCard(WeaveMove.Wave), new WeaveCard(WeaveMove.Spin, WeaveLink.Hit) } };
        Check(price.ArtOpeningCost(false) == 5 && price.GetArtCost(price.WeaveArt.Cards, 0) == 13 &&
              price.HalfHeartsDue(5, 5, 1, false, false, true) == 0, "an unpaid follow-up must not block the opener in the HUD");
        Check(price.Loom.Take(price, LoomPerk.Sacrifice) &&
              price.HalfHeartsDue(5, 0, 1, false, true, true) < 0 &&
              price.HalfHeartsDue(5, 0, 1.5f, false, true, true) == 2 &&
              price.HalfHeartsDue(5, 0, 1.5f, true, false, true) < 0, "manual sacrifice always leaves at least half a heart");
        Check(price.Loom.Take(price, LoomPerk.Debt) && price.HalfHeartsDue(5, -25, .5f, false, false, true) == 0 &&
              price.HalfHeartsDue(5, -26, .5f, false, false, true) < 0, "fury debt limit");
        var signal = b.Copy();
        Check(signal.Loom.Take(signal, LoomPerk.Signal) && !signal.DodgeAuto && signal.Loom.Take(signal, LoomPerk.Call)
              && !signal.DodgeAuto && signal.Loom.Take(signal, LoomPerk.Auto) && signal.DodgeAuto && signal.Parallel, "automation requires all three");
        for (int id = 0; id < 48; ++id)
            for (int g = 0; g <= 4; ++g)
                for (int variant = 0; variant < 3; variant++)
                {
                    var test = b.Copy();
                    test.Loom.Equip(test, id, g, variant);
                    Check(test.Valid() && test.Loom.Size(0) <= 12 && test.Loom.Size(0) >= 2, "weapon socket map");
                }
        foreach (LoomPerk perk in Enum.GetValues(typeof(LoomPerk)))
        {
            var test = b.Copy();
            if (LoomCards.CanTake(test, perk))
                Check(test.Loom.Take(test, perk) && test.Valid(), "legal upgrade " + perk);
        }
        var t = Create(3, 4, 0);
        var hero = t.players[0];
        var live = hero.Forge;
        var map = WeaveLoom.Begin(live);
        map.Equip(live, 3, 4, 2);
        Check(map.Take(live, LoomPerk.Nova) && map.Take(live, LoomPerk.Reverse), "gold run");
        var plan = Enumerable.Repeat(weapon, map.Size(0)).ToArray();
        for (int i = plan.Length - 3; i < plan.Length; i++) plan[i] = nova;
        Check(t.EditWeave(1, plan), "equip triple gold");
        var illegal = (WeaveCard[])plan.Clone();
        illegal[0] = nova;
        Check(!t.EditWeave(1, illegal), "host rejects illegal first slot");
        var bridge = new[] { weapon, new WeaveCard(WeaveMove.Nova, WeaveLink.Hit) };
        Check(!t.EditWeave(1, bridge), "no early gold via hit");
        hero.Fury = 100;
        int count = 0;
        for (int tick = 1; tick < 200 && count < 4; tick++)
        {
            Tick(t, tick, Press.Attack);
            foreach (var cue in t.CopyEvents().Where(c => c.Kind == "weave"))
            {
                Check((int)cue.Value == (int)(count < 3 ? WeaveMove.Nova : WeaveMove.Weapon), "reverse burst " + count);
                count++;
            }
        }
        Check(count == 4 && hero.Fury < 75, "gold burst must pay and rotate");
        WeaveLoom.Begin(live);
        Check(live.Valid() && !live.Loom.Reverse && !live.Loom.Allows(WeaveMove.Nova), "clean restart");
        Console.WriteLine("PASS loom grade checks, 720 weapon rolls, reverse three-gold burst, costs, restart");
    }

    static void StockChecks()
    {
        var s = Create(0, 7, 0);
        var hero = s.players[0];
        var b = hero.Forge;
        var loom = WeaveLoom.BeginJourney(b, 0);
        hero.Gold = 100;
        var before = loom.Copy();
        var left = b.Weave.Cards;
        var right = b.WeaveArt.Cards;
        var dash = b.WeaveStep.Cards;
        var planes = new[] { left, right, dash };
        Check(loom.OwnedMove(WeaveMove.Weapon) == int.MaxValue && loom.OwnedMove(WeaveMove.Sweep) == 1 &&
            loom.OwnedMove(WeaveMove.Refresh) == 2 && loom.StockError(planes) == null, "starter inventory");
        Check(!s.PurchaseTrait(1, 4, (int)WeaveMove.Weapon) && !s.PurchaseTrait(1, 4, (int)WeaveMove.Nova) &&
              !s.PurchaseTrait(1, 5, (int)WeaveMod.None) && !s.PurchaseTrait(1, 5, -1) &&
              !s.PurchaseTrait(1, 5, (int)WeaveMod.Thunder) && hero.Gold == 100, "no sale of locked or unlimited tiles");

        var two = (WeaveCard[])left.Clone();
        two[0] = new WeaveCard(WeaveMove.Sweep);
        var counter = new[] { right[0], new WeaveCard(WeaveMove.Sweep, WeaveLink.PerfectParry) };
        Check(!s.EditWeave(1, two) && !s.EditWeave(1, left, counter, dash) &&
              b.Weave.Cards[0].Move == WeaveMove.Weapon && b.WeaveArt.Cards[1].Move == WeaveMove.Refresh,
              "reject duplicate within or across bars atomically");
        Check(s.PurchaseTrait(1, 4, (int)WeaveMove.Sweep) && hero.Gold == 80 && loom.OwnedMove(WeaveMove.Sweep) == 2 &&
              before.OwnedMove(WeaveMove.Sweep) == 1 && s.EditWeave(1, two, right, dash) &&
              !s.EditWeave(1, two, counter, dash) && s.EditWeave(1, left, counter, dash), "buy, move and reuse a shared copy");

        var bleed = (WeaveCard[])left.Clone();
        bleed[2].Mod = WeaveMod.Blood;
        counter[1].Mod = WeaveMod.Blood;
        Check(!s.EditWeave(1, bleed, counter, dash) && s.PurchaseTrait(1, 5, (int)WeaveMod.Blood) &&
            hero.Gold == 55 && s.EditWeave(1, bleed, counter, dash) && b.Valid(), "buy extra modifier for perfect guard");
        counter[1].Mod = WeaveMod.Thunder;
        counter[1].Extra = WeaveMod.Blood;
        Check(WeaveLoom.UsedMod(new[] { bleed, counter, dash }, WeaveMod.Blood) == 2,
            "second modifier consumes one copy");
        hero.Gold = 0;
        Check(!s.PurchaseTrait(1, 4, (int)WeaveMove.Sweep) && loom.OwnedMove(WeaveMove.Sweep) == 2,
            "no free copy without gold");
        loom.Reach(b, 8);
        loom.Equip(b, 6, 2, 1);
        Check(loom.OwnedMove(WeaveMove.Sweep) == 2 && loom.OwnedMod(WeaveMod.Blood) == 2 &&
              loom.OwnedMove(WeaveMove.Spin) == 1 && b.Valid(), "stock survives progression and weapon changes");
        var restart = WeaveLoom.BeginJourney(b, 0);
        Check(restart.OwnedMod(WeaveMod.Blood) == 1 && restart.OwnedMove(WeaveMove.Sweep) == 1 &&
              restart.OwnedMove(WeaveMove.Spin) == 0, "fresh run has its own inventory");
        Console.WriteLine("PASS shared stock, host validation, purchases, progression, replacement and restart");
    }

    static void JourneyCombatChecks()
    {
        BladeSession Start()
        {
            var s = Create(0, 7, 0);
            WeaveLoom.BeginJourney(s.players[0].Forge, 0);
            return s;
        }
        int Casts(BladeSession s, WeaveMove move) =>
            s.CopyEvents().Count(c => c.Kind == "weave" && (WeaveMove)c.Value == move);

        // The green payload fits the white bar only after a fully charged release.
        foreach (int held in new[] { WeavePlan.ChargeTicks - 1, WeavePlan.ChargeTicks, WeavePlan.ChargeTicks + 12 })
        {
            var s = Start(); var f = s.players[0]; var b = f.Forge;
            var right = new[] { new WeaveCard(WeaveMove.Charge),
                new WeaveCard(WeaveMove.Thrust, WeaveLink.Charged, WeaveMod.Blood) };
            Check(s.EditWeave(1, b.Weave.Cards, right, b.WeaveStep.Cards), "journey charge plan");
            for (int t = 1; t <= held; t++) Tick(s, t, Press.Weapon);
            bool full = held >= WeavePlan.ChargeTicks;
            Check(f.ChargeSlot == 1 && (f.Charge == 1) == full, "charge held " + held);
            Tick(s, held + 1, 0);
            Check(f.ChargeSlot < 0 && Casts(s, WeaveMove.Charge) == 1, "release once");
            Tick(s, held + 2, 0);
            Check(Casts(s, WeaveMove.Thrust) == (full ? 1 : 0), "charged grade bonus " + held);
        }

        void Defend(bool dodge, int impact, bool replace)
        {
            var s = Start(); var f = s.players[0]; var b = f.Forge;
            var follow = (WeaveCard[])b.Bar(dodge ? 2 : 1).Cards.Clone();
            if (replace) follow[1].Move = WeaveMove.Thrust;
            Check(s.EditWeave(1, b.Weave.Cards, dodge ? b.WeaveArt.Cards : follow,
                dodge ? follow : b.WeaveStep.Cards), "journey defence plan");
            for (int t = 1; t <= impact; t++)
            {
                if (t == impact) s.ForgeTestShot();
                Tick(s, t, t == 1 ? (dodge ? Press.Dodge : Press.Weapon) : 0);
            }
            bool perfect = dodge || impact <= WeavePlan.PerfectTicks;
            bool refund = perfect && !replace;
            string label = $"journey dodge={dodge} impact={impact} replace={replace}";
            Check(s.CopyEvents().Any(c => c.Kind == (dodge ? "evade" : "parry")), label + " defended");
            Check(Casts(s, WeaveMove.Refresh) == (refund ? 1 : 0) &&
                (dodge ? f.Dodges == 2 : f.Cd[1] == 0) == refund, label + " refund");
            Tick(s, impact + 1, 0);
            Check(Casts(s, WeaveMove.Thrust) == (perfect && replace ? 1 : 0), label + " alternative");
        }
        foreach (bool replace in new[] { false, true })
        {
            Defend(true, 1, replace);
            Defend(false, WeavePlan.PerfectTicks, replace);
            Defend(false, WeavePlan.PerfectTicks + 1, replace);
        }
        Console.WriteLine("PASS journey charged release, parry and dodge refresh replacement");
    }

    static void LoomRoomChecks()
    {
        for (int style = 0; style < 5; ++style)
        {
            var plain = new ForgeBuild();
            var map = WeaveLoom.BeginJourney(plain, style);
            Check(plain.Valid() && plain.Weapon == 3 * style && map.IsStarter &&
                  plain.Card(0).Name == ForgeCatalog.Starter(style).Name &&
                  plain.Card(1).Name == "格挡" && plain.Card(2).Name == "闪避", "plain equipment " + style);
            Check(plain.Weave.Cards.Select(c => c.Move).SequenceEqual(new[] { WeaveMove.Weapon, WeaveMove.Weapon, WeaveMove.Sweep }) &&
                  plain.Weave.Cards.All(c => c.Link == WeaveLink.Input) &&
                  plain.WeaveArt.Cards.Length == 2 && plain.WeaveArt.Cards[0].Move == WeaveMove.Parry &&
                  plain.WeaveArt.Cards[1].Move == WeaveMove.Refresh && plain.WeaveArt.Cards[1].Link == WeaveLink.PerfectParry &&
                  plain.WeaveStep.Cards.Length == 2 && plain.WeaveStep.Cards[0].Move == WeaveMove.Native &&
                  plain.WeaveStep.Cards[1].Move == WeaveMove.Refresh && plain.WeaveStep.Cards[1].Link == WeaveLink.Perfect &&
                  plain.Traits.Count(i => i >= 0) == 1 && plain.Trait(3, 16 + style) && plain.Mods.All(i => i == -1), "starter kit");
            for (int bar = 0; bar < 4; ++bar)
            {
                Check(map.Size(bar) == 3 && map.OwnedCount(bar) == (bar == 3 ? 1 : 0), "starter size and inventory");
                for (int cell = 0; cell < map.Size(bar); cell++)
                    Check(map.Grade(bar, cell) == ((bar == 0 || bar == 3) && cell == 2 ? 1 : 0), "starter socket grade");
            }
            var run = new BladeSession(201 + style);
            Check(run.Join(1, Blades.Balanced, Skill.Greatsword, Skill.Waves, Skill.Bleed) &&
                  run.EquipForge(1, plain) && run.Begin(), "starter join");
            Check(!run.EditWeave(1, new[] { new WeaveCard(WeaveMove.Spin) }) &&
                  !run.EditWeave(1, new[] { new WeaveCard(WeaveMove.Charge) }),
                  "host rejects unreached abilities");
            var buyer = run.players[0];
            var inventory = buyer.Forge.Loom;
            Check(buyer.Gold == 100 && !run.PurchaseTrait(1, 0, 0) && run.PurchaseTrait(1, 0, 4) &&
                  !run.PurchaseTrait(1, 0, 4) && buyer.Gold == 75 && buyer.Forge.Trait(0, 4), "first purchase, no duplicates");
            Check(run.PurchaseTrait(1, 0, 5) && run.PurchaseTrait(1, 0, 6) && buyer.Gold == 10 &&
                  inventory.Stored(buyer.Forge, 0, 6) && !run.PurchaseTrait(1, 0, 8) && !inventory.AllowsTrait(0, 8) &&
                  !plain.Loom.AllowsTrait(0, 4), "full rack keeps purchase, low funds and snapshot isolation");
            Tick(run, 1, Press.Weapon);
            Check(run.players[0].Guard > 0 && run.players[0].PerfectGuardTicks > 0, "ordinary guard starts");
            var attack = new BladeSession(801 + style);
            Check(attack.Join(1, Blades.Balanced, Skill.Greatsword, Skill.Waves, Skill.Bleed) &&
                  attack.EquipForge(1, plain) && attack.Begin(), "starter basic join");
            foreach (var enemy in attack.enemies)
            {
                enemy.Pos = attack.players[0].Pos + new V(37, 0); enemy.Stun = 100; enemy.Hp = enemy.HpMax = 100000;
            }
            for (int i = 1; i < 300 && attack.players[0].Forge.Weave.Serial < 4; i++)
            {
                Tick(attack, i, Press.Attack);
                Check(!attack.CopyEvents().Any(e => e.Kind == "wave" || e.Kind == "nova" || e.Kind == "wall"), "no free weapon abilities");
            }
            Check(attack.players[0].Forge.Weave.Serial == 4 && attack.enemies.Any(e => e.Hp < e.HpMax), "basic damage " + style);
        }
        var guard = Create(0, 7, 0);
        var loadout = guard.players[0].Forge;
        WeaveLoom.BeginJourney(loadout, 0).Reach(loadout, 6);
        guard.players[0].Gold = 100;
        Check(guard.PurchaseTrait(1, 1, 3), "moon ring purchased");
        var traits = (int[])loadout.Traits.Clone();
        Check(!loadout.Loom.AllowsMove(1, WeaveMove.Native) &&
            guard.EditWeave(1, loadout.Weave.Cards, loadout.WeaveArt.Cards, loadout.WeaveStep.Cards, traits),
            "only one guard entry and a legal guard modifier");
        Tick(guard, 1, Press.Weapon);
        Check(guard.players[0].Guard > 0 && guard.CopyEvents().Any(c => c.Kind == "weaveFrost"), "guard activates moon ring");
        var s = new BladeSession(97);
        var setup = new ForgeBuild();
        WeaveLoom.BeginJourney(setup, 0);
        Check(s.Join(1, Blades.Balanced, Skill.Greatsword, Skill.Waves, Skill.Bleed) &&
              s.EquipForge(1, setup) && s.Begin(), "graded run");
        int tick = 0, drafts = 0;
        while (s.CurrentPhase != Phase.Won && tick < 9000)
        {
            var hero = s.players[0];
            if (s.CurrentPhase != Phase.Reward)
            {
                foreach (var e in s.enemies) e.Hp = 0;
                hero.Pos = Court.Shrine;
                Tick(s, ++tick, s.CurrentPhase == Phase.Cleared ? Press.Interact : 0);
                continue;
            }
            if (hero.Page != RewardPage.Skills) { Check(s.Skip(1, s.CurrentRoom), "shop skip"); continue; }
            int floor = s.CurrentRoom;
            var loom = hero.Forge.Loom;
            Check(++drafts < RoomPlan.LastRoom && hero.Forge.Deals.Length == 3 && hero.Forge.Valid() && loom.Stage == floor, "room draft " + floor);
            Check(loom.Allows(WeaveMove.Sweep) && loom.Allows(WeaveLink.Hit) && loom.Allows(WeaveMod.Blood) &&
                  loom.Allows(WeaveMod.Thunder) == (floor >= 4) && loom.Allows(WeaveLink.PerfectParry) && loom.Allows(WeaveLink.Perfect) &&
                  loom.Allows(WeaveMove.Spin) == (floor >= 6) && loom.Allows(WeaveMod.Triple) == (floor >= 8),
                  "progressive palettes " + floor);
            var choices = hero.Forge.Deals.Select(code => new LoomDeal(code)).ToArray();
            int index = 0;
            if (floor < 3) Check(choices.All(d => !d.IsWeapon), "early weapon drop");
            if (floor == 3) index = Array.FindIndex(choices, d => d.IsWeapon && d.Grade == 1);
            if (floor == 6) index = Array.FindIndex(choices, d => !d.IsWeapon && d.Perk == LoomPerk.Reverse);
            if (floor == 20) index = Array.FindIndex(choices, d => d.IsWeapon && d.Weapon / 3 == 1 && d.Grade == 4 && d.Variant == 2);
            if (floor == 17 || floor == 18) index = Array.FindIndex(choices, d => !d.IsWeapon && (d.Perk == LoomPerk.Blades || d.Perk == LoomPerk.Nova));
            Check(index >= 0 && !s.ForgePick(1, floor, index, 999), "guaranteed choice " + floor);
            Check(s.ForgePick(1, floor, index, choices[index].IsWeapon ? 0 : -1), "valid choice " + floor);
        }
        Check(drafts == RoomPlan.LastRoom - 1 && s.CurrentPhase == Phase.Won && s.players[0].Forge.Loom.Reverse, "journey victory");
        Console.WriteLine("PASS journey 5 plain weapons, attack, guard, unlock gates, 23 drafts, reverse, gold skills, legendary twins, shop, victory");
    }

    static void LoomCombatChecks()
    {
        // Two gold slots give deterministic headroom for the test. No attack
        // should gain quality from the amount of fury in this fixture.
        BladeSession Run(WeaveCard tail, float fury, bool mirror)
        {
            var trial = Create(6, 4, 0);
            var fighter = trial.players[0];
            var b = fighter.Forge;
            var body = new WeaveCard(WeaveMove.Sweep);
            Check(trial.EditWeave(1, new[] { body }), "prepare loom inputs");
            WeaveLoom.Begin(b);
            b.Loom.Equip(b, 6, 4, 2);
            b.Loom.Take(b, LoomPerk.Loop, -1);
            b.Loom.Take(b, LoomPerk.Nova, -1);
            if (mirror) b.Loom.Take(b, LoomPerk.EchoWorld, -1);
            Check(trial.EditWeave(1, new[] { body, tail }), "equip gold chain");
            fighter.Fury = fury;
            return trial;
        }

        var early = Create(1, 3);
        var hero = early.players[0];
        var loom = WeaveLoom.Begin(hero.Forge);
        Check(loom.Take(hero.Forge, LoomPerk.Reverse) && hero.Forge.Weave.Cursor == 1, "early reverse");
        hero.Fury = 0;
        // The first input starts wind-up. Wait for the actual contact frame.
        for (int i = 1; i <= 45 && hero.Forge.Weave.Serial == 0; ++i)
            Tick(early, i, i == 1 ? Press.Attack : 0);
        Check(hero.Forge.Weave.Fallback && hero.Forge.Weave.Cursor == 0 && hero.Fury >= 0 && early.CopyEvents().Any(cue => cue.Kind == "slash"),
            "failed reverse opener should still attack and advance without creating debt");
        Console.WriteLine("PASS loom early reverse fallback, opening costs, life and debt limits");

        var loop = Run(new WeaveCard(WeaveMove.Wave, WeaveLink.Loop), 65, true);
        int groups = 0, waves = 0, shots = 0;
        for (int i = 1; i <= 240; ++i)
        {
            Tick(loop, i, i == 1 ? Press.Attack : 0);
            foreach (var cue in loop.CopyEvents())
            {
                if (cue.Kind == "weave" && cue.Value == (int)WeaveMove.Sweep) groups++;
                if (cue.Kind == "weave" && cue.Value == (int)WeaveMove.Wave) waves++;
                if (cue.Kind == "wave") shots++;
            }
        }
        Check(groups == 3 && waves == 3 && shots == 6 && loop.players[0].Forge.Weave.Serial == 1,
            "mirror is visual/damage only and loops are finite without consuming extra inputs");
        Check(Math.Abs(loop.players[0].Fury - (65 + 5 + 20 - 3 * 5 - 2)) < .1f,
            "only the first attack gains fury and all loop replicas pay");

        var dry = Run(new WeaveCard(WeaveMove.Nova, WeaveLink.Hit), 0, false);
        int heads = 0, novas = 0;
        for (int i = 1; i <= 85; ++i)
        {
            Tick(dry, i, i == 1 ? Press.Attack : 0);
            foreach (var cue in dry.CopyEvents())
            {
                if (cue.Kind == "weave" && cue.Value == (int)WeaveMove.Sweep) heads++;
                if (cue.Kind == "weave" && cue.Value == (int)WeaveMove.Nova) novas++;
            }
        }
        Check(heads == 1 && novas == 0 && dry.players[0].Forge.Weave.Fallback && dry.players[0].Fury > 10,
            "a paid follow-up cannot cancel a free opener or spend missing fury");
        Console.WriteLine("PASS loom mirror, bounded replay, pay-as-triggered and dry follow-up");
    }


    internal static void Run()
    {
        LoomChecks();
        LoomCombatChecks();
        StockChecks();
        JourneyCombatChecks();
        LoomRoomChecks();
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
        Check(s.CurrentPhase == Phase.Won, "clear"); Console.WriteLine("24 rooms OK");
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
