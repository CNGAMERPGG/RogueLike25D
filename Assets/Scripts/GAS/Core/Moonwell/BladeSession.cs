using System;
using System.Collections.Generic;
using static RogueLike25D.Moonwell.Skill;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession : IBladeSession
    {
        public const int Hz = CombatClock.Hz, LastRoom = RoomPlan.LastRoom;
        public const int ArrivalTicks = RoomPlan.ArrivalTicks;
        public static bool SkillRoom(int number) => RoomPlan.IsSkillRoom(number);
        public static int WaveCount(int floor) => RoomPlan.CountWaves(floor);
        const float Dt = CombatClock.Step;
        internal readonly List<Fighter> players = new List<Fighter>();
        internal readonly List<Enemy> enemies = new List<Enemy>();
        readonly List<Shot> shots = new List<Shot>();
        readonly List<Cue> cues = new List<Cue>();
        readonly Dictionary<int, Command> commands = new Dictionary<int, Command>();
        readonly Dictionary<int, Press> previous = new Dictionary<int, Press>();
        readonly int seed;
        uint random;
        int tick, nextId = 100;
        int AllocateId() => nextId++;
        readonly RoomDirector rooms;
        int room => rooms.Plan.Number;
        Phase phase;
        internal Phase CurrentPhase => phase;
        internal int CurrentRoom => room;
        internal Cue[] CopyEvents() => cues.ToArray();

        public static V Waypoint(V pos, V goal, float radius) => CourtNavigation.Waypoint(pos, goal, radius);
        internal static int Budget(int stage, bool ranged) => EnemyTactics.Budget(stage, ranged);

        readonly WeaponCombat weapons;
        readonly EnemyTactics tactics;
        readonly CombatRules combat;
        public BladeSession(int seed)
        {
            this.seed = seed; random = unchecked((uint)seed);
            rooms = new RoomDirector(seed, players, AllocateId, enemies.Add);
            combat = new CombatRules(players, enemies, Roll, (a, b) => Court.Clear(a, b), Emit);
            weapons = new WeaponCombat(enemies, combat, Emit, DashTo, Push, LaunchWave);
            tactics = new EnemyTactics(players, enemies, combat, Roll, Emit, Fire);
            spellActions = new SessionSpellActions(this);
        }
        int Roll(int n) { random = unchecked(random * 1664525u + 1013904223u); return (int)((random >> 8) % (uint)n); }
        internal void Emit(string kind, V from, V to = default, float value = 0, int owner = 0, int step = 0)
        {
            cues.Add(new Cue { Kind = kind, ChainStep = step, From = from, To = to, Value = value, Owner = owner, Tick = tick });
        }
        public Snapshot Read()
        {
            var s = new Snapshot
            {
                Tick = tick,
                Room = room,
                Wave = rooms.Wave,
                WaveDelay = rooms.Delay,
                Arrivals = rooms.CopyArrivals(),
                Seed = seed,
                Phase = phase,
                Players = new Fighter[players.Count],
                Enemies = new Enemy[enemies.Count],
                Shots = shots.ToArray(),
                Waves = crescents.ConvertAll(c => c.Shape).ToArray(),
                Events = cues.ToArray()
            };
            for (int i = 0; i < players.Count; i++) s.Players[i] = players[i].Copy();
            for (int i = 0; i < enemies.Count; i++) s.Enemies[i] = enemies[i].Copy();
            return s;
        }

        public bool Join(int owner, int[] allocation, Skill weapon, Skill active, Skill passive)
        {
            if (phase != Phase.Setup || owner < 1 || owner > 99 || players.Count >= 4 || previous.ContainsKey(owner) ||
               allocation == null || allocation.Length != 9 || allocation[7] != 0 || allocation[8] != 0 ||
               !SkillCatalog.CanStart(weapon, SkillKind.Weapon) || !SkillCatalog.CanStart(active, SkillKind.Active) ||
               !SkillCatalog.CanStart(passive, SkillKind.Passive)) return false;
            int sum = 0;
            foreach (int i in allocation) { if (i < 0 || i > 10) return false; sum += i; }
            if (sum != Blades.Budget) return false;
            var f = new Fighter { Points = (int[])allocation.Clone(), Id = owner, Slots = new[] { weapon, active, None, passive, None } };
            f.Levels[(int)active] = f.Levels[(int)passive] = 1;
            CombatAttributes.Initialize(f);
            players.Add(f); previous.Add(owner, 0);
            return true;
        }
        public bool Begin()
        {
            if (phase != Phase.Setup || players.Count == 0) return false;
            players.Sort((a, b) => a.Id.CompareTo(b.Id));
            NextRoom(); return true;
        }

        void NextRoom()
        {
            phase = Phase.Battle;
            shots.Clear(); crescents.Clear(); enemies.Clear(); zones.Clear(); commands.Clear(); cues.Clear();
            for (int i = 0; i < players.Count; i++)
            {
                var f = RoomDirector.Enter(players[i], i);
                players[i] = f; previous[f.Id] = 0;
            }
            BeginForgeRoom();
            rooms.Start(room + 1);
            tactics.BeginRoom();
            Emit("room", players[0].Pos);
        }
        public bool Submit(int owner, Command input)
        {
            if ((phase != Phase.Battle && phase != Phase.Cleared) || input.Player != owner || input.Tick != tick + 1 || !previous.ContainsKey(owner) ||
                commands.ContainsKey(owner) || !input.Move.Valid || !input.Aim.Valid || ((int)input.Buttons & ~63) != 0) return false;
            commands.Add(owner, input); return true;
        }
        public void Step()
        {
            if (phase != Phase.Battle && phase != Phase.Cleared) return;
            tick++; cues.Clear();
            bool activate = false;
            foreach (var f in players)
            {
                commands.TryGetValue(f.Id, out var cmd);
                if (f.Hp > 0)
                {
                    var edge = cmd.Buttons & ~previous[f.Id];
                    if (phase == Phase.Cleared)
                    {
                        var move = cmd.Move.Unit;
                        var old = f.Pos;
                        f.Pos = Court.Move(f.Pos, move * (Math.Max(255, f.StatValue(Stat.Speed)) * Dt));
                        f.Stride += (f.Pos - old).Length;
                        f.Moving = move.Length > 0;
                        if (f.Moving) f.Facing = move;
                        if ((edge & Press.Interact) != 0 && (f.Pos - Court.Shrine).Length <= Court.Reach) activate = true;
                    }
                    else if (f.Forge != null) forge[f.Id].Tick(cmd, edge);
                    else Control(f, cmd, edge);
                }
                previous[f.Id] = cmd.Buttons;
            }
            commands.Clear();
            if (phase == Phase.Cleared)
            {
                if (activate)
                {
                    phase = Phase.Reward;
                    foreach (var f in players) OpenReward(f);
                    Emit("draw", Court.Shrine);
                }
                return;
            }
            TickWaves();
            TickZones();
            if (rooms.Delay > 0)
            {
                if (!players.Exists(f => f.Hp > 0)) { phase = Phase.Lost; return; }
                if (rooms.TickArrival()) Emit("room", Court.Shrine);
                return;
            }
            BeforeForgeAI();
            tactics.Tick(tick);
            AfterForgeAI();
            TickShots();
            Contacts();
            foreach (var fighter in forge.Values) fighter.Feedback();
            tactics.Observe(cues);
            enemies.RemoveAll(e => e.Hp <= 0);
            if (!players.Exists(f => f.Hp > 0)) { phase = Phase.Lost; return; }
            if (enemies.Count != 0) return;
            shots.Clear(); zones.Clear(); crescents.Clear();
            if (rooms.QueueNextWave())
            {
                Emit("warn", Court.Shrine);
                return;
            }
            if (rooms.Plan.Boss) { phase = Phase.Won; Emit("learn", players[0].Pos); return; }
            phase = Phase.Cleared;
            foreach (var f in players)
            {
                f.WatchDodge = false;
                f.PerfectGuardTicks = 0;
                f.Stagger = f.Debt = f.SpinTime = f.AttackTime = f.Charge = f.HitFlash = f.Dash = f.Guard = f.Return = f.Scale = 0;
                f.Winding = false; f.ArtTime = f.BasicLength = f.ChainWindow = 0; f.Buffered = 0;
                f.Spin = 0; f.ChargeSlot = -1;
            }
            Emit("learn", Court.Shrine);
        }

        Offer[] Deal(Fighter f) => SkillDraft.Deal(f, room, Roll);
        public static int SlotFor(Fighter f, Skill id)
        {
            if (Blades.Weapon(id)) return 0;
            int existing = Array.IndexOf(f.Slots, id);
            if (existing >= 0) return existing;
            int start = Blades.Active(id) ? 1 : 3;
            return f.Slots[start] == None ? start : f.Slots[start + 1] == None ? start + 1 : -1;
        }
        public bool Choose(int owner, int revision, int offer, int slot)
        {
            if (phase != Phase.Reward || revision != room || offer < 0 || offer > 2) return false;
            var f = players.Find(x => x.Id == owner);
            if (f == null || f.Chosen || f.Forge != null || f.Page != RewardPage.Skills || offer >= f.Offers.Length) return false;
            var card = f.Offers[offer];
            int dest = SlotFor(f, card.Id);
            if (dest >= 0 ? slot != dest : Blades.Active(card.Id) ? slot != 1 && slot != 2 : slot != 3 && slot != 4) return false;
            if (slot > 0) { f.Levels[(int)f.Slots[slot]] = 0; f.Levels[(int)card.Id] = card.Rank; }
            f.Slots[slot] = card.Id;
            return Complete(f);
        }
        public bool Skip(int owner, int revision)
        {
            if (phase != Phase.Reward || revision != room) return false;
            var f = players.Find(p => p.Id == owner);
            return f != null && !f.Chosen && Complete(f);
        }
        bool Complete(Fighter f)
        {
            if (rooms.Plan.Shop && f.Page != RewardPage.Shop) { OpenShop(f); return true; }
            f.Chosen = true;
            if (players.TrueForAll(x => x.Chosen)) NextRoom();
            return true;
        }
        static float Down(float value) => CombatClock.Down(value);
    }
}
