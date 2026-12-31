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
                {""id"":""few"",""needs"":[""slash"",""cleave""],""result"":""slash"",""priority"":99},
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
            var slot = new DojoSlot("slash").Add("cleave",3).Add("thunder",2).Add("frost",2).Add("expand");
            var source = slot.Plan;
            Check(source.Id == "slash" && source.Use("cleave").Reserve == 3 && !source.Enabled("cleave")
                && source.Affixes.infusion.Count == 2 && source.Affixes.infusion.At(0) == DojoElement.Thunder
                && source.Affixes.PowerScale == 1, "live katana keeps first strike, inactive copies and ordered reactions");
            var switched = slot.WithProfile(rules);
            var plan = switched.Plan;
            Check(plan.RecipeId == "burst" && switched.Clip == "cleave2" && switched.rank == 2
                && switched.MoveRow(3,0).Plan.RecipeId == "burst", "specificity, priority and stable ties");
            Check(plan.Use("cleave").Skill == 2 && plan.Use("cleave").Power == 1 && plan.Use("slash").Power == 1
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
            Check(jump.id == "JD" && air.Clip == "cleave3" && air.Plan.Affixes.infusion.Mask == DojoElement.Fire
                && jump.MoveRow(2,0).id == "FD", "airborne fallback, movement priority and retained elements");
            var legacy = new DojoSlot("JD",3,2).WithProfile(rules);
            Check(legacy.id == "cleave" && legacy.Clip == "cleave3" && legacy.WithProfile(katana).id == "JD"
                && legacy.WithProfile(katana).motionRank == 2, "legacy fusion recompiled from both source rows");
            var bar = new DojoLoadout();
            bar.left[0] = slot;
            bar.Equip(rules);
            for (int i=0; i<4; i++)
                foreach (var entry in bar.Bar(i))
                    Check(entry.Profile == rules, "all inputs rebound");
            string save = JsonUtility.ToJson(bar);
            var missing = DojoLoadout.Read(save.Replace("\"expand\"","\"retired\""), false, null);
            Check(missing != null && missing.left[0].Row(4).id == "retired" && missing.left[0].Plan.Use("retired").Reserve == 1
                && missing.right[0].id == "charge", "unavailable custom term cannot erase a bar");
            var loaded = DojoLoadout.Read(save, false, null);
            Check(loaded != null && loaded.left[0].id == "slash" && loaded.left[0].Row(1).rank == 3,
                "saved rows win over the previous weapon projection");
            loaded.Equip(rules);
            Check(loaded.left[0].Plan.RecipeId == "burst", "rebind saved input");
            bar.Equip(katana);
            Check(bar.left[0].id == "slash" && bar.left[0].Plan.Affixes.infusion.Count == 2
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
            Reject(() => DojoTransitionRules.FromJson("{}"), "missing transition data");
            string terms = Resources.Load<TextAsset>("DojoRules/Terms").text;
            Reject(() => DojoTerms.Validate(terms.Replace("\"slash\"","\"reverse\"")), "duplicate term");
            Debug.Log("[DojoRules] OK competing recipes, allocation, primary vs consumed, profile swaps, save, air, invalid data");
        }
    }
}
#endif
