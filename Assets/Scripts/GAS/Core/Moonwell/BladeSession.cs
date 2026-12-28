using System;
using System.Collections.Generic;
using RogueLike25D.GAS.Core;
using static RogueLike25D.Moonwell.Skill;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession : IBladeSession
    {
        public const int Hz = 60, LastRoom = 20;
        public static bool SkillRoom(int number) => number > 0 && number < LastRoom && (number % 5 == 0 || number == LastRoom - 1);
        const float Dt = 1f / Hz;
        internal readonly List<Fighter> players = new List<Fighter>();
        internal readonly List<Enemy> enemies = new List<Enemy>();
        readonly List<Shot> shots = new List<Shot>();
        readonly List<Cue> cues = new List<Cue>();
        readonly Dictionary<int, Command> commands = new Dictionary<int, Command>();
        readonly Dictionary<int, Press> previous = new Dictionary<int, Press>();
        readonly int seed;
        uint random;
        int tick, room, nextId = 100, wave, waveDelay;
        public const int ArrivalTicks = 78;
        V[] arrivals = Array.Empty<V>();
        Phase phase;

        public BladeSession(int seed) { this.seed = seed; random = unchecked((uint)seed); }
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
                Wave = wave,
                WaveDelay = waveDelay,
                Arrivals = (V[])arrivals.Clone(),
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
               allocation == null || allocation.Length != 9 || allocation[7] != 0 || allocation[8] != 0 || active >= Frost || passive >= Frost || !Blades.Weapon(weapon) || !Blades.Active(active) || !Blades.Passive(passive)) return false;
            int sum = 0;
            foreach (int i in allocation) { if (i < 0 || i > 10) return false; sum += i; }
            if (sum != Blades.Budget) return false;
            var f = new Fighter { Points = (int[])allocation.Clone(), Id = owner, Slots = new[] { weapon, active, None, passive, None } };
            f.Levels[(int)active] = f.Levels[(int)passive] = 1;
            var attributes = new GameplayAttributeSet();
            for (int i = 0; i < 9; i++)
            {
                attributes.Define(Blades.Keys[i], Blades.Value(i, allocation[i]));
                f.Stats[i] = attributes.Get(Blades.Keys[i]);
            }
            f.Hp = f.HpMax = f.Stats[3];
            players.Add(f); previous.Add(owner, 0);
            return true;
        }
        public bool Begin()
        {
            if (phase != Phase.Setup || players.Count == 0) return false;
            players.Sort((a, b) => a.Id.CompareTo(b.Id));
            NextRoom(); return true;
        }

        // Six equally populated regions. Rotate through authored anchors within each region.
        static readonly V[][] Regions = {
            new[]{ Court.Map(202,351), Court.Map(293,414), Court.Map(305,343) },
            new[]{ Court.Map(517,213), Court.Map(802,239), Court.Map(684,380) },
            new[]{ Court.Map(1140,244), Court.Map(1430,340), Court.Map(1390,193) },
            new[]{ Court.Map(260,585), Court.Map(478,727), Court.Map(160,735) },
            new[]{ Court.Map(600,578), Court.Map(985,522), Court.Map(690,500) },
            new[]{ Court.Map(1373,473), Court.Map(1440,577), Court.Map(1156,753) }
        };
        public static int WaveCount(int floor) => floor == LastRoom ? 1 : floor >= 13 ? 3 : 2;
        static int WaveSize(int floor, int index)
        {
            if (floor >= 13) return floor >= 16 && index == 3 ? 4 : 3;
            return floor >= 10 || (floor >= 7 && index == 2) ? 4 : 3;
        }
        int Sector(int slot) => (room + (slot == 3 ? 3 : 2 * slot) + wave - 2) % 6;
        void PlanWave()
        {
            if (room == LastRoom) { arrivals = new[] { Court.Map(836, 302) }; return; }
            arrivals = new V[WaveSize(room, wave)];
            for (int i = 0; i < arrivals.Length; i++)
            {
                int region = Sector(i);
                var anchors = Regions[region];
                int first = (int)(((uint)seed + (uint)(room / 3 + 2 * region + room + (wave == 3 ? 1 : 0))) % 3);
                float best = -1;
                for (int j = 0; j < anchors.Length; j++)
                {
                    var p = anchors[(first + j) % anchors.Length];
                    float safe = 185;
                    foreach (var f in players) if (f.Hp > 0) safe = Math.Min(safe, (p - f.Pos).Length);
                    if (safe > best) { best = safe; arrivals[i] = p; }
                }
            }
        }
        void Populate()
        {
            bool boss = room == LastRoom;
            float progress = Math.Min(1, (room - 1) / (LastRoom - 2f));
            int stage = Math.Min(6, 1 + (room - 1) / 3);
            for (int i = 0; i < arrivals.Length; i++)
            {
                int region = boss ? 0 : Sector(i);
                bool ranged = !boss && (i == (room + wave) % 3 || (i == 3 && room >= 10 && wave == WaveCount(room)));
                var pos = arrivals[i];
                float hp = (boss ? 7100 : (ranged ? 165 : 205) * (1 + .6f * progress)) * (1 + .65f * (players.Count - 1));
                enemies.Add(new Enemy
                {
                    Id = nextId++,
                    Pos = pos,
                    Sector = region,
                    Cycle = boss ? 0 : room + region,
                    Alert = true,
                    ContactLock = wave > 1 ? .55f : 0,
                    Stage = stage,
                    Ranged = ranged,
                    Boss = boss,
                    Hp = hp,
                    HpMax = hp,
                    Speed = boss ? 115 : (ranged ? 86 : 97) * (1 + .15f * progress),
                    Damage = boss ? 1.5f : 1,
                    Cooldown = boss ? .46f : (wave > 1 ? .42f : 0) + .5f - .064f * (stage - 1) + .05f * (region % 5)
                });
            }
            arrivals = Array.Empty<V>();
        }
        void NextRoom()
        {
            room++; wave = 1; waveDelay = 0; phase = Phase.Battle;
            nextMelee = nextRanged = nextWindup = 0;
            shots.Clear(); crescents.Clear(); enemies.Clear(); zones.Clear(); commands.Clear(); cues.Clear();
            for (int i = 0; i < players.Count; i++)
            {
                var old = players[i];
                var f = new Fighter
                {
                    Id = old.Id,
                    Slots = old.Slots,
                    Levels = old.Levels,
                    Stats = old.Stats,
                    Points = old.Points,
                    Boons = old.Boons,
                    DryRolls = old.DryRolls,
                    DraftWait = old.DraftWait,
                    LastDraft = old.LastDraft,
                    OlderDraft = old.OlderDraft,
                    LastUpgrade = old.LastUpgrade,
                    LastShelf = old.LastShelf,
                    OlderShelf = old.OlderShelf,
                    Gold = old.Gold,
                    Shield = old.NextShield ? 1 : 0,
                    ShieldTime = old.NextShield ? 12 : 0,
                    HpMax = old.HpMax,
                    ArmorCharge = old.ArmorCharge,
                    DrainCharge = old.DrainCharge,
                    RegenCharge = old.RegenCharge,
                    Kills = old.Kills,
                    Fury = old.Fury,
                    Fast = 3,
                    Pos = Court.Map(836 + (i % 2 == 0 ? -1 : 1) * (i == 0 ? 0 : 49), 685 - (i / 2) * 52)
                };
                f.Hp = Math.Min(old.HpMax, old.Hp <= 0 ? 2 : old.Hp);
                players[i] = f; previous[f.Id] = 0;
            }
            PlanWave(); Populate();
            foreach (var f in players) RestartTracking(f);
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
                        f.Pos = Court.Move(f.Pos, move * (Math.Max(255, f.Stats[6]) * Dt));
                        f.Stride += (f.Pos - old).Length;
                        f.Moving = move.Length > 0;
                        if (f.Moving) f.Facing = move;
                        if ((edge & Press.Interact) != 0 && (f.Pos - Court.Shrine).Length <= Court.Reach) activate = true;
                    }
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
            if (waveDelay > 0)
            {
                if (!players.Exists(f => f.Hp > 0)) { phase = Phase.Lost; return; }
                if (--waveDelay == 0)
                {
                    Populate();
                    Emit("room", Court.Shrine);
                }
                return;
            }
            foreach (var e in enemies) if (e.Hp > 0) Think(e);
            TickShots();
            Contacts();
            foreach (var f in players) Observe(f);
            enemies.RemoveAll(e => e.Hp <= 0);
            if (!players.Exists(f => f.Hp > 0)) { phase = Phase.Lost; return; }
            if (enemies.Count != 0) return;
            shots.Clear(); zones.Clear(); crescents.Clear();
            if (wave < WaveCount(room))
            {
                wave++; waveDelay = ArrivalTicks; PlanWave();
                Emit("warn", Court.Shrine);
                return;
            }
            if (room == LastRoom) { phase = Phase.Won; Emit("learn", players[0].Pos); return; }
            phase = Phase.Cleared;
            foreach (var f in players)
            {
                f.Stagger = f.Debt = f.SpinTime = f.AttackTime = f.Charge = f.HitFlash = f.Dash = f.Guard = f.Return = f.Scale = 0;
                f.Winding = false; f.ArtTime = f.BasicLength = f.ChainWindow = 0; f.Buffered = 0;
                f.Spin = 0; f.ChargeSlot = -1;
            }
            Emit("learn", Court.Shrine);
        }

        Offer[] Deal(Fighter f)
        {
            var result = new List<Offer>();
            // One opportunity to improve an equipped skill, plus open draws even at full slots.
            var upgrades = new List<Skill>();
            for (int i = 1; i < 5; i++) if (f.Slots[i] != None && f.Rank(f.Slots[i]) < RankCap(room)) upgrades.Add(f.Slots[i]);
            if (upgrades.Count > 0)
            {
                if (upgrades.Count > 1) upgrades.Remove(f.LastUpgrade);
                var id = upgrades[Roll(upgrades.Count)];
                f.LastUpgrade = id;
                result.Add(new Offer(id, f.Rank(id) + 1));
            }
            var bag = new List<Skill>();
            for (int n = 1; n < Blades.Names.Length; n++)
            {
                var id = (Skill)n;
                if (Array.IndexOf(f.Slots, id) >= 0) continue;
                if ((f.LastDraft & (1UL << n)) != 0 || (f.OlderDraft & (1UL << n)) != 0) continue;
                if (room < 6 && id >= Frost) continue;
                if (room < 7 && (id == Hunt || id == Lightning && f.Rank(Hunt) > 0)) continue;
                int weight = Blades.Weapon(id) ? 4 : 3;
                if (n == 4 || n == 5 || n == 9 || n == 10 || n == 16 || n == 17) weight = 1 + room / 4;
                if (id >= Frost) weight = 5;
                if (Blades.Active(id) && f.Slots[2] == None || Blades.Passive(id) && f.Slots[4] == None) weight *= 2;
                for (int j = 0; j < weight; j++) bag.Add(id);
            }
            f.OlderDraft = f.LastDraft;
            f.LastDraft = 0;
            while (result.Count < 3)
            {
                // The first midgame draft slot introduces a new mechanic when possible.
                var fresh = room >= 6 && room <= 14 && f.LastDraft == 0 ? bag.FindAll(x => x >= Frost) : null;
                var source = fresh != null && fresh.Count > 0 ? fresh : bag;
                Skill id = source[Roll(source.Count)];
                f.LastDraft |= 1UL << (int)id;
                bag.RemoveAll(x => x == id);
                if (Blades.Weapon(id)) bag.RemoveAll(Blades.Weapon);
                int rank = 1;
                if (!Blades.Weapon(id))
                    for (int j = 1; j < RankCap(room) - 1; j++) if (Roll(100) < Math.Min(80, room * 4)) rank++;
                result.Add(new Offer(id, rank));
            }
            // Keep the guaranteed upgrade in slot one.
            return result.ToArray();
        }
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
            if (f == null || f.Chosen || f.Page != RewardPage.Skills || offer >= f.Offers.Length) return false;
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
            if (room % 3 == 0 && f.Page != RewardPage.Shop) { OpenShop(f); return true; }
            f.Chosen = true;
            if (players.TrueForAll(x => x.Chosen)) NextRoom();
            return true;
        }
        static float Down(float value) => Math.Max(0, value - Dt);
    }
}
