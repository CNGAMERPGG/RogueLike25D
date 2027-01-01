#if DEBUG || UNITY_EDITOR || MOONWELL_DOJO_STANDALONE
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Moonwell.Dojo3D
{
    // Opt-in standalone check. Inputs stay inside this player's Input System.
    internal sealed partial class DojoSmoke : MonoBehaviour
    {
        const string Tag = "[DojoSmoke]";
        // The packaged game only exposes this probe in a headless test
        // session with an explicit flag. It uses a temporary loadout.
        internal static bool Requested => Application.isBatchMode &&
            Array.IndexOf(Environment.GetCommandLineArgs(), "-dojo3dVerify") >= 0;
        Keyboard keyboard;
        Mouse mouse;
#if UNITY_EDITOR
        InputSettings previousSettings;
#endif
        MoonDojo dojo;
        DojoLoadout original;
        Vector3 spawn;
        double started;
        int checks;
        string error;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (!Requested) return;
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
                    // Allow the four projectiles and six reaction trials to play in real time.
                    // Leave headroom for editor startup and teardown inside the 65 s outer gate.
                    if (Time.realtimeSinceStartupAsDouble - started > 55)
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
#if UNITY_EDITOR
                if (previousSettings != null) InputSystem.settings = previousSettings;
#endif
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

        void Press(Key key = Key.None, MouseButton? button = null, Vector3? aimAt = null)
        {
            var state = new MouseState { position = new Vector2(Screen.width * .5f, Screen.height * .72f) };
            if (button.HasValue || aimAt.HasValue)
            {
                // Project the actual target, accounting for the lower-resolution world texture.
                var uv = dojo.GetComponent<Camera>().WorldToViewportPoint(aimAt ?? dojo.FirstTarget);
                state.position = new Vector2(uv.x*Screen.width,uv.y*Screen.height);
                if (button.HasValue) state = state.WithButton(button.Value);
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
            dojo.Loadout.space = data.space;
            dojo.Loadout.shift = data.shift;
        }

        IEnumerable Tap(Key key)
        {
            Press(key);
            yield return null;
            Press();
            yield return null;
        }

        IEnumerable Gesture(Vector2 from, Vector2 to)
        {
            // Real Input System state transitions, confined to the test's virtual mouse.
            var state = new MouseState { position = DojoPanel.ToScreen(from) };
            InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left));
            yield return null;
            state.position = DojoPanel.ToScreen(to);
            InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = state.position });
            yield return null;
        }

        IEnumerable ResetPlayer()
        {
            foreach (var wait in Tap(Key.R)) yield return wait;
            Check(dojo.Hits == 0 && (dojo.Position - spawn).sqrMagnitude < .01f, "R resets position and hits");
        }

        // Measure real contacts, including hit stop. A clip ID alone cannot
        // distinguish consecutive copies of the same attack.
        IEnumerable CheckTempo(string first,string second,int rank,float min,float max,
            bool tap=false,bool cross=false,bool wrap=false)
        {
            foreach(var wait in ResetPlayer()) yield return wait;
            var left = new List<DojoSlot>{new DojoSlot(first,rank)};
            var follow = new DojoSlot(second,rank);
            if(cross) dojo.Loadout.right = new List<DojoSlot>{follow};
            else if(!wrap) left.Add(follow);
            dojo.Loadout.left = left;
            Press(button:MouseButton.Left);
            yield return null;
            if(tap) Press();

            float elapsed=0, largestStep=0;
            while(dojo.Hits==0) yield return null;
            var last=dojo.Position;
            if(tap) Press(button:cross ? MouseButton.Right : MouseButton.Left);
            while(dojo.Hits<2 && elapsed<2)
            {
                yield return null;
                if(tap) Press();
                float dt=Mathf.Min(.1f,Time.deltaTime);
                elapsed+=dt;
                largestStep=Mathf.Max(largestStep,Vector3.Distance(dojo.Position,last)-dt*9);
                last=dojo.Position;
            }
            Press();
            string mode = cross ? "cross-tap" : tap ? "tap" : wrap ? "wrap" : "hold";
            Check(dojo.Hits==2 && dojo.Active==second+rank && elapsed>=min && elapsed<=max &&
                largestStep<.075f,$"{mode} {first}{rank} -> {second}{rank} impacts {elapsed:F3}s");
            yield return null;
        }

        IEnumerable CheckChains()
        {
            foreach(var w in CheckRecovery()) yield return w;
            foreach(var w in CheckTempo("slash","slash",1,.86f,1.0f)) yield return w;
            foreach(var w in CheckTempo("slash","reverse",1,.30f,.47f)) yield return w;
            foreach(var w in CheckTempo("slash","slash",1,.86f,1.0f,tap:true)) yield return w;
            foreach(var w in CheckTempo("slash","slash",1,.86f,1.0f,tap:true,cross:true)) yield return w;
            foreach(var w in CheckTempo("slash","slash",1,.86f,1.0f,wrap:true)) yield return w;
            foreach(var w in CheckTempo("reverse","slash",1,.23f,.39f)) yield return w;
            foreach(var w in CheckTempo("rise","cleave",1,.30f,.47f)) yield return w;
            foreach(var w in CheckTempo("slash","slash",3,1.24f,1.42f)) yield return w;
            foreach(var w in CheckTempo("slash","reverse",3,.44f,.61f)) yield return w;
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
            bool jump = key == Key.Space;
            var bar = dojo.Loadout.Bar(jump ? 2 : 3);
            // The north edge is closer than a full x6 dash from spawn.
            var lane = new Vector3(2,0,6);
            for (int rank=1; rank<=6; rank++)
            {
                foreach (var wait in ResetPlayer()) yield return wait;
                bar.Clear();
                bar.Add(new DojoSlot(clip, rank));
                double deadline = Time.realtimeSinceStartupAsDouble + 2;
                bool observed = false, tappedAgain = false;
                float peak = 0;
                Press(key,aimAt:spawn+lane);
                while (Time.realtimeSinceStartupAsDouble < deadline)
                {
                    yield return null;
                    if(jump && !tappedAgain && dojo.ActionTime>.24f)
                    {
                        Press(key);
                        tappedAgain=true;
                    }
                    else Press();
                    if (jump && dojo.AirJumps>1)
                        throw new InvalidOperationException($"Single jump slot x{rank} granted another take-off");
                    Vector3 offset = dojo.Position - spawn;
                    peak = Mathf.Max(peak, jump ? offset.y : new Vector2(offset.x, offset.z).magnitude);
                    if (dojo.Active == clip) observed = true;
                    if (observed && dojo.Active == "idle") break;
                }
                float expected=(jump ? 1.35027f : 3.312f)*rank;
                Check(observed && dojo.Active=="idle" && (!jump || tappedAgain && dojo.AirJumps==0)
                      && Mathf.Abs(dojo.Position.y-spawn.y)<.08f && Mathf.Abs(peak-expected)<expected*.04f,
                      $"{key} single {clip} x{rank}, travel={peak:F3}, expected={expected:F3}");
            }
            if (jump) yield break;
            var start=dojo.Position;
            Press(key,aimAt:start+lane);
            yield return null;
            Press();
            bool dashed=dojo.Active=="dash";
            while(dojo.Active=="dash") yield return null;
            // Check the intersection of the two rotated boundaries in world space.
            var corner=Quaternion.Euler(0,-45,0)*new Vector3(13,0,9)*1.33f;
            Check(dashed && (dojo.Position-corner).magnitude<.06f && (dojo.Position-start).magnitude<3.312f*6,
                $"repeat x6 dash stops at the court boundary {dojo.Position:F2}");
        }

        IEnumerable Leap()
        {
            // Both drop orders must play the same jump slam, with identical ranks.
            foreach (var slam in new[] { new DojoSlot("jump",2).Add("cleave").Add("cleave").Add("cleave"),
                                         new DojoSlot("cleave",3).Add("jump").Add("jump") })
            {
                foreach (var wait in ResetPlayer()) yield return wait;
                dojo.Loadout.shift=new List<DojoSlot>{slam};
                foreach (var wait in Tap(Key.LeftShift)) yield return wait;
                float peak=0;
                while (dojo.Active==slam.Clip)
                {
                    peak=Mathf.Max(peak,dojo.Position.y);
                    yield return null;
                }
                Check(slam.rank==3 && slam.JumpRank==2 && Mathf.Abs(peak-.69f*1.2f*2)<.06f &&
                    dojo.Hits>0 && dojo.AirJumps==0, $"{slam.Row(0).id} first plays JD, height={peak:F3}, hits={dojo.Hits}");
            }
            foreach (var wait in ResetPlayer()) yield return wait;
            var slot=new DojoSlot("dash",3).Add("jump").Add("jump");
            dojo.Loadout.shift=new List<DojoSlot>{slot};
            foreach (var wait in Tap(Key.LeftShift)) yield return wait;
            float height=0, distance=0;
            while (dojo.Active=="JF")
            {
                var offset=dojo.Position-spawn;
                height=Mathf.Max(height,offset.y);
                distance=Mathf.Max(distance,new Vector2(offset.x,offset.z).magnitude);
                yield return null;
            }
            Check(Mathf.Abs(height-.788f*1.2f*2)<.06f && Mathf.Abs(distance-1.932f*1.2f*3)<.06f,
                $"fused jump x2 and dash x3, height={height:F3}, distance={distance:F3}");
        }

        IEnumerable JumpSlots()
        {
            var d=dojo.Loadout;
            d.space=new List<DojoSlot>{new DojoSlot("jump",2),new DojoSlot("jump")};
            d.shift=new List<DojoSlot>{new DojoSlot("jump"),new DojoSlot("jump")};
            foreach(var wait in ResetPlayer()) yield return wait;
            foreach(var wait in Tap(Key.Space)) yield return wait;
            foreach(var wait in Tap(Key.LeftShift)) yield return wait;
            while(dojo.Active=="jump" && dojo.ActionTime<.26f) yield return null;
            Check(dojo.AirJumps==1 && dojo.Active=="jump","changing keys cannot borrow another jump");
            foreach(var wait in Tap(Key.Space)) yield return wait;
            Check(dojo.AirJumps==2 && dojo.Active=="airJump","two consecutive slots give a double jump");
            foreach(var wait in Tap(Key.Space)) yield return wait;
            while(dojo.Active=="airJump" && dojo.ActionTime<.26f) yield return null;
            Check(dojo.AirJumps==2,"two slots cannot wrap for a third jump");
            while(dojo.AirJumps>0) yield return null;
            foreach(var wait in Tap(Key.Space)) yield return wait;
            while(dojo.AirJumps>0) yield return null;
            // Land after using only the first step. Both steps must be available right away.
            foreach(var wait in Tap(Key.Space)) yield return wait;
            foreach(var wait in Tap(Key.Space)) yield return wait;
            while(dojo.Active=="jump" && dojo.ActionTime<.35f) yield return null;
            Check(dojo.AirJumps==2,"landing mid-chain restores the entire double jump");

            foreach(var wait in ResetPlayer()) yield return wait;
            d.space=new List<DojoSlot>{new DojoSlot("jump",6),new DojoSlot("jump",6),new DojoSlot("jump")};
            foreach(var wait in Tap(Key.Space)) yield return wait;
            while(dojo.ActionTime<.415f) yield return null;
            foreach(var wait in Tap(Key.Space)) yield return wait;
            while(dojo.ActionTime<.35f) yield return null;
            float start=dojo.Position.y, peak=start, top=0;
            var camera=dojo.GetComponent<Camera>();
            foreach(var wait in Tap(Key.Space)) yield return wait;
            while(dojo.AirJumps==3)
            {
                peak=Mathf.Max(peak,dojo.Position.y);
                top=Mathf.Max(top,camera.WorldToViewportPoint(dojo.Position+Vector3.up*2.5f).y);
                yield return null;
            }
            Check(start>14.5f && peak>start+1.2f && top<.95f && dojo.AirJumps==0,
                $"jump x6 -> x6 -> x1 lifts {start:F3} to {peak:F3}, head at {top:F3}, then lands");
        }

        IEnumerable KeyPair(Key key, string first, string second, float delay)
        {
            foreach (var wait in ResetPlayer()) yield return wait;
            Press(key);
            yield return null;
            Press();
            Check(dojo.Active == first, $"{key} starts {first}");
            // Count simulation time like MoonDojo.Update so slow frames do not skip the input window.
            float elapsed = Mathf.Min(.1f, Time.deltaTime);
            do
            {
                yield return null;
                elapsed += Mathf.Min(.1f, Time.deltaTime);
            } while (elapsed < delay);
            Check(dojo.Active == first && (key != Key.Space || dojo.Position.y > .1f),
                $"{key} second tap during {first}");
            foreach (var wait in Tap(key)) yield return wait;
            double deadline = Time.realtimeSinceStartupAsDouble + 3;
            while (dojo.Active == first && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Check(dojo.Active == second, $"{key} advances to {second}");
            while (dojo.Active == second && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Check(dojo.Active == "idle" && Mathf.Abs(dojo.Position.y - spawn.y) < .08f,
                $"{key} ends grounded without replaying");
        }

        IEnumerable AirAndDash()
        {
            var d=dojo.Loadout;
            d.space=new List<DojoSlot> { new DojoSlot("jump"), new DojoSlot("jump"), new DojoSlot("jump") };
            d.shift=new List<DojoSlot> { new DojoSlot("JD",2,3) };
            foreach(var wait in ResetPlayer()) yield return wait;
            // A third tap inside the first jump's buffer must survive the second one.
            for(int i=0;i<3;i++)
                foreach(var wait in Tap(Key.Space)) yield return wait;
            double end=Time.realtimeSinceStartupAsDouble+1;
            while(dojo.AirJumps<3 && Time.realtimeSinceStartupAsDouble<end)yield return null;
            Check(dojo.AirJumps==3 && dojo.Active=="airJump" && dojo.Position.y>.1f,
                "three separate jump slots take off three times without landing");
            foreach(var wait in Tap(Key.Space)) yield return wait;
            while(dojo.ActionTime<.23f && Time.realtimeSinceStartupAsDouble<end) yield return null;
            Check(dojo.AirJumps==3,"no fourth jump from wrapping to slot one");
            foreach(var wait in Tap(Key.LeftShift)) yield return wait;
            Check(dojo.Active=="cleave2" && dojo.AirJumps==3 && dojo.Position.y>.1f,
                "a different binding uses the ranked cleave at the jump limit");
            end=Time.realtimeSinceStartupAsDouble+2;
            while(dojo.Active!="idle" && Time.realtimeSinceStartupAsDouble<end) yield return null;
            foreach(var wait in Tap(Key.LeftShift)) yield return wait;
            Check(dojo.Active=="JD2" && dojo.AirJumps==1 && d.shift[0].JumpRank==3 && d.shift[0].rank==2,
                "landing restores the untouched jump + cleave fusion");

            // Compare two identical taps, once on one slot and once on adjacent slots.
            d.shift=new List<DojoSlot>();
            for(int count=1;count<=2;count++)
            {
                d.shift.Add(new DojoSlot("dash"));
                foreach(var wait in ResetPlayer()) yield return wait;
                foreach(var wait in Tap(Key.LeftShift)) yield return wait;
                float elapsed=dojo.ActionTime;
                Press(Key.LeftShift);
                end=Time.realtimeSinceStartupAsDouble+1;
                do
                {
                    yield return null;
                    elapsed+=Mathf.Min(.1f,Time.deltaTime);
                    Press();
                } while(elapsed-dojo.ActionTime<.12f && Time.realtimeSinceStartupAsDouble<end);
                float cut=elapsed-dojo.ActionTime;
                Check(count==1 ? dojo.Active=="dash" && cut>=.31f && cut<.34f :
                    dojo.Active=="dashLink" && cut>=.169f && cut<.24f,
                    $"dash slots={count}, previous motion cut at {cut:F3}s, pose={dojo.Active}");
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

        Color32[] Pixels(string frame = null)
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
            if (frame != null && Array.IndexOf(Environment.GetCommandLineArgs(), "-dojo3dAffixFrames") >= 0)
            {
                var folder = System.IO.Path.Combine(Application.dataPath, "..", "Build", "DojoAffixFrames");
                System.IO.Directory.CreateDirectory(folder);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,frame+".png"),sample.EncodeToPNG());
            }
            Destroy(sample);
            return result;
        }

        // Compare two renders of the same game state. Only the stroke renderer
        // changes, so the floor, character and UI cannot produce a false pass.
        void CheckEffect(string frame)
        {
            var fx = GameObject.Find("剑痕与火花").GetComponent<MeshRenderer>();
            var shown = Pixels(frame);
            bool enabled = fx.enabled;
            Color32[] hidden;
            try { fx.enabled = false; hidden = Pixels(); }
            finally { fx.enabled = enabled; }
            int changed = 0;
            for (int i = 0; i < shown.Length; ++i)
            {
                var a = shown[i]; var b = hidden[i];
                if (Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)>45) changed++;
            }
            Check(changed > 32, $"{frame} rendered {changed} effect pixels");
        }

        IEnumerable TestAffixes()
        {
            var d = dojo.Loadout;
            foreach (var wait in ResetPlayer()) yield return wait;
            var home = dojo.FirstTarget;
            d.left = new List<DojoSlot> { new DojoSlot("slash") };
            foreach (var wait in Tap(Key.Tab)) yield return wait;
            var tab = DojoPanel.TabRect(0).center;
            foreach (var wait in Gesture(tab,tab)) yield return wait;
            Vector2 first = DojoPanel.SlotRect(0).center, spare = DojoPanel.SlotRect(1).center;
            var mods = DojoPanel.GroupRect(1).center;
            foreach (var wait in Gesture(mods,mods)) yield return wait;
            foreach (var wait in Gesture(DojoPanel.ActionRect(0,1).center,first)) yield return wait;
            var elements = DojoPanel.GroupRect(2).center;
            foreach (var wait in Gesture(elements,elements)) yield return wait;
            for (int i = 0; i < 2; i++)
                foreach (var wait in Gesture(DojoPanel.ActionRect(2,2).center,spare)) yield return wait;
            Check(d.left.Count == 2 && !d.left[1].Playable && d.left[1].Row(0).id == "fire" &&
                d.left[1].Row(0).rank == 2, "element palette stacks fire x2 without creating a move");
            foreach (var wait in Gesture(DojoPanel.RowRect(1,0,1).center,first)) yield return wait;
            Check(d.left.Count == 1 && d.left[0].RowCount == 3 && d.left[0].id == "slash" &&
                d.left[0].Row(1).id == "wave" && d.left[0].Row(2).id == "fire" && d.left[0].Row(2).rank == 2,
                "moving an element into the attack keeps its stack and the modifier");
            foreach (var wait in Tap(Key.Tab)) yield return wait;

            // Back off beyond sword reach: the first impact must come from the projectile.
            foreach (var id in new[] { "fire", "frost", "wind", "thunder" })
            {
                foreach (var wait in ResetPlayer()) yield return wait;
                if (id != "fire") d.left[0] = new DojoSlot("slash").Add(id).Add("expand").Add("wave");
                Press(Key.S);
                do { yield return null; } while (dojo.Position.z > spawn.z-2.4f);
                Press(button:MouseButton.Left);
                yield return null;
                Press();
                while (dojo.Active == "slash1" && dojo.ActionTime < .46f) yield return null;
                Check(dojo.WavesCast == 1 && dojo.Reactions == 0, $"{id} launches one wave");
                CheckEffect("wave-" + id);
                while (dojo.Active == "slash1" && dojo.Hits == 0) yield return null;
                Check(dojo.Hits > 0 && dojo.TotalDamageDealt > 0 && (dojo.Position-home).magnitude > 2.55f,
                    $"{id} wave hits outside sword reach");
            }

            // Load every sample through the real buttons. Order is also the
            // documented layout in the reaction picker.
            const DojoElement t = DojoElement.Thunder, f = DojoElement.Frost,
                h = DojoElement.Fire, w = DojoElement.Wind;
            var pairs = new[] { t|f, t|h, f|h, t|w, f|w, h|w };
            for (int i = 0; i < pairs.Length; ++i)
            {
                foreach (var wait in ResetPlayer()) yield return wait;
                Check(dojo.Reactions == 0 && dojo.LastReaction == DojoElement.None && dojo.WavesCast == 0,
                    "reset clears element state");
                foreach (var wait in Tap(Key.Tab)) yield return wait;
                var presets = DojoPanel.Presets.center;
                foreach (var wait in Gesture(presets,presets)) yield return wait;
                foreach (var wait in Gesture(elements,elements)) yield return wait;
                var choice = DojoPanel.RecipeRect(i).center;
                foreach (var wait in Gesture(choice,choice)) yield return wait;
                foreach (var wait in Tap(Key.Tab)) yield return wait;
                Press(button:MouseButton.Left);
                yield return null;
                Press();
                while (dojo.Active == "slash1" && dojo.ActionTime < .51f) yield return null;
                Check(dojo.LastReaction == pairs[i] && dojo.Reactions > 0 && dojo.TotalDamageDealt > 100,
                    $"preset {i+1} triggers {pairs[i]} damage={dojo.TotalDamageDealt}");
                CheckEffect("reaction-" + (i+1));
            }

            foreach (var wait in ResetPlayer()) yield return wait;
            d.left = new List<DojoSlot> { new DojoSlot("expand"), new DojoSlot("slash").Add("thunder"),
                new DojoSlot("reverse").Add("frost") };
            foreach (var wait in Combo(MouseButton.Left,"slash1","reverse1")) yield return wait;
            Check(dojo.LastReaction == (t|f) && dojo.Reactions == 1 && dojo.WavesCast == 0,
                "skip unattached modifier and combine two separate elemental strikes");

            // Forced contact during the wind-up must not cancel this move.
            foreach (var wait in ResetPlayer()) yield return wait;
            d.left = new List<DojoSlot> { new DojoSlot("slash").Add("delay").Add("poise")
                .Add("multi",2).Add("sunder").Add("pull") };
            foreach (var wait in Tap(Key.F)) yield return wait;
            while (dojo.Incoming > .24f) yield return null;
            Press(button:MouseButton.Left);
            yield return null;
            Press();
            while (dojo.Active == "slash1" && dojo.ActionTime < .41f) yield return null;
            Check(dojo.Active == "slash1" && dojo.Incoming <= 0 && dojo.Hits == 0,
                "poise resists F and delayed slash retains its original hit until later");
            while (dojo.Active == "slash1") yield return null;
            Check(dojo.Hits == 3 && dojo.TotalDamageDealt > 100 && (home-dojo.FirstTarget).sqrMagnitude > .0001f,
                $"delayed slash, two secondary hits and pull, hits={dojo.Hits} damage={dojo.TotalDamageDealt}");
            foreach (var wait in ResetPlayer()) yield return wait;
            Check(dojo.FirstTarget == home, "reset restores dummy layout");

            // Ranged weapons supply a launch-time snapshot, not the current melee stack.
            IDojoProjectileTarget receiver = dojo;
            var payload = new DojoInfusion(1).With(t).With(f).With(h,2).With(w);
            receiver.ProjectileHit(0, Vector3.forward, 100, payload);
            yield return null;
            Check(dojo.Reactions == 2 && dojo.LastReaction == (h|w) && dojo.TotalDamageDealt > 100 &&
                dojo.WavesCast == 0, "projectile applies both ordered pairs without spawning a sword wave");
        }

        IEnumerable GuardControls()
        {
            dojo.Loadout.right = new List<DojoSlot>{new DojoSlot("guard",3)};
            foreach(var wait in ResetPlayer()) yield return wait;
            Press(button:MouseButton.Right);
            yield return null;
            while (dojo.Active=="guard" && dojo.ActionTime<.22f) yield return null;
            var tip=dojo.BladeTip;
            float drift=0, last=dojo.ActionTime;
            while (last<1.16f)
            {
                yield return null;
                if (dojo.Active!="guard" || dojo.ActionTime<last || dojo.GuardImpact)
                    throw new InvalidOperationException("Held guard restarted or recoiled without an attack");
                last=dojo.ActionTime;
                drift=Mathf.Max(drift,Vector3.Distance(tip,dojo.BladeTip));
            }
            Check(drift<.01f,$"guard held past two old loops, blade tip drift={drift:F4}m");
            Press(Key.F,MouseButton.Right);
            yield return null;
            Press(button:MouseButton.Right);
            while (dojo.Incoming>0) yield return null;
            Check(dojo.Active=="guard" && dojo.GuardImpact, "F against held guard blocks normally without renewing parry");
            while (dojo.GuardImpact) yield return null;
            Check(dojo.Active=="guard", "one impact returns to a steady raised guard");
            Press();
            yield return null;
            while (dojo.Active=="guard") yield return null;
            Check(dojo.Active=="idle","release lowers the sword");

            foreach(var wait in Tap(Key.F)) yield return wait;
            while (dojo.Incoming>.155f) yield return null;
            Press(button:MouseButton.Right);
            yield return null;
            while (dojo.Incoming>0) yield return null;
            Check(dojo.Active=="perfect", "timed F response triggers perfect guard");
            while (dojo.Active=="perfect") yield return null;
            Check(dojo.Active=="guard" && dojo.ActionTime>.205f,"held parry settles outside perfect window");
            Press();
            yield return null;
            foreach(var wait in Tap(Key.F)) yield return wait;
            while (dojo.Incoming>0) yield return null;
            Check(dojo.Active=="miss", "F with no guard plays hit reaction");
        }

        IEnumerable PauseControls()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            Check(scene.name=="MoonwellDojo3D" && (Application.isEditor ||
                UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings==1),
                $"starts in {scene.name}, build scenes={UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings}");
            foreach(var wait in Tap(Key.Escape)) yield return wait;
            float t=dojo.ActionTime;
            foreach(var wait in Tap(Key.W)) yield return wait;
            Check(dojo.Paused && !dojo.Editing && dojo.ActionTime==t && dojo.Position==spawn,
                "Esc pauses locally and blocks movement");
            foreach(var wait in Tap(Key.Escape)) yield return wait;
            Check(!dojo.Paused && !dojo.Editing && dojo.ActionTime!=t, "Esc resumes the same drill");
            foreach(var wait in Tap(Key.Escape)) yield return wait;
            var edit=DojoPanel.PauseButton(1).center;
            foreach(var wait in Gesture(edit,edit)) yield return wait;
            Check(dojo.Editing && !dojo.Paused,"pause menu opens the weave editor");
            foreach(var wait in Tap(Key.Escape)) yield return wait;
            Check(!dojo.Editing && !dojo.Paused, "Esc closes weaving directly to training");
            foreach(var wait in Tap(Key.Escape)) yield return wait;
            var resume=DojoPanel.PauseButton(0).center;
            foreach(var wait in Gesture(resume,resume)) yield return wait;
            yield return null;
            Check(!dojo.Paused && dojo.Active=="idle" && dojo.gameObject.scene==scene &&
                scene==UnityEngine.SceneManagement.SceneManager.GetActiveScene(),
                "resume click stays in 3D with no stray attack or scene change");
        }

        IEnumerator Verify()
        {
            Application.runInBackground = true;
#if UNITY_EDITOR
            // A batch editor has no focused Game view. Route virtual events into this
            // temporary play session without writing the project's InputSettings asset.
            // Replacing the package's own temporary settings destroys them. The editor
            // restores their values on leaving Play; only clone a persistent settings asset.
            if (InputSystem.settings.hideFlags != HideFlags.HideAndDontSave)
            {
                previousSettings = InputSystem.settings;
                var temporary = Instantiate(previousSettings);
                temporary.hideFlags = HideFlags.HideAndDontSave;
                InputSystem.settings = temporary;
            }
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
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dojo3dTouchOnly") >= 0)
            {
                foreach(var wait in VerifyPhone()) yield return wait;
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dojo3dRimOnly") >= 0)
            {
                foreach (var wait in CheckRim()) yield return wait;
                yield break;
            }
            // Previous tests measure against the original Moonwell post layout.
            if (dojo.OnCrag)
                foreach (var wait in Tap(Key.M)) yield return wait;
            spawn = dojo.Position;
            CheckModel();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dojo3dVfxOnly") >= 0)
            {
                foreach(var wait in CheckVisualTiers()) yield return wait;
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dojo3dAstralOnly") >= 0)
            {
                foreach(var wait in CheckAstral()) yield return wait;
                yield break;
            }
#if DEBUG || UNITY_EDITOR
            DojoRuleChecks.Run(dojo);
            DojoWeaveCheck.Run();
#endif
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dojo3dDuelOnly") >= 0)
            {
                foreach (var wait in DuelChecks()) yield return wait;
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dojo3dArtsOnly") >= 0)
            {
                foreach (var wait in CheckArts()) yield return wait;
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dojo3dWavesOnly") >= 0)
            {
                foreach (var wait in CheckWaves()) yield return wait;
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dojo3dMobilityOnly") >= 0)
            {
                foreach (var wait in CheckMobility()) yield return wait;
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dojo3dFusionOnly") >= 0)
            {
                foreach (var wait in CheckFusions()) yield return wait;
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dojo3dTempoOnly") >= 0)
            {
                foreach (var wait in CheckChains()) yield return wait;
                yield break;
            }
            bool onlyAffixes = Array.IndexOf(Environment.GetCommandLineArgs(), "-dojo3dAffixOnly") >= 0;
            if (onlyAffixes)
            {
                foreach (var wait in TestAffixes()) yield return wait;
                yield break;
            }
            foreach (var wait in PauseControls()) yield return wait;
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
            var tab = DojoPanel.TabRect(2).center;
            Vector2 firstSlot = DojoPanel.SlotRect(0).center, secondSlot = DojoPanel.SlotRect(1).center;
            foreach (var wait in Gesture(tab,tab)) yield return wait;
            foreach (var wait in Gesture(DojoPanel.ActionRect(3).center,firstSlot)) yield return wait;
            foreach (var wait in Gesture(DojoPanel.ActionRect(3).center,firstSlot)) yield return wait;
            foreach (var wait in Gesture(DojoPanel.ActionRect(7).center,secondSlot)) yield return wait;
            foreach (var wait in Gesture(DojoPanel.HandleRect(0).center,secondSlot)) yield return wait;
            var keys = dojo.Loadout.space;
            Check(keys.Count==2 && keys[0].id=="jump" && keys[1].id=="JD" && keys[1].rank==2,
                "mouse selects Space, stacks cleave, swaps entire slot by its handle");
            foreach (var wait in Gesture(DojoPanel.RowRect(1,1,2).center,firstSlot)) yield return wait;
            Check(keys.Count==2 && keys[0].id=="JD" && keys[0].rank==2 && keys[1].id=="jump",
                "moving just cleave x2 keeps both jump rows in their original slots");
            foreach (var wait in Gesture(DojoPanel.RowRect(0,1,2).center,secondSlot)) yield return wait;
            foreach (var wait in Gesture(DojoPanel.RowRect(1,0,2).center,DojoPanel.Bin.center)) yield return wait;
            Check(keys.Count==2 && keys[1].id=="cleave" && keys[1].rank==2,
                "dragging the upper line to the bin keeps the ranked attack");
            foreach (var wait in Gesture(DojoPanel.ActionRect(7).center,secondSlot)) yield return wait;
            foreach (var wait in Gesture(DojoPanel.ActionRect(2).center,secondSlot)) yield return wait;
            foreach (var wait in Gesture(DojoPanel.RowRect(1,2,3).center,DojoPanel.RowRect(1,0,3).center)) yield return wait;
            Check(keys[1].Row(0).id=="rise" && keys[1].Row(1).rank==2 && keys[1].id=="JU",
                "moving a single row within its slot changes the priority strike");
            foreach (var wait in Gesture(DojoPanel.RowRect(1,0,3).center,DojoPanel.RowRect(1,2,3).center)) yield return wait;
            Check(keys[1].RowCount==3 && keys[1].Row(0).id=="cleave" && keys[1].Row(1).id=="jump" &&
                keys[1].Row(2).id=="rise" && keys[1].id=="JD", "three rows retain order, first strike selected");
            foreach (var wait in Gesture(DojoPanel.Finish.center,DojoPanel.Finish.center)) yield return wait;
            Check(!dojo.Editing && dojo.Active=="idle","finish button returns without attacking");
            foreach (var wait in KeyPair(Key.Space,"jump","cleave2",.29f)) yield return wait;
            foreach (var wait in Tap(Key.Tab)) yield return wait;
            foreach (var wait in Tap(Key.Tab)) yield return wait;
            Check(!dojo.Editing, "Tab returns to play");
            int targets = dojo.Count;
            foreach (var wait in Tap(Key.T)) yield return wait;
            Check(dojo.Count == targets + 1, $"T adds a post {targets} -> {dojo.Count}");

            // Exercise a known set even when a prior session saved a different build.
            // Only swap references after closing the editor and never call Save.
            var d = dojo.Loadout;
            original = new DojoLoadout { left = d.left, right = d.right, space = d.space, shift = d.shift };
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
            d.left = new List<DojoSlot> { new DojoSlot("JD", 2, 3), new DojoSlot("FP", 3, 2) };
            Check(DojoEdit.Swap(d.left, 0, 1) &&
                  d.left[0].id == "FP" && d.left[0].rank == 3 && d.left[0].DashRank == 2 &&
                  d.left[1].id == "JD" && d.left[1].rank == 2 && d.left[1].JumpRank == 3,
                "swap moves both stacks of each fusion before the left-button combo");
            d.right = new List<DojoSlot> { new DojoSlot("charge"), new DojoSlot("rise",6) };
            foreach (var wait in ResetPlayer()) yield return wait;
            foreach (var wait in Combo(MouseButton.Left,"FP3","JD2")) yield return wait;
            foreach (var wait in ResetPlayer()) yield return wait;
            foreach (var wait in Combo(MouseButton.Right,"charge","iaiUp6")) yield return wait;
            foreach (var wait in Travel(Key.Space, "jump")) yield return wait;
            foreach (var wait in Travel(Key.LeftShift, "dash")) yield return wait;
            foreach (var wait in Leap()) yield return wait;

            d.shift = new List<DojoSlot> { new DojoSlot("cleave", 2), new DojoSlot("slash") };
            foreach (var wait in KeyPair(Key.LeftShift, "cleave2", "slash1", .55f)) yield return wait;
            foreach (var wait in ResetPlayer()) yield return wait;
            d.shift.Clear();
            foreach (var wait in Tap(Key.LeftShift)) yield return wait;
            Check(dojo.Active == "idle" && (dojo.Position - spawn).sqrMagnitude < .01f,
                "empty Shift bar does not fall back to dash");
            foreach(var wait in JumpSlots()) yield return wait;
            foreach(var wait in AirAndDash()) yield return wait;
            foreach(var wait in GuardControls()) yield return wait;
            foreach(var wait in TestAffixes()) yield return wait;
        }
    }
}
#endif
