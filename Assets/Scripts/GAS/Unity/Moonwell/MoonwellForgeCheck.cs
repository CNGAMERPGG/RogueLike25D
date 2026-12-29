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
