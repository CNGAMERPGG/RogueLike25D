#if DEBUG || UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Moonwell.Dojo3D
{
    // Opt-in standalone check. Inputs stay inside this player's Input System.
    internal sealed class DojoSmoke : MonoBehaviour
    {
        const string Tag = "[DojoSmoke]";
        Keyboard keyboard;
        Mouse mouse;
        MoonDojo dojo;
        DojoLoadout original;
        Vector3 spawn;
        double started;
        int checks;
        string error;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dojo3dVerify") < 0) return;
            if (FindAnyObjectByType<DojoSmoke>() != null) return;
            new GameObject("Dojo input probe").AddComponent<DojoSmoke>();
        }

        void CaptureError(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                error ??= message + "\n" + trace;
        }

        IEnumerator Start()
        {
            started = Time.realtimeSinceStartupAsDouble;
            Application.logMessageReceived += CaptureError;
            Debug.Log($"{Tag} START {Screen.width}x{Screen.height}");
            var run = Verify();
            // Each test yields only null so exceptions and timeouts also set a failing exit code.
            while (error == null)
            {
                try
                {
                    if (Time.realtimeSinceStartupAsDouble - started > 24)
                        throw new TimeoutException("Timeout on clip " + (dojo ? dojo.Active : "<no dojo>"));
                    if (!run.MoveNext()) break;
                }
                catch (Exception ex) { error = ex.ToString(); break; }
                yield return null;
            }
            try
            {
                if (dojo && original != null) Use(original);
                InputSystem.onAfterUpdate -= SelectVirtual;
                if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
                if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            }
            catch (Exception ex) { error ??= ex.ToString(); }
            Application.logMessageReceived -= CaptureError;
            double elapsed = Time.realtimeSinceStartupAsDouble - started;
            if (error != null) Debug.LogError($"{Tag} FAIL after {checks} checks, {elapsed:0.00}s\n{error}");
            else Debug.Log($"{Tag} OK {checks} checks, {elapsed:0.00}s");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(error == null ? 0 : 1);
#endif
        }

        void SelectVirtual()
        {
            if (Keyboard.current != keyboard) keyboard.MakeCurrent();
            if (Mouse.current != mouse) mouse.MakeCurrent();
        }

        void Press(Key key = Key.None, MouseButton? button = null)
        {
            var state = new MouseState { position = new Vector2(Screen.width * .5f, Screen.height * .72f) };
            if (button.HasValue)
            {
                // Project the actual target, accounting for the lower-resolution world texture.
                var uv = dojo.GetComponent<Camera>().WorldToViewportPoint(dojo.FirstTarget);
                state.position = new Vector2(uv.x*Screen.width,uv.y*Screen.height);
                state = state.WithButton(button.Value);
            }
            InputSystem.QueueStateEvent(mouse, state);
            InputSystem.QueueStateEvent(keyboard, key == Key.None ? default : new KeyboardState(key));
        }

        void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException(detail + (dojo ?
                $" (clip {dojo.Active}, pos {dojo.Position:F2}, hits {dojo.Hits}, posts {dojo.Count}, panel {dojo.Editing})" : ""));
            Debug.Log($"{Tag} OK {++checks} {detail}");
        }

        void Use(DojoLoadout data)
        {
            dojo.Loadout.left = data.left;
            dojo.Loadout.right = data.right;
            dojo.Loadout.jump = data.jump;
            dojo.Loadout.dash = data.dash;
        }

        IEnumerable Tap(Key key)
        {
            Press(key);
            yield return null;
            Press();
            yield return null;
        }

        IEnumerable ResetPlayer()
        {
            foreach (var wait in Tap(Key.R)) yield return wait;
            Check(dojo.Hits == 0 && (dojo.Position - spawn).sqrMagnitude < .01f, "R resets position and hits");
        }

        IEnumerable Combo(MouseButton button, params string[] clips)
        {
            int next = 0;
            double deadline = Time.realtimeSinceStartupAsDouble + (button == MouseButton.Left ? 6 : 4);
            Press(button: button);
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                yield return null;
                if (next == clips.Length)
                {
                    if (dojo.Active == "idle") break;
                    continue;
                }
                if (dojo.Active != clips[next]) continue;
                Debug.Log($"{Tag} {button} clip {dojo.Active} at {dojo.Position:F2} hits={dojo.Hits}");
                if (++next == clips.Length) Press();
            }
            Check(next == clips.Length && dojo.Active == "idle",
                $"{button} hold -> {string.Join(" -> ", clips)} -> idle, observed {next}/{clips.Length}");
            Check(dojo.Hits > 0, $"{button} connects with a target, hits={dojo.Hits}");
        }

        IEnumerable Travel(Key key, string clip)
        {
            float baseline = 0;
            for (int rank = 1; rank <= 6; rank += 5)
            {
                foreach (var wait in ResetPlayer()) yield return wait;
                if (key == Key.Space) dojo.Loadout.jump = rank;
                else dojo.Loadout.dash = rank;
                double deadline = Time.realtimeSinceStartupAsDouble + 2;
                bool observed = false;
                float peak = 0;
                Press(key);
                while (Time.realtimeSinceStartupAsDouble < deadline)
                {
                    yield return null;
                    Press();
                    Vector3 offset = dojo.Position - spawn;
                    peak = Mathf.Max(peak, key == Key.Space ? offset.y : new Vector2(offset.x, offset.z).magnitude);
                    if (dojo.Active == clip) observed = true;
                    if (observed && dojo.Active == "idle") break;
                }
                Check(observed && dojo.Active == "idle" && Mathf.Abs(dojo.Position.y - spawn.y) < .08f
                      && peak > baseline + .1f, $"{key} {clip} rank={rank}, travel={peak:F3}, prior={baseline:F3}");
                baseline = peak;
            }
        }

        void CheckModel()
        {
            var skin=FindAnyObjectByType<SkinnedMeshRenderer>();
            Check(skin && skin.bones.Length==50 && skin.sharedMesh.vertexCount==41841, "skinned sword cat and 50 joints");
            var baked=new Mesh();
            skin.BakeMesh(baked);
            baked.RecalculateBounds();
            var b=baked.bounds;
            Destroy(baked);
            Check(b.size.y>1.1f && b.size.y<4 && b.size.x<6 && b.size.z<6, $"idle pose bounds {b.size:F2}");
        }

        Color32[] Pixels()
        {
            var saved=RenderTexture.active;
            var camera=dojo.GetComponent<Camera>();
            var rt=camera.targetTexture;
            // The batch player does not advance display rendering on its own.
            if (Application.isBatchMode)camera.Render();
            RenderTexture.active=rt;
            var sample=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);
            sample.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            var result=sample.GetPixels32();
            RenderTexture.active=saved;
            Destroy(sample);
            return result;
        }

        IEnumerator Verify()
        {
            Application.runInBackground = true;
#if UNITY_EDITOR
            // A batch editor has no focused Game view. Route virtual events into this
            // temporary play session without writing the project's InputSettings asset.
            InputSystem.settings = Instantiate(InputSystem.settings);
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            InputSystem.onAfterUpdate += SelectVirtual;
            Press();
            yield return null;
            yield return null;
            dojo = FindAnyObjectByType<MoonDojo>();
            Check(dojo && dojo.Loadout != null && dojo.Count > 0, "MoonDojo initialized");
            spawn = dojo.Position;
            CheckModel();
            var skin=FindAnyObjectByType<SkinnedMeshRenderer>();
            Debug.Log($"{Tag} camera {dojo.GetComponent<Camera>().WorldToViewportPoint(skin.transform.position)} mesh {skin.bounds} supported={skin.sharedMaterial.shader.isSupported} pipeline={UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline}");
            var first=Pixels();
            skin.enabled=false;
            yield return null;
            var second=Pixels();
            skin.enabled=true;
            int changed=0,pink=0;
            for(int i=0;i<first.Length;i++)
            {
                var a=first[i];var b=second[i];
                if(a.r>235 && a.g<24 && a.b>235)pink++;
                if(Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)>15)changed++;
            }
            Debug.Log($"{Tag} sample {first[0]} vs {first[first.Length/2+10]}");
            Check(changed>180 && pink<32,$"cat visible, changed pixels {changed}, shader error pixels {pink}");
            if (dojo.Editing)
                foreach (var wait in Tap(Key.Tab)) yield return wait;
            foreach (var wait in Tap(Key.Tab)) yield return wait;
            Check(dojo.Editing, "Tab opens editor");
            foreach (var wait in Tap(Key.Tab)) yield return wait;
            Check(!dojo.Editing, "Tab returns to play");
            int targets = dojo.Count;
            foreach (var wait in Tap(Key.T)) yield return wait;
            Check(dojo.Count == targets + 1, $"T adds a post {targets} -> {dojo.Count}");

            // Exercise a known set even when a prior session saved a different build.
            // Only swap references after closing the editor and never call Save.
            var d = dojo.Loadout;
            original = new DojoLoadout { left = d.left, right = d.right, jump = d.jump, dash = d.dash };
            Use(new DojoLoadout());
            Press(Key.W);
            double stop = Time.realtimeSinceStartupAsDouble + .28;
            bool ran = false;
            do { yield return null; ran |= dojo.Active == "run"; }
            while (Time.realtimeSinceStartupAsDouble < stop);
            Press();
            yield return null;
            Check(ran && (dojo.Position - spawn).magnitude > .2f, $"W movement {spawn:F2} -> {dojo.Position:F2}");

            foreach (var wait in ResetPlayer()) yield return wait;
            foreach (var wait in Combo(MouseButton.Left, "slash1", "reverse1", "rise3", "cleave3")) yield return wait;
            foreach (var wait in ResetPlayer()) yield return wait;
            foreach (var wait in Combo(MouseButton.Right, "charge", "iaiWide6")) yield return wait;
            d.left=new System.Collections.Generic.List<DojoSlot>{ new DojoSlot("FP"),new DojoSlot("JD") };
            d.right=new System.Collections.Generic.List<DojoSlot>{ new DojoSlot("charge"), new DojoSlot("rise",6) };
            foreach (var wait in ResetPlayer()) yield return wait;
            foreach (var wait in Combo(MouseButton.Left,"FP","JD")) yield return wait;
            foreach (var wait in ResetPlayer()) yield return wait;
            foreach (var wait in Combo(MouseButton.Right,"charge","iaiUp6")) yield return wait;
            foreach (var wait in Travel(Key.Space, "jump")) yield return wait;
            foreach (var wait in Travel(Key.LeftShift, "dash")) yield return wait;
            foreach (var wait in ResetPlayer()) yield return wait;
        }
    }
}
#endif
