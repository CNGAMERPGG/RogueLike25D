using System;
using System.Collections;
using System.IO;
using RogueLike25D.Moonwell;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RogueLike25D.GAS
{
    public sealed partial class MoonwellGame
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Opt-in smoke check for the extracted player. Never runs on normal launches.
        void Start()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-moonwell-combo-check") < 0) return;
            Application.runInBackground = true;
            ManualClock = true;
            view.forgeMode = false;
            view.points = (int[])Blades.Balanced.Clone();
            StartTrial();
            StartCoroutine(CheckComboPlayer());
        }

        // A hidden player can skip GUI repaint entirely. Sample the actual combo
        // frame and UV used by DrawCombo directly from the imported GPU texture.
        void CaptureCombo(string capturePath)
        {
            var sheet = view.ComboFrame(Self, Vector2.zero, out _, out var uv, out _, out _);
            int width = Mathf.RoundToInt(Mathf.Abs(uv.width) * sheet.width);
            int height = Mathf.RoundToInt(uv.height * sheet.height);
            var old = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(sheet, rt, uv.size, uv.position);
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                int solid = 0;
                foreach (var pixel in image.GetPixels32()) if (pixel.a > 128) solid++;
                if (solid < 500 || solid == width * height) throw new InvalidDataException("Invalid combo crop");
                File.WriteAllBytes(capturePath, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(rt);
                Destroy(image);
            }
        }

        IEnumerator CheckComboPlayer()
        {
            yield return new WaitForEndOfFrame();
            if (!Ready || SceneManager.GetActiveScene().name != "Moonwell" || State.Room != 1 || Mode != Phase.Battle)
            {
                Debug.LogError("MOON wrong startup");
                Application.Quit(11);
                yield break;
            }
            string output = Path.Combine(Application.temporaryCachePath, "Combo-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(output);
            Debug.Log("MOON captures " + output);
            int hits = 0;
            foreach (var id in new[] { Skill.Twins, Skill.Magic, Skill.Spear, Skill.Greatsword, Skill.Hammer })
            {
                view.weapon = id;
                StartTrial();
                int count = 0;
                while (State.Tick < 150 && count < WeaponProfile.Count(id))
                {
                    Advance(new Command { Tick = State.Tick + 1, Player = Local, Aim = new V(1, 0), Buttons = Press.Attack });
                    foreach (var cue in State.Events)
                    {
                        if (cue.Kind != "slash") continue;
                        var timing = WeaponProfile.Of(id, count).Timing;
                        if (cue.ChainStep != count || !Self.InBasic || Self.ElapsedTicks != timing.Impact(Self.AttackTicks))
                        {
                            Debug.LogError("MOON pose mismatch " + id);
                            Application.Quit(12);
                            yield break;
                        }
                        try { CaptureCombo(Path.Combine(output, id + "-" + count + ".png")); }
                        catch (Exception error)
                        {
                            Debug.LogException(error);
                            Application.Quit(14);
                            yield break;
                        }
                        count++;
                        hits++;
                    }
                    yield return null;
                }
                Debug.Log($"MOON player {id} hits {count}");
            }
            if (hits == 14) Debug.Log("MOON PLAYER PASS 5 weapons, 14 hits");
            Application.Quit(hits == 14 ? 0 : 13);
        }
#endif
    }
}
