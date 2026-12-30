using System;
using System.Collections;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    public sealed partial class MoonwellGame
    {
        IEnumerator ForgeValidation()
        {
            var stages = CheckJourneyAndForge();
            while (true)
            {
                bool more;
                try { more = stages.MoveNext(); }
                catch (Exception error)
                {
                    Debug.Log("[JOURNEY] FAIL " + error);
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.Exit(8);
#else
                    Application.Quit(8);
#endif
                    throw;
                }
                if (!more) yield break;
                yield return stages.Current;
            }
        }

        IEnumerator CheckJourneyAndForge()
        {
            ManualClock = true;
            yield return null;
            var dojo = CheckDojo();
            while (dojo.MoveNext()) yield return dojo.Current;
            var full = MoonwellView.DisplaySize(true, 1280, 720, 2560, 1440);
            var window = MoonwellView.DisplaySize(false, 1440, 810, 1920, 1080);
            var small = MoonwellView.DisplaySize(false, 1920, 1080, 1366, 768);
            if (full != new Vector2Int(2560, 1440) || window != new Vector2Int(1440, 810) ||
                small.x >= 1366 || small.y >= 768 || Mathf.Abs(small.x * 9 - small.y * 16) > 16)
                throw new InvalidOperationException("Display mode selection");
            Debug.Log("[DISPLAY] PASS native fullscreen and window fit");
            string Category(LoomPerk p) => MoonwellView.RewardCategory(new LoomDeal((int)p));
            if (Category(LoomPerk.Blades) != "技能" || Category(LoomPerk.Split) != "技能" ||
                Category(LoomPerk.Kill) != "技能" || Category(LoomPerk.Reverse) != "被动" ||
                Category(LoomPerk.Training) != "被动" || Category(LoomPerk.Polish) != "编织" ||
                MoonwellView.RewardCategory(new LoomDeal(LoomDeal.RollWeapon(3, 4, 2))) != "装备")
                throw new InvalidOperationException("Incorrect upgrade category");
            Debug.Log("[REWARDS] PASS skill, equipment, passive and slot upgrade categories");
            if (!Ready || Mode != Phase.Setup || view.choosingWeapon || view.FreePoints != Blades.Budget)
                throw new InvalidOperationException("Allocation must precede the first room");
            view.AdvanceSetup();
            if (view.choosingWeapon) throw new InvalidOperationException("Unspent points accepted");
            for (int preset = 2; preset >= 0; preset--)
            {
                view.ApplyPreset(preset);
                if (view.FreePoints != 0) throw new InvalidOperationException("Invalid preset");
            }
            view.AdvanceSetup();
            yield return null;
            if (!view.choosingWeapon || State != null) throw new InvalidOperationException("Missing starter picker");
            CancelSetup();
            if (view.choosingWeapon || view.FreePoints != 0) throw new InvalidOperationException("Lost allocation");
            view.AdvanceSetup();
            for (int style = 0; style < 5; ++style)
            {
                view.starterStyle = style;
                view.AdvanceSetup();
                yield return null;
                if (!view.preBattle || !view.rulesOpen || State?.Tick != 0 || Self.Forge.Family != style ||
                    !Self.Forge.Loom.IsStarter || Self.Forge.WeaveArt.Cards[0].Move != WeaveMove.Parry ||
                    Self.Gold != 100 || Self.Forge.Weave.Cards.Length != 3 || Self.Forge.Weave.Cards[2].Move != WeaveMove.Sweep ||
                    Self.Forge.WeaveStep.Cards[0].Move != WeaveMove.Native || !Self.Forge.Trait(3, WeaveLoom.WeaponTrait(style)))
                    throw new InvalidOperationException("Starter bar mismatch " + style);
                for (int i = 0; i < WeavePlan.Moves.Length; i++)
                    if ((view.PaletteCell(false, i).width > 0) != (i == (int)WeaveMove.Weapon || i == (int)WeaveMove.Thrust))
                        throw new InvalidOperationException("Starter attack palette " + i);
                if (view.TraitCell(0, 0).width > 0 || view.PaletteCell(true, (int)WeaveMod.Blood).width <= 0 ||
                    view.PaletteCell(true, (int)WeaveMod.Thunder).width > 0)
                    throw new InvalidOperationException("Incorrect initial modifiers");
                if (style == 1)
                {
                    var stock = view.draft;
                    if (stock.Available(WeaveMove.Sweep) != 0 || stock.Available(WeaveMove.Weapon) != int.MaxValue ||
                        stock.Available(WeaveMove.Refresh) != 0 || stock.Available(WeaveMod.Blood) != 1)
                        throw new InvalidOperationException("Incorrect remaining counts");
                    var attack = view.PaletteCell(false, (int)WeaveMove.Weapon);
                    var thrust = view.PaletteCell(false, (int)WeaveMove.Thrust);
                    if (Mathf.Abs(thrust.xMin - attack.xMax - 6) > .1f) throw new InvalidOperationException("Uncompacted row");
                    Click(thrust);
                    if (view.PaletteCell(false, (int)WeaveMove.Thrust).width > 0 || view.TakeWeave(thrust.center) ||
                        view.PaletteCell(false, (int)WeaveMove.Weapon).width <= 0)
                        throw new InvalidOperationException("Stale action hit target or no fallback");
                    stock.Undo();
                    stock.Place(0, 0, WeaveMove.Sweep);
                    if (stock.Bars[0][0].Move != WeaveMove.Weapon || stock.Warning == null)
                        throw new InvalidOperationException("Empty stack accepted");
                    stock.Place(0, 2, WeaveMove.Weapon);
                    if (stock.Available(WeaveMove.Sweep) != 1 || view.PaletteCell(false, (int)WeaveMove.Sweep).width <= 0)
                        throw new InvalidOperationException("Return to stock");
                    stock.Undo();
                    if (stock.Available(WeaveMove.Sweep) != 0 || view.PaletteCell(false, (int)WeaveMove.Sweep).width > 0)
                        throw new InvalidOperationException("Stock undo");
                    view.OpenTraitShop(WeaveLoom.MoveShelf);
                    if (!view.BuyOffer((int)WeaveMove.Sweep) || stock.Available(WeaveMove.Sweep) != 1)
                        throw new InvalidOperationException("Stack purchase");
                    view.CloseTraitShop();
                    Click(view.WeaveCell(0, 0));
                    Click(view.PaletteCell(false, (int)WeaveMove.Sweep));
                    if (view.PaletteCell(false, (int)WeaveMove.Sweep).width > 0) throw new InvalidOperationException("Visible spent copy");
                    if (stock.Available(WeaveMove.Sweep) != 0 || stock.Bars[0][0].Move != WeaveMove.Sweep)
                        throw new InvalidOperationException("Cannot equip purchased copy");
                    Tab(3);
                    int gift = WeaveLoom.WeaponTrait(style);
                    if (view.TraitOption(gift).width > 0 || view.TraitCell(3, 0).width <= 0)
                        throw new InvalidOperationException("Equipped gift must only be in its socket");
                    stock.EquipTrait(3, 0, -1);
                    Click(view.TraitOption(gift));
                    if (stock.TraitAt(3, 0) != gift || view.TraitOption(gift).width > 0)
                        throw new InvalidOperationException("Gift must leave picker on equip");
                    Debug.Log("[STOCK] PASS hide depleted candidates, compact hits, undo, shop and re-equip");
                }
                if (style == 0)
                {
                    var opening = view.draft;
                    Click(view.WeaveCell(0, 2));
                    Click(view.PaletteCell(true, (int)WeaveMod.Blood));
                    if (opening.Selected.Mod != WeaveMod.Blood || view.PaletteCell(true, (int)WeaveMod.Blood).width > 0)
                        throw new InvalidOperationException("Depleted modifier");
                    Click(view.PaletteCell(true, (int)WeaveMod.None));
                    Click(view.PaletteCell(true, (int)WeaveMod.Blood));
                    if (opening.Selected.Mod != WeaveMod.Blood) throw new InvalidOperationException("Opening finisher");
                    view.OpenTraitShop(0);
                    for (int product = 0; product < 3; product++)
                    {
                        yield return null;
                        // A batch Editor without a Game view does not send IMGUI Repaint.
                        // Exercise the same purchase handler directly only when no controls were painted.
                        bool bought = Application.isBatchMode && view.buttons.Count == 0
                            ? view.BuyOffer(4 + product)
                            : view.Click(view.BuyArea(product).center, PlayPick);
                        if (!bought) throw new InvalidOperationException("Shop offer " + product);
                    }
                    view.CloseTraitShop();
                    if (Self.Gold != 10 || State.Tick != 0 || opening.Selected.Mod != WeaveMod.Blood ||
                        opening.TraitAt(0, 0) != 4 || opening.TraitAt(0, 1) != 5 || !opening.OffersTrait(0, 6))
                        throw new InvalidOperationException("Purchase, auto-equip or draft retention");
                    Click(view.TraitCell(0, 0));
                    var spare = view.TraitOption(6);
                    if (view.TraitOption(4).width > 0 || view.TraitOption(5).width > 0)
                        throw new InvalidOperationException("Equipped exclusive still visible");
                    Click(spare);
                    if (view.TraitOption(6).width > 0 || view.TraitOption(4) != spare || opening.TraitAt(0, 0) != 6) throw new InvalidOperationException("Replace stocked trait");
                    Tab(1);
                    if (view.PaletteCell(false, (int)WeaveMove.Refresh).width > 0 ||
                        view.PaletteCell(false, (int)WeaveMove.Parry).width > 0 || opening.RefreshSlot < 0)
                        throw new InvalidOperationException("Hide used guard and refund without losing socket actions");
                    Click(view.PaletteCell(false, (int)WeaveMove.Charge));
                    if (opening.Cards[0].Move != WeaveMove.Charge || opening.Cards[1].Link != WeaveLink.Charged)
                        throw new InvalidOperationException("Charged follow-up");
                    Click(view.PaletteCell(false, (int)WeaveMove.Parry));
                    Click(view.PaletteCell(false, (int)WeaveMove.Refresh));
                    if (opening.Cards[1].Move != WeaveMove.Refresh || opening.Cards[1].Link != WeaveLink.PerfectParry)
                        throw new InvalidOperationException("Restore parry refresh");
                    Tab(2);
                    Click(view.WeaveCell(2, 1));
                    Click(view.PaletteCell(false, (int)WeaveMove.Thrust));
                    if (opening.Cards[1].Move != WeaveMove.Thrust || opening.Cards[1].Link != WeaveLink.Perfect)
                        throw new InvalidOperationException("Perfect dodge substitution");
                    Tab(3);
                    if (view.TraitCell(3, 0).width <= 0) throw new InvalidOperationException("Hidden weapon gift");
                    yield return null;
                }
                if (style != 4) CancelSetup();
            }
            Click(view.WeaveCell(0, 2));
            Click(view.PaletteCell(false, (int)WeaveMove.Thrust));
            view.OpenTraitShop(2);
            if (!view.BuyOffer(0) || view.BuyOffer(0)) throw new InvalidOperationException("Dodge shop transaction");
            view.CloseTraitShop();
            ToggleRules(false);
            if (view.rulesOpen || view.preBattle || Self.Gold != 75 || !Self.Forge.Trait(2, 0) ||
                Self.Forge.Weave.Cards[2].Move != WeaveMove.Thrust)
                throw new InvalidOperationException("Starter apply");
            Advance(new Command { Player = 1, Tick = 1, Aim = new V(1, 0), Buttons = Press.Weapon });
            if (Self.Guard <= 0) throw new InvalidOperationException("Basic right guard");
            yield return null;
            // Exercise early and advanced palettes on the detached client frame.
            foreach (int floor in new[] { 2, 3, 5, 8, 18 })
            {
                var build = Self.Forge;
                build.Loom.Reach(build, floor);
                view.BeginRules(build);
                var draft = view.draft;
                if ((view.PaletteCell(false, (int)WeaveMove.Spin).width > 0) != (floor >= 6) ||
                    view.PaletteCell(true, (int)WeaveMod.Blood).width <= 0 ||
                    view.PaletteCell(false, (int)WeaveMove.Nova).width > 0)
                    throw new InvalidOperationException("Incorrect palette at room " + floor);
                Tab(1);
                if (view.PaletteCell(false, (int)WeaveMove.Native).width > 0 ||
                    view.TraitCell(1, 0).width > 0 || !draft.CanAddCounter)
                    throw new InvalidOperationException("Incorrect guard unlock at room " + floor);
                yield return null;
                Tab(3);
                yield return null;
            }
            ResetBuild();
            Debug.Log("[JOURNEY] PASS editable opening, shop, auto-equip, overflow, charge and conditional refresh");
            Debug.Log("[JOURNEY] PASS progressive tabs at 2, 3, 5, 8 and 18");
            Debug.Log("[JOURNEY] PASS points, return, 5 starting weapons, hidden controls, pre-battle and basic guard");

            var padTests = PadChecks();
            while (padTests.MoveNext()) yield return padTests.Current;

            // Independent catalogue fixture for the complete set of advanced editing interactions.
            view.journey = false;
            view.saved = new WeaveDraft();
            view.setupBuild = new ForgeBuild { Art = 3 };
            StartTrial();
            ToggleRules(true);
            yield return null;
            if (!Ready || Self?.Forge?.Weapon != 1) throw new InvalidOperationException("Missing Moonwell build");
            if (!view.rulesOpen || Self.Forge.WeaveStep == null || Self.Forge.WeaveArt == null)
                throw new InvalidOperationException("Missing three-bar board");

            // Exercise the editor's own hit regions and drag handlers without physical input.
            void Drag(Rect from, Rect to)
            {
                if (!view.TakeWeave(from.center)) throw new InvalidOperationException("No drag source");
                view.TrackWeave(to.center);
                view.ReleaseWeave(to.center);
            }
            var d = view.draft;
            void Click(Rect r) => Drag(r, r);
            void Tab(int bar) => Click(view.WeaveTab(bar));
            void Across(Rect from, int bar, int slot)
            {
                if (!view.TakeWeave(from.center)) throw new InvalidOperationException("No cross-tab source");
                view.TrackWeave(view.WeaveTab(bar).center);
                var to = view.WeaveCell(bar, slot);
                view.TrackWeave(to.center);
                view.ReleaseWeave(to.center);
            }
            if (d.Loom == null || d.Size(0) < 5 || d.Size(0) > 12 ||
                view.WeaveCell(0, d.Size(0) - 1).Overlaps(view.TraitCell(0, 0)))
                throw new InvalidOperationException("Invalid graded weapon layout");
            var initial = d.Cards;
            Drag(view.PaletteCell(false, (int)WeaveMove.Wave), view.WeaveCell(0, 0));
            if (d.Warning == null || d.Cards != initial) throw new InvalidOperationException("Low grade accepted a wave");
            if (view.PaletteCell(false, (int)WeaveMove.Nova).width > 0 || d.Cards != initial)
                throw new InvalidOperationException("Locked move exposed");
            Drag(view.PaletteCell(false, (int)WeaveMove.Wave), view.WeaveCell(0, 4));
            if (d.Slot != 4 || d.Cards.Length != 5 || d.Cards[3].Move != WeaveMove.Weapon ||
                d.Cards[3].Link != WeaveLink.Input || d.Cards[4].Move != WeaveMove.Wave)
                throw new InvalidOperationException("Weapon gap not filled");
            yield return null;
            d.Undo();
            if (d.Cards != initial) throw new InvalidOperationException("Gap edit undo");
            Debug.Log("[LOOM] PASS variable slots, quality rejection, hidden locks, gap fill and undo");
            d.EquipTrait(0, 1, 0);
            d.FillEmpty();
            if (d.HasEmpty || !WeaveTraits.Valid(d.Traits) || d.TraitAt(0, 1) != 0)
                throw new InvalidOperationException("Fill overwrote an existing socket");
            d.Undo();
            if (!d.HasEmpty || d.TraitAt(0, 0) != -1 || d.TraitAt(0, 1) != 0)
                throw new InvalidOperationException("Fill undo must be atomic");
            d.Undo();
            for (int bar = 0; bar <= WeaveTraits.Weapon; bar++)
            {
                Tab(bar);
                var first = view.TraitCell(bar, 0);
                var second = view.TraitCell(bar, 1);
                Click(first);
                if (d.TraitBar != bar) throw new InvalidOperationException("Trait socket hitbox");
                Click(view.TraitOption(0));
                if (d.TraitAt(bar, 0) != 0 || d.TraitSlot != 1) throw new InvalidOperationException("Auto advance trait");
                if (bar == WeaveTraits.Weapon)
                {
                    Drag(view.TraitOption(4), second);
                    var third = view.TraitCell(bar, 2);
                    Drag(view.TraitOption(15), third);
                    Drag(third, first);
                    if (d.Warning == null || d.TraitAt(bar, 0) != 0 || d.TraitAt(bar, 2) != 15)
                        throw new InvalidOperationException("Grade rejection changed weapon slots");
                }
                else
                {
                    Drag(view.TraitOption(15), second);
                    Drag(second, first);
                    if (d.TraitAt(bar, 0) != 15 || d.TraitAt(bar, 1) != 0) throw new InvalidOperationException("Swap traits");
                    d.Undo();
                }
                Drag(view.TraitOption(6), view.WeaveTab((bar + 1) % 4));
                if (d.Warning == null || view.TraitCell((bar + 1) % 4, 0).width > 0 || d.TraitAt(bar, 0) != 0 || d.TraitAt((bar + 1) % 4, 0) == 6)
                    throw new InvalidOperationException("Cross-bar exclusive accepted");
                d.ClearTraits();
                if (d.TraitAt(bar, 0) >= 0 || d.TraitAt(bar, 1) >= 0) throw new InvalidOperationException("Clear sockets");
                d.Undo();
                yield return null;
            }
            if (d.TraitAt(3, 2) != 15 || d.TraitAt(3, 1) != 4) throw new InvalidOperationException("Weapon socket #3");
            d.CloseTraits();

            for (int bar = 0; bar < 2; bar++)
            {
                Tab(bar);
                d.Select(bar, 0);
                Click(view.PaletteCell(false, (int)WeaveMove.Parry));
                if (!d.CanAddCounter || d.Selected.Move != WeaveMove.Parry)
                    throw new InvalidOperationException("Missing guard on attack or art");
                d.AddCounter();
                if (d.Slot != 1 || d.Selected.Link != WeaveLink.PerfectParry || !d.ParryAt(0))
                    throw new InvalidOperationException("Missing perfect parry link");
                yield return null;
                d.Undo(); d.Undo();
            }
            Tab(2);
            if (view.PaletteCell(false, (int)WeaveMove.Parry).width > 0) throw new InvalidOperationException("Guard in dodge palette");
            Debug.Log("[WEAVE] Guard palette and conditional counter PASS");
            Tab(0);
            d.Select(0, 0);
            Drag(view.WeaveCell(0, 2), view.WeaveCell(0, 1));
            if (d.Cards[0].Move != WeaveMove.Weapon || d.Cards[1].Move != WeaveMove.Wave ||
                d.Cards[2].Move != WeaveMove.Spin || d.Cards[2].Link != WeaveLink.Hit)
                throw new InvalidOperationException("Move and preserve triggers");
            d.Undo();
            Tab(1);
            Drag(view.PaletteCell(false, (int)WeaveMove.Wave), view.WeaveCell(1, 0));
            Drag(view.PaletteCell(true, (int)WeaveMod.Blood), view.WeaveCell(1, 0));
            Tab(2);
            Drag(view.PaletteCell(false, (int)WeaveMove.Frost), view.WeaveCell(2, 1));
            if (d.Bars[2][1].Link != WeaveLink.End) throw new InvalidOperationException("Missing landing link");
            Across(view.WeaveCell(2, 1), 1, 0);
            if (d.Bars[1][0].Move != WeaveMove.Frost || d.Bars[2][1].Mod != WeaveMod.Blood)
                throw new InvalidOperationException("Cross-bar swap");
            d.Undo();
            Tab(0);
            Across(view.WeaveCell(0, 2), 1, 1);
            if (d.Bars[1].Length != 2 || d.Bars[0].Length != 3) throw new InvalidOperationException("Cross-bar copy");
            d.Undo();
            Tab(2);
            Across(view.WeaveCell(2, 0), 0, 0);
            if (d.Warning == null || d.Bars[0][0].Move != WeaveMove.Weapon || d.Bars[2][0].Move != WeaveMove.Native)
                throw new InvalidOperationException("Invalid swap was not atomic");
            Drag(view.WeaveCell(2, -1), view.WeaveCell(0, -1));
            Drag(view.PaletteCell(false, (int)WeaveMove.Quake), new Rect(-30, -30, 1, 1));
            if (d.Order[0] != 2 || d.Order[1] != 0 || d.Bars[2][1].Move != WeaveMove.Frost)
                throw new InvalidOperationException("Bar reorder or drag cancel");
            yield return null;
            ToggleRules(false);
            if (!Self.Forge.Trait(3, 15) || !Self.Forge.Trait(2, 0) || !Self.Forge.Trait(1, 15) || !Self.Forge.Trait(0, 0))
                throw new InvalidOperationException("Equipped traits lost after HUD reorder");
            Debug.Log("[TRAITS] PASS all four pickers, 9 sockets, fill empty, auto-advance, swap, undo, clear, tab isolation and apply");
            Advance(new Command { Player = 1, Tick = 1, Aim = new V(1, 0), Buttons = Press.Weapon });
            Advance(new Command { Player = 1, Tick = 2, Aim = new V(1, 0), Buttons = Press.Dodge });
            if (Self.Forge.WeaveArt.Serial != 1 || Self.Forge.WeaveStep.Serial != 1 ||
                Self.Forge.WeaveArt.Cards[0].Mod != WeaveMod.Blood || Self.Dodges != 1)
                throw new InvalidOperationException("Applied art and dodge");
            ToggleRules(true);
            if (view.draft.Order[0] != 2) throw new InvalidOperationException("Missing HUD order");
            view.draft.Select(0, 0);
            view.draft.Set(WeavePlan.Example(0));
            ToggleRules(false);
            if (State.Tick != 2 || Self.Cd[1] <= 0 || Self.Forge.WeaveStep.Serial != 1)
                throw new InvalidOperationException("Live edit reset combat");
            Debug.Log("[WEAVE] PASS three bars, drag, modifiers, cross-bar swap/copy, cancel, undo, hot edit, separate inputs");

            // The client snapshot is detached from the host. Exercise both reward submenus
            // on the same paused frame, then restart without affecting the next run.
            State.Phase = Phase.Reward;
            Self.Page = RewardPage.Skills;
            Self.Forge.Deals = new[] { (int)LoomPerk.Reverse, (int)LoomPerk.Polish, LoomDeal.RollWeapon(3, 4, 2) };
            yield return null;
            Pick(1);
            if (view.replacing != 1) throw new InvalidOperationException("Missing slot picker");
            yield return null;
            view.replacing = -1;
            Pick(2);
            if (view.replacing != 2) throw new InvalidOperationException("Missing legendary weapon preview");
            yield return null;
            view.replacing = -1;
            Debug.Log("[LOOM] PASS reward choices, slot picker and weapon preview");

            view.saved = new WeaveDraft();
            view.saved.Set(WeavePlan.Example(0));
            StartTrial();
            for (int j = 1; j <= 72; j++)
                Advance(new Command { Player = 1, Tick = j, Aim = new V(1, 0), Buttons = Press.Attack });
            if (Self.Forge.Weave.Serial < 3) throw new InvalidOperationException("Broken weave sequence");
            ResetBuild();
            view.points[0] = 0;
            CancelSetup();
            if (Self?.Forge?.Weave == null) throw new InvalidOperationException("Setup cancel");
            view.saved.Set(new[] { new WeaveCard(WeaveMove.Weapon) });
            view.setupBuild = new ForgeBuild { Weapon = 42, Art = 3 };
            StartTrial();
            for (int t = 1; t <= 150; t++)
                Advance(new Command { Player = 1, Tick = t, Aim = new V(1, 0), Buttons = Press.Attack });
            if (Self.Forge.AnchorLife <= 0) throw new InvalidOperationException("Conditional action starved third-hit weapon");
            Debug.Log("[FORGE] PASS third-hit weapon independent of third-input skill");
            for (int i = 0; i < 48; i++)
            {
                view.setupBuild = new ForgeBuild { Weapon = i, Art = i % 24, Step = i % 16 };
                StartTrial();
                if (Self.Forge.Weapon != i) throw new InvalidOperationException("Loadout mismatch");
                for (int tick = 1; tick <= 105; tick++)
                {
                    Advance(new Command
                    {
                        Player = 1,
                        Tick = tick,
                        Aim = new V(1, 0),
                        Buttons = tick == 49 ? Press.Dodge :
                        tick >= 57 && tick <= 90 ? Press.Weapon : Press.Attack
                    });
                    if (Self.InBasic && !view.ComboFrame(Self, Vector2.zero, out _, out _, out _, out _))
                        throw new InvalidOperationException("Missing combo");
                }
                yield return null;
            }
            ResetBuild(); yield return null;
            StartTrial(); view.paused = true; yield return null;
            Debug.Log("[FORGE] PASS 48 weapons, 24 arts, 16 steps, setup and pause");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#else
            Application.Quit(0);
#endif
        }
        void OnEnable()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-forge-smoke") >= 0)
                StartCoroutine(ForgeValidation());
        }
    }
}
