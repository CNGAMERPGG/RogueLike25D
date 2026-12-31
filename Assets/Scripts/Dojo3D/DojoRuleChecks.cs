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

            var jump = new DojoSlot("cleave", 2).Add("slash", 3).Add("jump", 2).Add("fire");
            var air = jump.AirborneStrike();
            Check(!jump.IsPair && jump.Clip == "JH" && jump.rank == 3 && jump.JumpRank == 2 &&
                jump.Plan.Use("cleave").Reserve == 2 && air.Clip == "b1Slash3" &&
                air.Plan.Affixes.infusion.Mask == DojoElement.Fire && ReferenceEquals(air, jump.AirborneStrike()),
                "movement fallback and airborne pair recovery");
            var dash = jump.Add("dash", 4).AirborneStrike();
            Check(dash.Clip == "FH" && dash.DashRank == 4 && dash.Dominant == "slash",
                "only an unavailable jump is removed");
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
            Check(jump.id == "JD" && air.Clip == "FD" && air.Plan.Affixes.infusion.Mask == DojoElement.Fire
                && jump.MoveRow(2,0).id == "FD", "airborne fallback, movement priority and retained elements");
            var legacy = new DojoSlot("JD",3,2).WithProfile(rules);
            Check(legacy.id == "cleave" && legacy.Clip == "cleave3" && legacy.WithProfile(katana).id == "JD"
                && legacy.WithProfile(katana).motionRank == 2, "legacy fusion recompiled from both source rows");
            var bar = new DojoLoadout();
            bar.left[0] = slot;
            bar.left[1] = new DojoSlot("cleave", 2).Add("slash", 3);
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
                loaded.left[1].Clip == "b1Slash3" && loaded.left[1].Row(0).rank == 2,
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
            Reject(() => katana.ValidateClips(id => id != "iaiWide4"), "missing draw clip");
            Reject(() => katana.ValidateClips(id => id != "b4Thrust1"), "missing second pair clip");
            string first = @"{""id"":""b1"",""left"":""slash"",""right"":""cleave""}";
            string duplicate = @"{""id"":""b2"",""left"":""cleave"",""right"":""slash""}";
            DojoWeaponRules WithPairs(string pairs) =>
                DojoWeaponRules.FromJson(Fixture.Replace("\"recipes\":", "\"pairs\":[" + pairs + "],\"recipes\":"));
            Reject(() => WithPairs(first + "," + duplicate), "reversed duplicate pair");
            Reject(() => WithPairs(first.Replace("cleave", "guard")), "non-attack in a pair");
            Reject(() => WithPairs(first.Replace("cleave", "slash")), "single action as a pair");
            Reject(() => WithPairs(first.Replace("b1", "JD")), "movement id used as a pair");
            Reject(() => DojoTransitionRules.FromJson("{}"), "missing transition data");
            string terms = Resources.Load<TextAsset>("DojoRules/Terms").text;
            Reject(() => DojoTerms.Validate(terms.Replace("\"slash\"","\"reverse\"")), "duplicate term");
            Debug.Log("[DojoRules] OK reversible pairs, competing recipes, allocation, primary vs consumed, profile swaps, save, air, invalid data");
        }
    }
}
#endif
