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
            if (!view.rulesOpen || view.draftRules[0].First.Value != 3) throw new InvalidOperationException("Missing condition editor");
            view.draftRules[0].First.Value = 2;
            ToggleRules(false);
            if (view.rulesOpen || Self.Forge.Flow.Rules[0].First.Value != 2) throw new InvalidOperationException("Cannot apply rules");
            for (int t = 1; t <= 43; t++) Advance(new Command { Player = 1, Tick = t, Aim = new V(1, 0), Buttons = Press.Attack });
            if (Self.Forge.Flow.Ready[0] <= 43 || Self.Cd[1] > 0) throw new InvalidOperationException("No independent conditional spin");
            ToggleRules(true);
            int oldTick = State.Tick;
            yield return null;
            ToggleRules(false);
            if (State.Tick != oldTick || Self.Forge.Flow.Ready[0] <= 43) throw new InvalidOperationException("Edit reset fight");
            Debug.Log("[FORGE] PASS default condition window, live edit, second attack, independent cooldown, resume");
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
