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
            ManualClock = true;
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
            Drag(view.WeaveCell(0, 2), view.WeaveCell(0, 0));
            if (d.Cards[0].Move != WeaveMove.Wave || d.Cards[1].Move != WeaveMove.Weapon ||
                d.Cards[2].Move != WeaveMove.Spin || d.Cards[2].Link != WeaveLink.Hit)
                throw new InvalidOperationException("Move and preserve triggers");
            d.Undo();
            Drag(view.PaletteCell(false, (int)WeaveMove.Wave), view.WeaveCell(1, 0));
            Drag(view.PaletteCell(true, (int)WeaveMod.Blood), view.WeaveCell(1, 0));
            Drag(view.PaletteCell(false, (int)WeaveMove.Frost), view.WeaveCell(2, 1));
            if (d.Bars[2][1].Link != WeaveLink.End) throw new InvalidOperationException("Missing landing link");
            Drag(view.WeaveCell(2, 1), view.WeaveCell(1, 0));
            if (d.Bars[1][0].Move != WeaveMove.Frost || d.Bars[2][1].Mod != WeaveMod.Blood)
                throw new InvalidOperationException("Cross-bar swap");
            d.Undo();
            Drag(view.WeaveCell(0, 2), view.WeaveCell(1, 1));
            if (d.Bars[1].Length != 2 || d.Bars[0].Length != 3) throw new InvalidOperationException("Cross-bar copy");
            d.Undo();
            Drag(view.WeaveCell(2, 0), view.WeaveCell(0, 0));
            if (d.Warning == null || d.Bars[0][0].Move != WeaveMove.Weapon || d.Bars[2][0].Move != WeaveMove.Native)
                throw new InvalidOperationException("Invalid swap was not atomic");
            Drag(view.WeaveCell(2, -1), view.WeaveCell(0, -1));
            Drag(view.PaletteCell(false, (int)WeaveMove.Quake), new Rect(-30, -30, 1, 1));
            if (d.Order[0] != 2 || d.Order[1] != 0 || d.Bars[2][1].Move != WeaveMove.Frost)
                throw new InvalidOperationException("Bar reorder or drag cancel");
            yield return null;
            ToggleRules(false);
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
