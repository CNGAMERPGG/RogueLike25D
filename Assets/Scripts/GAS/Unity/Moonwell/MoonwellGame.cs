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
        bool waitingForFirstMove;
        bool InRoom => Mode == Phase.Battle || Mode == Phase.Cleared;

        const float ParryStop = .065f;
        float parryAt = -10;
        Vector2 parryAxis;
        float weightAt = -10;
        Vector2 recoilAxis;
        float critAt = -10, slowAt = -10;
        int replacing = -1;
        float accumulated;
        Press pending, downAtParry, repeatAfterParry;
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
        internal bool Ready => comboSheets.Count == SkillCatalog.WeaponCount && room && Array.TrueForAll(sheets, t => t) && music.clip && sounds.Count == 22 && sounds.ContainsKey("parry");

        public static void Open()
        {
            Time.timeScale = 1;
            SceneManager.LoadSceneAsync("Moonwell", LoadSceneMode.Single);
        }
        void Awake()
        {
            Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
            LoadPoses();
            font = InkUI.Font();
            room = Resources.Load<Texture2D>("Moonwell/room");
            sheets = Array.ConvertAll(new[] { "run", "slash", "spin", "melee", "ranged" }, s => Resources.Load<Texture2D>("Moonwell/" + s));
            music = gameObject.AddComponent<AudioSource>(); music.volume = .24f; music.loop = true;
            music.clip = Resources.Load<AudioClip>("Moonwell/Audio/Moonwell"); music.Play();
            fx = gameObject.AddComponent<AudioSource>();
            foreach (var clip in Resources.LoadAll<AudioClip>("Moonwell/Audio"))
                if (clip != music.clip) sounds[clip.name] = clip;
            Time.timeScale = 1;
            Resize();
            StartTrial();
        }
        void OnDestroy() { if (font) Destroy(font); DisposeEffects(); DisposeStatus(); }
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
            bool quiet = key == "hit" || key == "warn" || key == "step";
            fx.PlayOneShot(clip, key == "parry" ? .84f : quiet ? .32f : .56f);
        }
        void ParryFeedback(Cue cue)
        {
            if (cue.Owner != Local || Time.unscaledTime - parryAt < .24f) return;
            parryAt = Time.unscaledTime;
            var d = cue.From - cue.To;
            parryAxis = new Vector2(d.X, d.Y).normalized;
            Sound("parry");
        }
        internal void StartTrial()
        {
            var host = new BladeSession(ManualClock ? 213 : Guid.NewGuid().GetHashCode());
            if (!host.Join(Local, points, weapon, active, passive) || !host.Begin()) return;
            session = host; paused = false; wide = false; NewRoom();
        }
        void NewRoom()
        {
            State = session.Read(); replacing = -1;
            waitingForFirstMove = State.Room == 1;
            critAt = slowAt = weightAt = parryAt = -10;

            pending = downAtParry = repeatAfterParry = 0; bufferedMove = default; accumulated = 0; releaseClick = Mouse.current?.leftButton.isPressed == true;
            visuals.Clear(); buttons.Clear(); Follow(1); Sound("learn");
        }
        void ResetBuild()
        {
            session = null; State = null; paused = wide = false;
            visuals.Clear(); buttons.Clear(); replacing = -1;
        }
        void AfterReward(bool accepted)
        {
            if (!accepted) return;
            var next = session.Read();
            if (next.Room != State.Room) { NewRoom(); return; }
            State = next; replacing = -1; buttons.Clear(); Sound("learn");
        }
        internal void Skip()
        {
            if (Mode == Phase.Reward) AfterReward(session.Skip(Local, State.Room));
        }
        internal void Pick(int index, int dest = -1)
        {
            if (Mode != Phase.Reward || index < 0) return;
            if (Self.Page == RewardPage.Fork)
            {
                if (index < 2) AfterReward(session.Claim(Local, State.Room, index == 0));
                return;
            }
            if (Self.Page == RewardPage.Shop)
            {
                AfterReward(index == 7 ? session.Refresh(Local, State.Room) :
                    index < 3 ? session.Buy(Local, State.Room, index) : session.Train(Local, State.Room, index - 2));
                return;
            }
            if (index >= Self.Offers.Length) return;
            if (dest < 0) dest = BladeSession.SlotFor(Self, Self.Offers[index].Id);
            if (dest < 0) { replacing = index; Sound("pick"); return; }
            AfterReward(session.Choose(Local, State.Room, index, dest));
        }
        internal void Advance(Command command)
        {
            waitingForFirstMove = false;
            if (!session.Submit(Local, command)) throw new InvalidOperationException("Rejected local input");
            session.Step(); State = session.Read();
            for (int i = visuals.Count - 1; i >= 0; i--)
                if (State.Tick - visuals[i].Tick > Duration(visuals[i])) visuals.RemoveAt(i);
            foreach (var cue in State.Events)
            {
                string name = cue.Kind;
                if (name == "parry")
                {
                    ParryFeedback(cue);
                    if (cue.Owner == Local) downAtParry = command.Buttons & (Press.E | Press.R);
                    visuals.RemoveAll(v => v.Owner == cue.Owner && v.Kind == "skill" && v.Value == (int)Skill.Parry);
                    Present(cue);
                    continue;
                }
                if (name == "guard") name = "mark";
                if (name == "weight")
                {
                    if (cue.Owner == Local && Time.unscaledTime - weightAt >= .24f)
                    {
                        weightAt = Time.unscaledTime;
                        var d = cue.To - cue.From;
                        recoilAxis = cue.Value == (int)Skill.Hammer && cue.ChainStep == 1 ?
                            new Vector2(0, 4) : new Vector2(d.X, d.Y) * 2.5f;
                    }
                    continue;
                }
                if (name == "crit" && cue.Owner == Local && Time.unscaledTime - critAt >= .48f)
                {
                    critAt = Time.unscaledTime;
                    if (critAt - slowAt >= 1.4f) slowAt = critAt;
                }
                if (name == "impact" || name == "nova") name = "ice";
                if (name == "sweep") name = "stab";
                if (name == "quake" || name == "rupture") name = "spin";
                if (name == "dash") name = "step";
                if (name == "cut" || name == "riposte") name = "slash";
                if (name == "pierce" || (name == "slash" && cue.Value == (int)Skill.Spear)) name = "stab";
                if (name == "slash" && cue.Value == (int)Skill.Hammer) name = "spin";
                if (name == "star") name = "ice";
                if (name == Cue.Area && cue.Source == Skill.Frost) name = FrostPresentation.Sound;
                if (name == "skill") name = "mark";
                if (name == "hook" || name == "wake" || name == "echoHit") name = "wave";
                if (name == "crack" || name == "breakGuard") name = "ice";
                Sound(name);
                Present(cue);
            }
            if (Mode != Phase.Battle) { buttons.Clear(); pending = 0; }
        }
        void Present(Cue cue)
        {
            // Consume exactly the fissure that the simulation detonated.
            if (cue.Kind == "rupture")
                for (int i = visuals.Count - 1; i >= 0; --i)
                    if (visuals[i].Kind == "crack" && (visuals[i].From - cue.From).Length < .01f)
                    { visuals.RemoveAt(i); break; }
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
            if (cue.Kind == "stagger" && cue.Owner == Local)
                visuals.RemoveAll(v => v.Owner == Local && (v.Kind == "spin" || v.Kind == "dash" || v.Kind == "slash"));
            visuals.Add(cue);
        }
        V bufferedMove;
        static V Movement(Keyboard keyboard)
        {
            if (keyboard == null) return default;
            bool right = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
            bool left = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
            bool down = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
            bool up = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
            return new V((right ? 1 : 0) - (left ? 1 : 0), (down ? 1 : 0) - (up ? 1 : 0));
        }

        void Update()
        {
            if (leaving || ManualClock) return;
            Resize();
            var mouse = Mouse.current;
            var key = Keyboard.current;
            if (mouse != null)
            {
                var pos = mouse.position.ReadValue();
                pointer = new Vector2(pos.x, Screen.height - pos.y) / scale;
                if (!mouse.leftButton.isPressed) releaseClick = false;
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    for (int i = buttons.Count - 1; i >= 0; i--)
                    {
                        if (!buttons[i].area.Contains(pointer)) continue;
                        var action = buttons[i].click;
                        buttons.Clear(); Sound("pick"); action(); return;
                    }
                }
            }
            if (key?.escapeKey.wasPressedThisFrame == true)
            {
                if (InRoom)
                {
                    paused = !paused; pending = downAtParry = repeatAfterParry = 0; bufferedMove = default; buttons.Clear();
                }
                else if (Mode == Phase.Setup) Exit();
                else if (replacing >= 0) replacing = -1;
                return;
            }
            if (Mode == Phase.Reward && key != null)
            {
                if (Self.Page == RewardPage.Shop && key.rKey.wasPressedThisFrame) { Pick(7); return; }
                if (key.xKey.wasPressedThisFrame && replacing < 0) { Skip(); return; }

                int index = key.digit1Key.wasPressedThisFrame ? 0 : key.digit2Key.wasPressedThisFrame ? 1 : key.digit3Key.wasPressedThisFrame ? 2 : -1;
                if (index >= 0)
                {
                    if (replacing < 0) Pick(index);
                    else if (index < 2) Pick(replacing, (Blades.Active(Self.Offers[replacing].Id) ? 1 : 3) + index);
                }
                return;
            }
            if (!InRoom || paused) return;
            if (waitingForFirstMove && key?.pKey.wasPressedThisFrame == true) { ResetBuild(); return; }

            // A missing device must not stall the simulation or suppress other devices.
            var move = Movement(key);
            if (move.Length > 0) bufferedMove = move;
            Press held = 0;
            if (mouse != null)
            {
                if (!releaseClick && (mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame)) held |= Press.Attack;
                if (mouse.rightButton.wasPressedThisFrame) pending |= Press.Weapon;
            }
            if (key != null)
            {
                if (key.mKey.wasPressedThisFrame) wide = !wide;
                if (key.fKey.wasPressedThisFrame) pending |= Press.Interact;
                if (key.spaceKey.wasPressedThisFrame) pending |= Press.Dodge;
                if (key.eKey.wasPressedThisFrame) { pending |= Press.E; repeatAfterParry |= downAtParry & Press.E; }
                if (key.rKey.wasPressedThisFrame) { pending |= Press.R; repeatAfterParry |= downAtParry & Press.R; }
                if (key.eKey.isPressed) held |= Press.E;
                if (key.rKey.isPressed) held |= Press.R;
            }
            pending |= held;
            if (waitingForFirstMove && move.Length == 0 && pending == 0) { Follow(1); return; }
            // Only the solo adapter dilates simulation time. The authority stays at 60 Hz.
            float afterStop = Time.unscaledTime - parryAt - ParryStop;
            if (afterStop <= 0) return; // inputs above are retained for the counter
            float rate = Mode == Phase.Battle && afterStop > .10f && Time.unscaledTime - slowAt < .115f ? .38f : 1;
            float elapsed = Mathf.Min(Time.unscaledDeltaTime, afterStop);
            accumulated += Mathf.Min(.15f, elapsed) * BladeSession.Hz * rate;
            while (accumulated >= 1 && InRoom)
            {
                var direction = bufferedMove.Length > 0 ? bufferedMove : move;
                var aim = direction.Length > 0 ? direction.Unit : Self.Aim;
                if (mouse != null)
                {
                    var delta = pointer - ScreenPoint(Self.Pos);
                    aim = new V(delta.x, delta.y).Unit;
                }
                // A release and second tap can both happen inside hit stop. Submit the
                // release first so the simulation sees a fresh press on the next tick.
                var retry = repeatAfterParry;
                downAtParry = repeatAfterParry = 0;
                Advance(new Command { Player = Local, Tick = State.Tick + 1, Move = direction, Aim = aim, Buttons = (held | pending) & ~retry });
                bufferedMove = default; pending = retry; accumulated--;
                if (Time.unscaledTime - parryAt < ParryStop)
                {
                    // Don't simulate past contact in a long frame or catch up after hit stop.
                    accumulated %= 1;
                    break;
                }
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
                var stable = GUI.matrix;
                float age = Time.unscaledTime - critAt;
                float parryAge = Time.unscaledTime - parryAt;
                if (!paused && Mode == Phase.Battle && parryAge < .16f)
                {
                    float u = parryAge / .16f;
                    float kick = 3.8f * Mathf.Cos(u * 13) * (1 - u) * (1 - u);
                    GUI.matrix = stable * Matrix4x4.Translate(parryAxis * kick);
                }
                else if (!paused && Mode == Phase.Battle && age >= 0 && age < .16f)
                {
                    float force = 6 * Mathf.Pow(1 - age / .16f, 2);
                    GUI.matrix = stable * Matrix4x4.Translate(new Vector3(Mathf.Sin(age * 119) * force, Mathf.Cos(age * 165) * force, 0));
                }
                else if (!paused && Mode == Phase.Battle && Time.unscaledTime - weightAt < .10f)
                {
                    float u = (Time.unscaledTime - weightAt) * 10;
                    GUI.matrix = stable * Matrix4x4.Translate(recoilAxis * (Mathf.Cos(7 * u) * (1 - u)));
                }
                World();
                GUI.matrix = stable;
                if (InRoom)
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
