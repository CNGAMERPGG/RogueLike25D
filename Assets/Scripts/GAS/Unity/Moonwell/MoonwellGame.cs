using System;
using System.Collections.Generic;
using RogueLike25D.Moonwell;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RogueLike25D.GAS
{
    // Local adapter only. The simulation has no references to Unity's clock, input, or renderer.
    public sealed partial class MoonwellGame : MonoBehaviour
    {
        const int Local = 1;
        IBladeSession session;
        internal Snapshot State { get; private set; }
        Fighter Self => State.Players[0];
        Phase Mode => State == null ? Phase.Setup : State.Phase;
        internal int[] points = (int[])Blades.Balanced.Clone();
        internal Skill weapon = Skill.Greatsword, active = Skill.Waves, passive = Skill.Bleed;
        int replacing = -1;
        float accumulated;
        Press pending;
        bool paused, wide, leaving, releaseClick;
        internal bool ManualClock { get; set; }
        Vector2 pointer;
        readonly List<(Rect area, Action click)> buttons = new List<(Rect, Action)>();
        readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> played = new Dictionary<string, float>();
        AudioSource music, fx;
        Font font;
        Texture2D room;
        Texture2D[] sheets;
        internal bool Ready => room && Array.TrueForAll(sheets, t => t) && music.clip && sounds.Count == 21;

        public static void Open()
        {
            var old = SceneManager.GetActiveScene();
            var fresh = SceneManager.CreateScene("Moonwell");
            SceneManager.SetActiveScene(fresh);
            foreach (var root in old.GetRootGameObjects()) root.SetActive(false);
            var view = new GameObject("月泉神殿", typeof(Camera), typeof(AudioListener));
            var camera = view.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.018f, .034f, .065f);
            camera.cullingMask = 0;
            view.AddComponent<MoonwellGame>();
            Time.timeScale = 1;
            SceneManager.UnloadSceneAsync(old);
        }
        void Awake()
        {
            Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
            font = InkUI.Font();
            room = Resources.Load<Texture2D>("Moonwell/room");
            sheets = Array.ConvertAll(new[] { "run", "slash", "spin", "melee", "ranged" }, s => Resources.Load<Texture2D>("Moonwell/" + s));
            music = gameObject.AddComponent<AudioSource>(); music.volume = .24f; music.loop = true;
            music.clip = Resources.Load<AudioClip>("Moonwell/Audio/Moonwell"); music.Play();
            fx = gameObject.AddComponent<AudioSource>();
            foreach (var clip in Resources.LoadAll<AudioClip>("Moonwell/Audio"))
                if (clip != music.clip) sounds[clip.name] = clip;
            Resize();
        }
        void OnDestroy() { if (font) Destroy(font); }
        internal void Exit()
        {
            if (leaving) return;
            leaving = true; CharacterSession.RequestSelection();
            SceneManager.LoadSceneAsync("GASDemo");
        }
        void Sound(string key)
        {
            if (!sounds.TryGetValue(key, out var clip)) return;
            if (played.TryGetValue(key, out var when) && Time.unscaledTime - when < .09f) return;
            played[key] = Time.unscaledTime;
            fx.PlayOneShot(clip, key == "hit" || key == "warn" || key == "step" ? .32f : .56f);
        }
        internal void StartTrial()
        {
            var host = new BladeSession(ManualClock ? 213 : Environment.TickCount);
            if (!host.Join(Local, points, weapon, active, passive) || !host.Begin()) return;
            session = host; paused = false; wide = false; NewRoom();
        }
        void NewRoom()
        {
            State = session.Read(); replacing = -1;
            pending = 0; accumulated = 0; releaseClick = true;
            visuals.Clear(); buttons.Clear(); Follow(1); Sound("learn");
        }
        void ResetBuild()
        {
            session = null; State = null; paused = wide = false;
            visuals.Clear(); buttons.Clear(); replacing = -1;
        }
        internal void Pick(int index, int dest = -1)
        {
            if (Mode != Phase.Reward) return;
            if (dest < 0) dest = BladeSession.SlotFor(Self, Self.Offers[index].Id);
            if (dest < 0) { replacing = index; Sound("pick"); return; }
            if (session.Choose(Local, State.Room, index, dest)) NewRoom();
        }
        internal void Advance(Command command)
        {
            if (!session.Submit(Local, command)) throw new InvalidOperationException("Rejected local input");
            session.Step(); State = session.Read();
            for (int i = visuals.Count - 1; i >= 0; i--)
                if (State.Tick - visuals[i].Tick > Duration(visuals[i])) visuals.RemoveAt(i);
            foreach (var cue in State.Events)
            {
                string name = cue.Kind;
                if (name == "quake") name = "spin";
                if (name == "dash") name = "step";
                if (name == "cut") name = "slash";
                if (name == "skill") name = "mark";
                if (name == "hook" || name == "wake") name = "wave";
                if (name == "crack" || name == "breakGuard") name = "ice";
                Sound(name);
                Present(cue);
            }
            if (Mode != Phase.Battle) { buttons.Clear(); pending = 0; }
        }
        void Present(Cue cue)
        {
            // Combine simultaneous blade, wave and elemental damage on the same target for display only.
            if (cue.Kind == "hit" || cue.Kind == "crit")
            {
                for (int i = visuals.Count - 1; i >= 0 && visuals[i].Tick == cue.Tick; i--)
                {
                    var old = visuals[i];
                    if (old.Owner != cue.Owner || (old.Kind != "crit" && old.Kind != "hit")) continue;
                    if ((old.From - cue.From).Length > .01f) continue;
                    old.Value += cue.Value;
                    if (cue.Kind == "crit") old.Kind = "crit";
                    visuals[i] = old;
                    return;
                }
            }
            visuals.Add(cue);
        }
        void Update()
        {
            if (leaving) return;
            Resize();
            var mouse = Mouse.current; var key = Keyboard.current;
            if (mouse == null || key == null || ManualClock) return;
            var pos = mouse.position.ReadValue();
            pointer = new Vector2(pos.x, Screen.height - pos.y) / scale;
            if (!mouse.leftButton.isPressed) releaseClick = false;
            if (mouse.leftButton.wasPressedThisFrame)
            {
                for (int i = buttons.Count - 1; i >= 0; i--)
                    if (buttons[i].area.Contains(pointer))
                    {
                        var action = buttons[i].click; buttons.Clear(); Sound("pick"); action(); return;
                    }
            }
            if (key.escapeKey.wasPressedThisFrame)
            {
                if (Mode == Phase.Battle) { paused = !paused; pending = 0; buttons.Clear(); }
                else if (Mode == Phase.Setup) Exit();
                else if (replacing >= 0) replacing = -1;
                return;
            }
            if (Mode == Phase.Reward)
            {
                int index = key.digit1Key.wasPressedThisFrame ? 0 : key.digit2Key.wasPressedThisFrame ? 1 : key.digit3Key.wasPressedThisFrame ? 2 : -1;
                if (index >= 0)
                {
                    if (replacing < 0) Pick(index);
                    else if (index < 2) Pick(replacing, (Blades.Active(Self.Offers[replacing].Id) ? 1 : 3) + index);
                }
                return;
            }
            if (Mode != Phase.Battle || paused) return;
            if (key.mKey.wasPressedThisFrame) wide = !wide;
            var v = new V((key.dKey.isPressed ? 1 : 0) - (key.aKey.isPressed ? 1 : 0), (key.sKey.isPressed ? 1 : 0) - (key.wKey.isPressed ? 1 : 0));
            Press held = 0;
            if (!releaseClick && (mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame)) held |= Press.Attack;
            if (mouse.rightButton.wasPressedThisFrame) pending |= Press.Weapon;
            if (key.spaceKey.wasPressedThisFrame) pending |= Press.Dodge;
            if (key.eKey.wasPressedThisFrame) pending |= Press.E;
            if (key.rKey.wasPressedThisFrame) pending |= Press.R;
            if (key.eKey.isPressed) held |= Press.E;
            if (key.rKey.isPressed) held |= Press.R;
            pending |= held;
            accumulated += Mathf.Min(.15f, Time.unscaledDeltaTime) * BladeSession.Hz;
            while (accumulated >= 1 && Mode == Phase.Battle)
            {
                var aim = pointer - ScreenPoint(Self.Pos);
                Advance(new Command { Player = Local, Tick = State.Tick + 1, Move = v, Aim = new V(aim.x, aim.y).Unit, Buttons = held | pending });
                pending = 0; accumulated--;
            }
            Follow(1 - Mathf.Exp(-Time.unscaledDeltaTime * 11));
        }
        void OnGUI()
        {
            if (leaving || Event.current.type != EventType.Repaint) return;
            Resize(); DrawView();
        }
        void DrawView()
        {
            var matrix = GUI.matrix; var color = GUI.color;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1)); GUI.color = Color.white;
            buttons.Clear();
            if (Mode == Phase.Setup) Setup();
            else
            {
                World();
                if (Mode == Phase.Battle)
                {
                    Hud();
                    if (paused) PauseScreen();
                }
                else if (Mode == Phase.Reward) Rewards();
                else End();
            }
            GUI.color = color; GUI.matrix = matrix;
        }
    }
}
