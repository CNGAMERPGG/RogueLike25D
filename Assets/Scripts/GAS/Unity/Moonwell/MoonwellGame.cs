using System;
using RogueLike25D.Moonwell;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RogueLike25D.GAS
{
    // Only solo play owns a host. A connected client consumes frames and sends intentions.
    public sealed partial class MoonwellGame : MonoBehaviour, IMoonwellMenu
    {
        MatchHost solo;
        MatchFeed feed;
        MoonwellView view;
        MoonwellAudio audioBus;
        readonly MoonwellInput controls = new MoonwellInput();
        readonly MoonwellImpact impact = new MoonwellImpact();
        readonly CueTimeline timeline = new CueTimeline();
        float accumulated;
        int lastSent;
        Press submitted;
        int[] previousPoints;
        ForgeBuild previousBuild;
        internal bool ManualClock { get; set; }
        internal Snapshot State => feed?.State;
        int Local => feed.Owner;
        Fighter Self => feed?.Self;
        Phase Mode => State == null ? Phase.Setup : State.Phase;
        bool InRoom => Mode == Phase.Battle || Mode == Phase.Cleared;
        internal bool Ready => view.Ready && audioBus.Ready;

        public static void Open()
        {
            Time.timeScale = 1;
            SceneManager.LoadSceneAsync("Moonwell", LoadSceneMode.Single);
        }
        void Awake()
        {
            Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
            view = new MoonwellView(this, impact, timeline.Active);
            view.RestoreDisplay();
            audioBus = new MoonwellAudio(gameObject);
            view.openDojo = OpenDojo;
            Time.timeScale = 1;
            // Setup owns no running host. Start the room only after allocation and weapon choice.
            Array.Clear(view.points, 0, view.points.Length);
        }

        void OnDestroy()
        {
            if (activePad != null && !ManualClock) Cursor.visible = true;
            view?.Practice?.Dispose();
            view?.ReleaseSwordAvatar();
            view?.Dispose();
        }

        public void CancelSetup()
        {
            if (view.remote) return;
            if (view.journey)
            {
                if (view.preBattle)
                {
                    ResetBuild();
                    view.choosingWeapon = true;
                }
                else if (Mode == Phase.Setup) view.choosingWeapon = false;
                return;
            }
            if (previousBuild == null) return;
            if (view.CloseBrowser()) return;
            view.points = previousPoints;
            view.setupBuild = previousBuild;
            StartTrial();
        }

        public void StartTrial()
        {
            if (view.remote) return;
            bool journey = view.journey && view.forgeMode;
            if (journey)
            {
                if (Mode == Phase.Won || Mode == Phase.Lost) { ResetBuild(); return; }
                if (Mode != Phase.Setup || !view.choosingWeapon || view.FreePoints != 0) return;
                view.setupBuild = new ForgeBuild();
                WeaveLoom.BeginJourney(view.setupBuild, view.starterStyle);
                view.saved = new WeaveDraft();
            }
            else
            {
                // Retained for the opt-in catalogue and animation checks only.
                var bars = view.saved.Bars;
                view.setupBuild.Traits = (int[])view.saved.Traits.Clone();
                view.setupBuild.Weave = new WeaveState { Cards = bars[0] };
                view.setupBuild.WeaveArt = new WeaveState { Cards = WeavePlan.ForArt(bars[1], view.setupBuild.Art) };
                view.setupBuild.WeaveStep = new WeaveState { Cards = bars[2] };
                WeaveLoom.Begin(view.setupBuild);
            }
            var host = new MatchHost(ManualClock ? 213 : Guid.NewGuid().GetHashCode());
            if (!host.Join(1, view.points, view.weapon, view.active, view.passive) ||
                (view.forgeMode && !host.EquipForge(1, view.setupBuild)) || !host.Begin()) return;
            Attach(host.Connect(1), host);
            view.preBattle = journey;
            if (Self.Forge != null && (journey || !ManualClock)) ToggleRules(true);
        }

        // Call on the Unity thread once the first complete frame is available.
        public bool BindClient(IMatchClient client) => Attach(client, null);

        bool Attach(IMatchClient client, MatchHost localHost)
        {
            var next = new MatchFeed(client);
            if (!next.Poll()) return false;
            solo = localHost;
            feed = next;
            view.remote = solo == null;
            view.preBattle = false;
            view.rulesOpen = false;
            view.toggleRules = ToggleRules;
            view.paused = view.wide = false;
            NewRoom();
            return true;
        }

        void NewRoom()
        {
            view.CloseTraitShop();
            view.ResetPadMenu();
            view.SetFrame(State, Self);
            view.replacing = -1;
            view.waitingForFirstMove = !view.remote && State.Room == 1;
            view.paused = false;
            impact.Reset();
            controls.Reset();
            accumulated = 0;
            lastSent = -1;
            submitted = 0;
            timeline.Reset();
            view.buttons.Clear();
            view.Follow(1);
            audioBus.Play("learn");
        }

        public bool PurchaseTrait(int bar, int id)
        {
            if (solo == null || !view.shopOpen || !solo.PurchaseTrait(Local, bar, id) || !feed.Poll()) return false;
            view.SetFrame(State, Self);
            if (view.rulesOpen) view.draft.UpdateInventory(Self.Forge);
            audioBus.Play("learn");
            return true;
        }

        void ToggleRules(bool open)
        {
            if (solo == null || !InRoom || Self.Forge == null) return;
            if (open)
            {
                view.BeginRules(Self.Forge);
                view.paused = true;
            }
            else
            {
                view.CancelWeaveDrag();
                var bars = view.draft.Bars;
                if (!solo.EditWeave(Local, bars[0], bars[1], bars[2], view.draft.Traits))
                {
                    view.draft.Warning = "编织未应用，请检查按键起手和衔接。";
                    return;
                }
                if (!feed.Poll()) return;
                view.saved = view.draft.FromLive(Self.Forge);
                view.SetFrame(State, Self);
                view.rulesOpen = view.paused = view.preBattle = false;
            }
            view.buttons.Clear();
            controls.Reset(activePad, !open && Self?.ChargeSlot == 1);
            rumble.Stop();
            accumulated = 0;
        }

        public void ResetBuild()
        {
            if (view.remote) return;
            view.CancelWeaveDrag();
            rumble.Stop();
            view.ResetPadMenu();
            view.CloseTraitShop();
            view.rulesOpen = view.preBattle = view.choosingWeapon = false;
            controls.Reset();
            impact.Reset();
            previousPoints = (int[])view.points.Clone();
            previousBuild = view.setupBuild.Copy();
            view.CloseBrowser();
            solo = null;
            feed = null;
            view.SetFrame(null, null);
            view.paused = view.wide = false;
            timeline.Reset();
            view.buttons.Clear();
            view.replacing = -1;
        }

        void Receive()
        {
            var old = State;
            int previousReward = feed.RewardVersion;
            if (!feed.Poll()) return;
            if (State.Room != old.Room)
            {
                NewRoom();
                if (view.remote && State.Tick > old.Tick) timeline.Advance(State, Feedback, feed.MissedEvents);
                return;
            }
            view.SetFrame(State, Self);
            if (feed.RewardVersion != previousReward)
            {
                view.replacing = -1;
                view.buttons.Clear();
                audioBus.Play("learn");
            }
            if (old.Phase != Mode)
            {
                view.buttons.Clear();
                if (!InRoom) { controls.Reset(); rumble.Stop(); view.paused = false; }
            }
            timeline.Advance(State, Feedback, feed.MissedEvents);
        }

        void Feedback(Cue cue)
        {
            if (activePad != null && InRoom && !view.paused) rumble.Cue(cue, Local, Self);
            bool localParry = impact.Receive(cue, Local);
            if (cue.Kind == "parry" && cue.Owner == Local && !view.remote) controls.Parried(submitted);
            if (cue.Kind != "parry" || localParry) audioBus.PlayCue(cue);
        }

        void Reward(RewardAction action, int index = -1, int slot = -1)
        {
            if (Mode == Phase.Reward && feed.Reward(action, index, slot)) Receive();
        }

        public void Skip() => Reward(RewardAction.Skip);

        public void Pick(int index, int dest = -1)
        {
            if (Mode != Phase.Reward || Self.Chosen || index < 0) return;
            if (Self.Page == RewardPage.Fork)
            {
                if (index < 2) Reward(index == 0 ? RewardAction.Recover : RewardAction.Claim);
                return;
            }
            if (Self.Page == RewardPage.Shop)
            {
                if (index == 7) Reward(RewardAction.Refresh);
                else if (index < 3) Reward(RewardAction.Buy, index);
                else Reward(RewardAction.Train, slot: index - 2);
                return;
            }
            if (Self.Forge != null)
            {
                var build = Self.Forge;
                if (index >= build.Deals.Length) return;
                if (build.Loom != null)
                {
                    var offer = new LoomDeal(build.Deals[index]);
                    if (offer.NeedsChoice && dest < 0) { view.replacing = index; audioBus.Play("pick"); return; }
                    Reward(RewardAction.Forge, index, dest);
                    return;
                }
                if (dest < 0) dest = build.Slot(build.Deals[index] / 100, State.Room);
                if (dest < 0) { view.replacing = index; audioBus.Play("pick"); return; }
                Reward(RewardAction.Forge, index, dest); return;
            }
            if (index >= Self.Offers.Length) return;
            if (dest < 0) dest = BladeSession.SlotFor(Self, Self.Offers[index].Id);
            if (dest < 0) { view.replacing = index; audioBus.Play("pick"); return; }
            Reward(RewardAction.Choose, index, dest);
        }

        bool Send(Command command)
        {
            if (!feed.Send(command)) return false;
            controls.Accepted();
            submitted = command.Buttons;
            lastSent = command.Tick;
            view.waitingForFirstMove = false;
            return true;
        }

        internal void Advance(Command command)
        {
            if (solo == null || !Send(command) || !solo.Step())
                throw new InvalidOperationException("Rejected solo input");
            Receive();
        }

        Command InputForTick(Mouse mouse)
        {
            Vector2? pointerDelta = mouse == null ? (Vector2?)null : view.pointer - view.ScreenPoint(Self.Pos);
            return controls.Build(Self, State.Tick + 1, pointerDelta, State);
        }

        void OnApplicationFocus(bool focused)
        {
            if (ManualClock) return;
            focusLost = !focused;
            if (!focused && view != null)
            {
                rumble.Stop();
                view.CancelWeaveDrag();
                view.CancelPracticeDrag();
                if (view.padMode) PauseLocal(true);
            }
        }

        void Update()
        {
            if (ManualClock || focusLost && !view.remote) return;
            view.Resize();
            if (view.remote) Receive();
            var mouse = Mouse.current;
            var key = Keyboard.current;
            if (key?.f11Key.wasPressedThisFrame == true) { view.ToggleDisplay(); return; }
            DetectDevice(key, mouse);
            if (view.Practice != null) { UpdateDojo(key, mouse); return; }
            if (Mode == Phase.Setup && !view.choosingWeapon && view.journey && !view.remote &&
                key?.tKey.wasPressedThisFrame == true) { OpenDojo(); return; }
            if (activePad != null && HandlePad(activePad)) return;
            if (mouse != null && !view.padMode)
            {
                var pos = mouse.position.ReadValue();
                view.pointer = new Vector2(pos.x, Screen.height - pos.y) / view.scale;
                var left = mouse.leftButton;
                if (!view.shopOpen && view.rulesOpen && (view.HoldingCard || (left.wasPressedThisFrame && view.TakeWeave(view.pointer))))
                {
                    view.TrackWeave(view.pointer);
                    if (key?.escapeKey.wasPressedThisFrame == true) view.CancelWeaveDrag();
                    else if (left.wasReleasedThisFrame)
                    {
                        view.ReleaseWeave(view.pointer);
                        PlayPick();
                    }
                    else if (!left.isPressed) view.CancelWeaveDrag();
                    return;
                }
                if (left.wasPressedThisFrame)
                {
                    bool wasPaused = view.paused;
                    if (view.Click(view.pointer, PlayPick))
                    {
                        if (wasPaused && !view.paused && InRoom) PauseLocal(false);
                        return;
                    }
                }
            }
            if (view.shopOpen)
            {
                if (key?.escapeKey.wasPressedThisFrame == true || key?.bKey.wasPressedThisFrame == true)
                    view.CloseTraitShop();
                return;
            }
            if (Mode == Phase.Setup && view.journey)
            {
                if (key?.escapeKey.wasPressedThisFrame == true) CancelSetup();
                else if (key?.enterKey.wasPressedThisFrame == true) view.AdvanceSetup();
                else if (view.choosingWeapon && key != null)
                {
                    int choice = key.digit1Key.wasPressedThisFrame ? 0 : key.digit2Key.wasPressedThisFrame ? 1 :
                        key.digit3Key.wasPressedThisFrame ? 2 : key.digit4Key.wasPressedThisFrame ? 3 : key.digit5Key.wasPressedThisFrame ? 4 : -1;
                    if (choice >= 0) view.starterStyle = choice;
                }
                return;
            }
            if (view.rulesOpen)
            {
                if (mouse == null && !view.padMode) view.CancelWeaveDrag();
                if (key?.ctrlKey.isPressed == true && key.zKey.wasPressedThisFrame) view.draft.Undo();
                else if (key?.bKey.wasPressedThisFrame == true || key?.enterKey.wasPressedThisFrame == true) ToggleRules(false);
                else if (key?.escapeKey.wasPressedThisFrame == true) BackFromWeave();
                else if (view.waitingForFirstMove && key?.pKey.wasPressedThisFrame == true) ResetBuild();
                return;
            }
            if (InRoom && !view.remote && Self.Forge != null && key?.bKey.wasPressedThisFrame == true)
            { ToggleRules(true); return; }
            if (key?.escapeKey.wasPressedThisFrame == true)
            {
                if (InRoom)
                {
                    PauseLocal(!view.paused);
                }
                else if (Mode == Phase.Setup) CancelSetup();
                else if (view.replacing >= 0) view.replacing = -1;
                return;
            }
            if (Mode == Phase.Reward && !Self.Chosen && key != null)
            {
                if (Self.Page == RewardPage.Shop && key.rKey.wasPressedThisFrame) { Pick(7); return; }
                if (key.xKey.wasPressedThisFrame && view.replacing < 0) { Skip(); return; }

                int index = key.digit1Key.wasPressedThisFrame ? 0 : key.digit2Key.wasPressedThisFrame ? 1 : key.digit3Key.wasPressedThisFrame ? 2 : -1;
                if (index >= 0)
                {
                    if (view.replacing < 0) Pick(index);
                    else if (Self.Forge?.Loom != null && !new LoomDeal(Self.Forge.Deals[view.replacing]).IsWeapon)
                        view.loomTargetBar = index;
                    else if (Self.Forge != null) Pick(view.replacing, index);
                    else if (index < 2) Pick(view.replacing, (Blades.Active(Self.Offers[view.replacing].Id) ? 1 : 3) + index);
                }
                return;
            }
            if (!InRoom || view.paused) return;
            if (view.waitingForFirstMove && key?.pKey.wasPressedThisFrame == true) { ResetBuild(); return; }

            if (key?.mKey.wasPressedThisFrame == true) view.wide = !view.wide;
            controls.Sample(key, mouse, activePad, view.padMode);
            if (Self.Forge != null && mouse?.rightButton.isPressed == true) controls.HoldArt();
            if (view.waitingForFirstMove && !controls.HasInput) { view.Follow(1); return; }

            if (view.remote)
            {
                // A pause menu or local camera effect never changes host time.
                if (lastSent < State.Tick + 1) Send(InputForTick(mouse));
            }
            else
            {
                accumulated += impact.SoloTicks(Mode == Phase.Battle);
                while (accumulated >= 1 && InRoom)
                {
                    Advance(InputForTick(mouse));
                    accumulated--;
                    if (impact.Stopped) { accumulated %= 1; break; }
                }
            }
            if (activePad != null && InRoom && !focusLost) rumble.Tick(activePad, Self);
            view.Follow(1 - Mathf.Exp(-Time.unscaledDeltaTime * 11));
        }

        void PlayPick() => audioBus.Play("pick");

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            view.Resize();
            view.DrawView();
        }
    }
}
