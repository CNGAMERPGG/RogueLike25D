#if DEBUG || UNITY_EDITOR
using System;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    // Deliberately different from the live katana. No test data is registered
    // in Resources and this fixture never writes the player's bars.
    internal static class DojoRuleChecks
    {
        const string Fixture = @"{
            ""id"":""test"", ""transitions"":""DojoRules/KatanaTransitions"",
            ""elementOrder"":[""fire"",""frost"",""thunder"",""wind""], ""elementPolicy"":""dominant"",
            ""ranked"":[""cleave"",""slash"",""rise"",""reverse"",""thrust""], ""powerPerSpare"":0.1,
            ""waves"":[{""action"":""default"",""shape"":""Rise"",""size"":1.25}],
            ""recipes"":[
                {""id"":""few"",""needs"":[""rise"",""cleave""],""result"":""rise"",""priority"":99},
                {""id"":""inferior"",""needs"":[""cleave"",""cleave"",""thunder"",""thunder""],""result"":""cleave"",""priority"":2},
                {""id"":""burst"",""needs"":[""cleave"",""cleave"",""thunder"",""thunder""],""result"":""cleave"",
                 ""fixedRank"":2,""priority"":3,""grantWave"":1,""damageBonus"":0.25,""clip"":""cleave{rank}""},
                {""id"":""later"",""needs"":[""cleave"",""cleave"",""frost"",""frost""],""result"":""cleave"",""priority"":3}
            ]}";

        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("[DojoRules] " + message);
        }

        static void Reject(Action action, string message)
        {
            try { action(); }
            catch (ArgumentException) { return; }
            catch (InvalidOperationException) { return; }
            throw new InvalidOperationException("[DojoRules] accepted " + message);
        }

        static void CheckMotionClips()
        {
            var moves = new[] { ("jump", "J"), ("dash", "F") };
            var attacks = new[] { ("slash", "H"), ("reverse", "R"), ("rise", "U"), ("cleave", "D"), ("thrust", "P") };
            foreach (var (motion, prefix) in moves)
            foreach (var (attack, code) in attacks)
            for (int rank = 1; rank <= DojoSlot.MaxRank; rank++)
            for (int count = 1; count <= DojoSlot.MaxRank; count++)
            {
                string key = prefix + code;
                var slot = new DojoSlot(attack, rank).Add(motion, count);
                var compact = new DojoSlot(key, rank, count);
                Check(slot.id == key && slot.Clip == key + rank && slot.RankedMotion && !slot.IsPair &&
                    slot.First == motion && slot.Second == attack && slot.motionRank == count &&
                    slot.Plan.Use(motion).Skill == count && slot.Plan.Use(attack).Skill == rank &&
                    compact.Clip == slot.Clip && compact.motionRank == count && compact.RowCount == 2,
                    key + " attack rank and movement copies are independent");
            }
            foreach (string key in new[] { "jump", "dash", "JF", "JC", "FC" })
            {
                var slot = new DojoSlot(key, 4, 3);
                Check(slot.Clip == key && !slot.RankedMotion && !slot.IsPair, "unchanged movement " + key);
            }
        }

        static void CheckPairs(DojoWeaponRules katana)
        {
            var expected = new[]
            {
                ("b1", "slash", "cleave", DojoWave.Arc),
                ("b2", "reverse", "cleave", DojoWave.Arc),
                ("b3", "slash", "rise", DojoWave.Rise),
                ("b4", "reverse", "thrust", DojoWave.Thrust),
                ("b5", "thrust", "cleave", DojoWave.Ground)
            };
            foreach (var (id, left, right, shape) in expected)
            {
                Check(katana.WaveFor(id).shape == shape && DojoMotion.Main(id) == id, id + " wave and action key");
                for (int a = 1; a <= DojoSlot.MaxRank; a++)
                for (int b = 1; b <= DojoSlot.MaxRank; b++)
                {
                    var slot = new DojoSlot(left, a).Add(right, b);
                    var flipped = slot.MoveRow(1, 0);
                    string main = a >= b ? left : right;
                    int rank = Math.Max(a, b);
                    string clip = id + char.ToUpperInvariant(main[0]) + main.Substring(1) + rank;
                    Check(slot.IsPair && slot.HasStrike && !slot.Fused && slot.Plan.RecipeId == id &&
                        slot.id == id && slot.rank == rank && slot.Dominant == main && slot.Clip == clip &&
                        flipped.id == id && flipped.Dominant == main && flipped.Clip == clip,
                        clip + " ranked pair in either input order");

                    var flying = slot.Add("jump", b);
                    var sliding = flipped.Add("dash", a).MoveRow(2, 0);
                    Check(flying.IsPair && flying.Fused && flying.RankedMotion && flying.Second == main &&
                        flying.Clip == "J" + clip && flying.Plan.RecipeId == "jump-" + id && flying.JumpRank == b &&
                        sliding.IsPair && sliding.Fused && sliding.RankedMotion && sliding.Second == main &&
                        sliding.Clip == "F" + clip && sliding.Plan.RecipeId == "dash-" + id && sliding.DashRank == a &&
                        flying.Plan.Use(main).Skill == rank && sliding.Plan.Use(main == left ? right : left).Skill == 1,
                        clip + " movement preserves paired attack and independent ranks");
                }
            }

            // A later valid combination cannot steal the first strike.
            var conflict = new DojoSlot("slash").Add("reverse", 6).Add("thrust", 6);
            Check(!conflict.IsPair && conflict.Clip == "slash1" && conflict.Plan.Use("reverse").Reserve == 6 &&
                conflict.MoveRow(1, 0).Clip == "b4Reverse6", "conflicting rows are retained until reordered");
            var mixed = new DojoSlot("slash", 3).Add("reverse").Add("cleave", 2).Add("rise", 6)
                .Add("wave").Add("fire", 2);
            Check(mixed.Clip == "b1Slash3" && mixed.MoveRow(3, 1).Clip == "b3Rise6" &&
                mixed.Plan.Use("slash").Skill == 3 && mixed.Plan.Use("cleave").Skill == 1 &&
                mixed.Plan.Use("cleave").Reserve == 1 && mixed.Plan.Use("rise").Reserve == 6 &&
                mixed.Plan.Use("reverse").Reserve == 1 && mixed.Plan.Affixes.wave == 1 &&
                mixed.Plan.Primary == DojoElement.Fire && mixed.Plan.Affixes.PowerScale == 1,
                "first compatible partner, unused copies, element and wave");

            var jump = mixed.Add("jump", 2).Add("expand", 3).Add("poise").Add("pull", 2)
                .Add("delay", 3).Add("multi", 4).Add("sunder", 5).Add("thunder", 3);
            var air = jump.AirborneStrike();
            var mods = jump.Plan.Affixes;
            Check(jump.id == "JH" && jump.Clip == "Jb1Slash3" && jump.Plan.Use("cleave").Reserve == 1 &&
                jump.Plan.Use("rise").Reserve == 6 && air.Clip == mixed.Clip &&
                air.Plan.Affixes.infusion.Mask == (DojoElement.Fire | DojoElement.Thunder) &&
                mods.wave == 1 && mods.infusion.Expansion == 3 && mods.poise == 1 && mods.pull == 2 &&
                mods.delay == 3 && mods.multi == 4 && mods.sunder == 5 && ReferenceEquals(air, jump.AirborneStrike()),
                "pair movement and airborne recovery retain affixes and unused rows");
            var both = jump.Add("dash", 4);
            var dash = both.AirborneStrike();
            Check(both.Clip == jump.Clip && both.Plan.Use("dash").Reserve == 4 &&
                both.MoveRow(both.RowCount - 1, 0).Clip == dash.Clip &&
                dash.Clip == "Fb1Slash3" && dash.DashRank == 4 && dash.Dominant == "slash" &&
                dash.Plan.Affixes.infusion.At(0) == DojoElement.Fire && dash.Plan.Affixes.infusion.RankAt(1) == 3,
                "first movement wins, airborne only removes jump");
        }

        // Alternate bindings use the same cat and clips; never register test gear or save bars.
        static void CheckEquipment(MoonDojo dojo,DojoWeaponRules original)
        {
            const string testKit=@"{
                ""rig"":{""model"":""Dojo3D/Soot"",""name"":""test rig"",""edge"":""Blade_Edge"",
                    ""packs"":[""Dojo3D/SootMobility""],""shader"":""Moonwell/Dojo3D/Cat"",
                    ""tip"":{""x"":0,""y"":2,""z"":0}},
                ""attacks"":[{""key"":""default"",""fan"":[90]},
                    {""key"":""reverse"",""upper"":true,""fan"":[40],""fx"":""rise"",""reach"":3.5},
                    {""key"":""reverse2"",""fan"":[12],""lane"":""thrust"",""travel"":1.5,""damage"":1.25}]}";
            string custom=Fixture.Replace("\"ranked\":",@"
                ""clips"":[{""action"":""slash"",""clip"":""reverse{rank}""}],
                ""pairs"":[{""id"":""crossCut"",""left"":""rise"",""right"":""slash"",""template"":""{action}{rank}""}],
                ""ranked"":");
            DojoWeaponRules Resolve(string kit) => DojoWeaponRules.FromJson(custom,DojoWeaponKit.FromJson(kit));
            var rules=Resolve(testKit);
            var actor=dojo.Model;
            var initial=dojo.Loadout.left[0];
            var location=dojo.Position;
            Reject(()=>dojo.BindWeapon(Resolve(testKit.Replace("Blade_Edge","missing_socket"))),"missing socket");
            Reject(()=>dojo.BindWeapon(Resolve(testKit.Replace("Dojo3D/SootMobility","Dojo3D/Soot"))),"duplicate pack");
            Reject(()=>dojo.BindWeapon(Resolve(testKit.Replace("[12]","[12,16]"))),"bad fan ranks");
            Reject(()=>dojo.BindWeapon(DojoWeaponRules.FromJson(custom.Replace("reverse{rank}","missing{rank}"))),"clip rollback");
            Reject(()=>dojo.BindWeapon(DojoWeaponRules.FromJson(custom.Replace("reverse{rank}","idle"))),"idle as strike");
            Reject(()=>dojo.BindWeapon(Resolve(testKit.Replace("reverse2","typo"))),"unknown strike override");
            Check(dojo.Model==actor && actor.Body.gameObject.activeSelf && dojo.Loadout.Profile==original &&
                dojo.Loadout.left[0]==initial,"invalid equipment cannot replace actor or bars");
            DojoStrike strike;
            try
            {
                dojo.BindWeapon(rules);
                var model=dojo.Model;
                Check(model!=actor && !actor.Body.gameObject.activeSelf && dojo.Position==location &&
                    model.Rig.tip.y==2 && model.Contains("FR6"),"bind model, socket and extra animations together");
                var slot=new DojoSlot("slash").WithProfile(rules);
                var pair=slot.Add("rise",3);
                Check(slot.Clip=="reverse1" && pair.IsPair && pair.Plan.Pair.id=="crossCut" && pair.Clip=="rise3",
                    "action and dual strike template");
                strike=new DojoStrike(model[slot.Clip],1,0,100,location,location,Vector3.forward,DojoAffixes.Read(slot));
                Check(strike.Upper && strike.FanAngle==40 && strike.attack.FX=="rise" &&
                    strike.InArc(location+Vector3.forward*3) && !strike.InArc(location+Vector3.right*2),
                    "configured hit geometry and FX");
                var special=rules.Kit.For(model["reverse2"]);
                Check(special.lane=="thrust" && special.Damage==1.25f && special.Travel==1.5f,
                    "clip binding overrides family");
            }
            finally { dojo.EquipWeapon(null); }
            Check(strike.FanAngle==40 && dojo.Loadout.Profile==original && dojo.Position==location &&
                dojo.Model.Rig.tip.y!=2 && dojo.Model.Contains("Jb4Thrust6"),"restore and retain old strike snapshot");
            Debug.Log("[DojoRules] OK weapon kit: model, overrides, geometry, snapshots, invalid swap rollback");
        }

        public static void Run(MoonDojo dojo)
        {
            var katana = DojoWeaponRules.Default;
            var asset = new TextAsset(Fixture);
            DojoWeaponRules rules;
            try
            {
                dojo.EquipWeapon(asset);
                rules = dojo.Loadout.Profile;
                Check(rules.Id == "test" && dojo.Loadout.space[0].Profile == rules, "scene weapon binding");
            }
            finally
            {
                dojo.EquipWeapon(null);
                UnityEngine.Object.Destroy(asset);
            }
            Check(dojo.Loadout.Profile == katana, "scene restores default profile");
            CheckEquipment(dojo,katana);
            CheckMotionClips();
            CheckPairs(katana);
            var slot = new DojoSlot("rise").Add("cleave",3).Add("thunder",2).Add("frost",2).Add("expand");
            var source = slot.Plan;
            Check(source.Id == "rise" && source.Use("cleave").Reserve == 3 && !source.Enabled("cleave")
                && source.Affixes.infusion.Count == 2 && source.Affixes.infusion.At(0) == DojoElement.Thunder
                && source.Affixes.PowerScale == 1, "live katana keeps first strike, inactive copies and ordered reactions");
            var switched = slot.WithProfile(rules);
            var plan = switched.Plan;
            Check(plan.RecipeId == "burst" && switched.Clip == "cleave2" && switched.rank == 2
                && switched.MoveRow(3,0).Plan.RecipeId == "burst", "specificity, priority and stable ties");
            Check(plan.Use("cleave").Skill == 2 && plan.Use("cleave").Power == 1 && plan.Use("rise").Power == 1
                && plan.Use("thunder").Skill == 2 && plan.Use("frost").Effect == 2
                && plan.Affixes.wave == 1 && plan.Affixes.infusion.Expansion == 1
                && Mathf.Approximately(plan.Affixes.PowerScale,1.45f), "skill, effect, spare power and recipe bonus");
            Check(plan.Primary == DojoElement.Frost && plan.PrimaryRank == 2 && plan.Affixes.infusion.Count == 1
                && plan.Affixes.infusion.Mask == DojoElement.Frost, "primary can differ from recipe");
            var dominant = switched.Add("thunder").Plan;
            Check(dominant.Primary == DojoElement.Thunder && dominant.PrimaryRank == 3
                && dominant.Affixes.infusion.RankAt(0) == 3 && dominant.Use("frost").Reserve == 2
                && dominant.Use("thunder").Effect == 1, "spent elements count for primary and copies are conserved");
            Check(ReferenceEquals(plan, switched.Plan) && switched.Reduce(2).Plan.RecipeId == "later"
                && ReferenceEquals(source, slot.Plan), "editing creates a new plan only for the affected slot");
            var jump = new DojoSlot("jump",2).Add("cleave",3).Add("dash").Add("fire");
            var air = jump.AirborneStrike();
            Check(jump.id == "JD" && jump.Clip == "JD3" && air.Clip == "FD3" && air.Plan.Affixes.infusion.Mask == DojoElement.Fire
                && jump.MoveRow(2,0).id == "FD", "airborne fallback, movement priority and retained elements");
            var legacy = new DojoSlot("JD",3,2).WithProfile(rules);
            Check(legacy.id == "cleave" && legacy.Clip == "cleave3" && legacy.WithProfile(katana).id == "JD"
                && legacy.WithProfile(katana).motionRank == 2, "legacy fusion recompiled from both source rows");
            var bar = new DojoLoadout();
            bar.left[0] = slot;
            bar.left[1] = new DojoSlot("cleave", 2).Add("slash", 3);
            bar.left[2] = new DojoSlot("FR", 6, 2);
            bar.left[3] = bar.left[1].Add("jump", 4);
            bar.Equip(rules);
            Check(bar.left[1].Clip == "cleave2" && !bar.left[1].IsPair, "pairs belong to their weapon");
            for (int i=0; i<4; i++)
                foreach (var entry in bar.Bar(i))
                    Check(entry.Profile == rules, "all inputs rebound");
            string save = JsonUtility.ToJson(bar);
            var missing = DojoLoadout.Read(save.Replace("\"expand\"","\"retired\""), false, null);
            Check(missing != null && missing.left[0].Row(4).id == "retired" && missing.left[0].Plan.Use("retired").Reserve == 1
                && missing.right[0].id == "charge", "unavailable custom term cannot erase a bar");
            var loaded = DojoLoadout.Read(save, false, null);
            Check(loaded != null && loaded.left[0].id == "rise" && loaded.left[0].Row(1).rank == 3 &&
                loaded.left[1].Clip == "b1Slash3" && loaded.left[1].Row(0).rank == 2 &&
                loaded.left[2].Clip == "FR6" && loaded.left[2].DashRank == 2 &&
                loaded.left[3].Clip == "Jb1Slash3" && loaded.left[3].JumpRank == 4,
                "saved rows win over the previous weapon projection");
            loaded.Equip(rules);
            Check(loaded.left[0].Plan.RecipeId == "burst", "rebind saved input");
            bar.Equip(katana);
            Check(bar.left[0].id == "rise" && bar.left[1].Clip == "b1Slash3" && bar.left[0].Plan.Affixes.infusion.Count == 2
                && plan.Affixes.profile.WaveFor("cleave").shape == DojoWave.Rise
                && katana.WaveFor("cleave").shape == DojoWave.Ground, "weapon swaps preserve launched payloads");

            var t = katana.Transitions;
            Check(t.DrawClip("reverse",1) == "iaiWide1" && t.DrawClip("slash",1) == null
                && Mathf.Approximately(t.DrawDamage(6),1.6f)
                && Mathf.Approximately(t.ChargeDuration("slash",1,1,.5f),.252f)
                && Mathf.Approximately(DojoChain.Lead("slash","reverse",1,t),.32f), "draw, charge and link tuning");

            Reject(() => DojoWeaponRules.FromJson(Fixture.Replace("burst","few")), "duplicate recipe");
            Reject(() => DojoWeaponRules.FromJson(Fixture.Replace("thunder","not-a-term")), "unknown element");
            Reject(() => DojoWeaponRules.FromJson(Fixture.Replace("dominant","typo")), "invalid element policy");
            Reject(() => DojoWeaponRules.FromJson(Fixture.Replace("cleave","not-a-move")), "unknown action");
            Reject(() => DojoWeaponRules.FromJson(Fixture.Replace("99","100")), "priority over 99");
            Reject(() => DojoWeaponRules.FromJson(Fixture.Replace("default","bad-key")), "unknown wave action");
            DojoWeaponRules WithWave(string rows) => DojoWeaponRules.FromJson(
                Fixture.Replace("\"waves\":", "\"waveRoutes\":["+rows+"],\"waves\":"));
            const string wave = @"{""action"":""slash"",""motion"":""jump"",""route"":""J1""}";
            Reject(() => WithWave(wave.Replace("J1","J7")), "unknown blade path");
            Reject(() => WithWave(wave.Replace("jump","charge")), "invalid blade locomotion");
            Reject(() => WithWave(wave+","+wave.Replace("J1","J4")), "ambiguous blade path");
            Check(WithWave(wave).RouteFor("slash",null)==DojoWaveRoute.Generic, "aerial binding leaves ground slash alone");
            Reject(() => katana.ValidateClips(id => id != "iaiWide4"), "missing draw clip");
            Reject(() => katana.ValidateClips(id => id != "b4Thrust1"), "missing second pair clip");
            Reject(() => katana.ValidateClips(id => id != "FR6"), "missing ranked movement clip");
            Reject(() => katana.ValidateClips(id => id != "Jb4Thrust6"), "missing moving pair clip");
            string first = @"{""id"":""b1"",""left"":""slash"",""right"":""cleave""}";
            string duplicate = @"{""id"":""b2"",""left"":""cleave"",""right"":""slash""}";
            DojoWeaponRules WithPairs(string pairs) =>
                DojoWeaponRules.FromJson(Fixture.Replace("\"recipes\":", "\"pairs\":[" + pairs + "],\"recipes\":"));
            string unranked = Fixture.Replace("\"recipes\":[", "\"pairs\":[" + first + "],\"recipes\":[" +
                @"{""id"":""jump-slash"",""needs"":[""jump"",""slash""],""result"":""JH""},");
            var oldRules = DojoWeaponRules.FromJson(unranked);
            oldRules.ValidateClips(id => !id.StartsWith("Jb", StringComparison.Ordinal));
            var fallback = bar.left[3].WithProfile(oldRules);
            Check(fallback.Clip == "JH" && !fallback.RankedMotion && !fallback.IsPair &&
                fallback.Plan.Use("cleave").Power == 2 && fallback.WithProfile(katana).Clip == "Jb1Slash3",
                "old profiles opt out of moving pairs and keep the source rows");
            Reject(() => DojoWeaponRules.FromJson(unranked.Replace("\"JH\"", "\"JH\",\"pairClip\":\"J{rank}\"")),
                "moving pair template without pair token");
            Reject(() => WithPairs(first + "," + duplicate), "reversed duplicate pair");
            Reject(() => WithPairs(first.Replace("cleave", "guard")), "non-attack in a pair");
            Reject(() => WithPairs(first.Replace("cleave", "slash")), "single action as a pair");
            Reject(() => WithPairs(first.Replace("b1", "JD")), "movement id used as a pair");
            Reject(() => DojoTransitionRules.FromJson("{}"), "missing transition data");
            string terms = Resources.Load<TextAsset>("DojoRules/Terms").text;
            Reject(() => DojoTerms.Validate(terms.Replace("\"slash\"","\"reverse\"")), "duplicate term");
            Debug.Log("[DojoRules] OK ranked movement, reversible pairs, competing recipes, allocation, primary vs consumed, profile swaps, save, air, invalid data");
        }
    }
}
#endif
