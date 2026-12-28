using System;
using System.Collections.Generic;
using RogueLike25D.GAS.Core;
using static RogueLike25D.Moonwell.Skill;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession : IBladeSession
    {
        public const int Hz = 60, LastRoom = 10;
        const float Dt = 1f / Hz;
        internal readonly List<Fighter> players = new List<Fighter>();
        internal readonly List<Enemy> enemies = new List<Enemy>();
        readonly List<Shot> shots = new List<Shot>();
        readonly List<Cue> cues = new List<Cue>();
        readonly Dictionary<int, Command> commands = new Dictionary<int, Command>();
        readonly Dictionary<int, Press> previous = new Dictionary<int, Press>();
        readonly int seed;
        uint random;
        int tick, room, nextId = 100;
        Phase phase;

        public BladeSession(int seed) { this.seed = seed; random = unchecked((uint)seed); }
        int Roll(int n) { random = unchecked(random * 1664525u + 1013904223u); return (int)((random >> 8) % (uint)n); }
        internal void Emit(string kind, V from, V to = default, float value = 0, int owner = 0)
        {
            cues.Add(new Cue { Kind = kind, From = from, To = to, Value = value, Owner = owner, Tick = tick });
        }
        public Snapshot Read()
        {
            var s = new Snapshot
            {
                Tick = tick,
                Room = room,
                Seed = seed,
                Phase = phase,
                Players = new Fighter[players.Count],
                Enemies = new Enemy[enemies.Count],
                Shots = shots.ToArray(),
                Events = cues.ToArray()
            };
            for (int i = 0; i < players.Count; i++) s.Players[i] = players[i].Copy();
            for (int i = 0; i < enemies.Count; i++) s.Enemies[i] = enemies[i].Copy();
            return s;
        }

        public bool Join(int owner, int[] allocation, Skill weapon, Skill active, Skill passive)
        {
            if (phase != Phase.Setup || owner < 1 || owner > 99 || players.Count >= 4 || previous.ContainsKey(owner) ||
               allocation == null || allocation.Length != 9 || !Blades.Weapon(weapon) || !Blades.Active(active) || !Blades.Passive(passive)) return false;
            int sum = 0;
            foreach (int i in allocation) { if (i < 0 || i > 10) return false; sum += i; }
            if (sum != Blades.Budget) return false;
            var f = new Fighter { Id = owner, Slots = new[] { weapon, active, None, passive, None } };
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

        // Each row is a finite encounter. Positive entries are guards, negative entries are casters.
        static readonly int[][] Encounters ={
            new[]{1,2,3},new[]{1,3,-4},new[]{2,-3,4,5},new[]{1,-2,4,6,-7},
            new[]{2,3,-4,5,7,-8},new[]{1,-3,4,5,-6,8},
            new[]{1,2,-4,5,-6,7,8},new[]{1,-2,3,-4,5,6,-7,8},
            new[]{1,2,-3,4,-5,6,7,-8,9},new[]{10}
        };
        static readonly V[] Spawn ={default,new V(433,635),new V(322,351),new V(674,485),new V(735,257),
            new V(957,467),new V(1050,317),new V(1274,668),new V(1461,283),new V(966,734),new V(997,397)};
        void NextRoom()
        {
            room++; phase = Phase.Battle;
            shots.Clear(); enemies.Clear(); zones.Clear(); commands.Clear(); cues.Clear();
            for (int i = 0; i < players.Count; i++)
            {
                var old = players[i];
                var f = new Fighter
                {
                    Id = old.Id,
                    Slots = old.Slots,
                    Levels = old.Levels,
                    Stats = old.Stats,
                    HpMax = old.HpMax,
                    Kills = old.Kills,
                    Fury = old.Fury,
                    Fast = 3,
                    Pos = new V(room == LastRoom ? 595 : 219 + i * 37, room == LastRoom ? 455 + i * 40 : 717 - i * 28)
                };
                f.Hp = Math.Min(old.HpMax, Math.Max(old.Hp, room == 1 ? old.HpMax : old.HpMax * .2f) + (room == 1 ? 0 : .22f * old.HpMax));
                players[i] = f; previous[f.Id] = 0;
            }
            foreach (int index in Encounters[room - 1])
            {
                bool ranged = index < 0, boss = room == LastRoom;
                float hp = (boss ? 3500 : (131 + room * 31) * (ranged ? .79f : 1)) * (1 + .65f * (players.Count - 1));
                enemies.Add(new Enemy
                {
                    Id = nextId++,
                    Pos = Spawn[Math.Abs(index)],
                    Ranged = ranged,
                    Boss = boss,
                    Hp = hp,
                    HpMax = hp,
                    Speed = boss ? 77 : (ranged ? 63 : 75) + room * 3,
                    Damage = boss ? 45 : (ranged ? 9 : 15) + room * 1.65f,
                    Cooldown = .45f
                });
            }
            Emit("room", players[0].Pos);
        }
        public bool Submit(int owner, Command input)
        {
            if (phase != Phase.Battle || input.Player != owner || input.Tick != tick + 1 || !previous.ContainsKey(owner) ||
                commands.ContainsKey(owner) || !input.Move.Valid || !input.Aim.Valid || ((int)input.Buttons & ~31) != 0) return false;
            commands.Add(owner, input); return true;
        }
        public void Step()
        {
            if (phase != Phase.Battle) return;
            tick++; cues.Clear();
            foreach (var f in players)
            {
                commands.TryGetValue(f.Id, out var cmd);
                if (f.Hp > 0) Control(f, cmd, cmd.Buttons & ~previous[f.Id]);
                previous[f.Id] = cmd.Buttons;
            }
            commands.Clear();
            TickZones();
            foreach (var e in enemies) if (e.Hp > 0) Think(e);
            TickShots();
            enemies.RemoveAll(e => e.Hp <= 0);
            if (!players.Exists(f => f.Hp > 0)) { phase = Phase.Lost; return; }
            if (enemies.Count != 0) return;
            shots.Clear(); zones.Clear();
            if (room == LastRoom) { phase = Phase.Won; Emit("learn", players[0].Pos); return; }
            phase = Phase.Reward;
            foreach (var f in players) { f.Debt = 0; f.ChargeSlot = -1; f.Offers = Deal(f); }
            Emit("draw", players[0].Pos);
        }

        Offer[] Deal(Fighter f)
        {
            var result = new List<Offer>();
            // One opportunity to improve an equipped skill, plus open draws even at full slots.
            var upgrades = new List<Skill>();
            for (int i = 1; i < 5; i++) if (f.Slots[i] != None && f.Rank(f.Slots[i]) < Blades.MaxRank) upgrades.Add(f.Slots[i]);
            if (upgrades.Count > 0)
            {
                var id = upgrades[Roll(upgrades.Count)];
                result.Add(new Offer(id, f.Rank(id) + 1));
            }
            var bag = new List<Skill>();
            for (int n = 1; n <= 24; n++)
            {
                var id = (Skill)n;
                if (Array.IndexOf(f.Slots, id) >= 0) continue;
                int weight = Blades.Weapon(id) ? 4 : 3;
                if (n == 4 || n == 5 || n == 9 || n == 10 || n == 16 || n == 17) weight = 1 + room / 2;
                if (Blades.Active(id) && f.Slots[2] == None || Blades.Passive(id) && f.Slots[4] == None) weight *= 2;
                for (int j = 0; j < weight; j++) bag.Add(id);
            }
            while (result.Count < 3)
            {
                Skill id = bag[Roll(bag.Count)]; bag.RemoveAll(x => x == id);
                if (Blades.Weapon(id)) bag.RemoveAll(Blades.Weapon);
                int rank = 1;
                if (!Blades.Weapon(id))
                    for (int j = 0; j < 3; j++) if (Roll(100) < Math.Max(0, (room - 2) * 10)) rank++;
                result.Add(new Offer(id, rank));
            }
            int at = Roll(3); var swap = result[0]; result[0] = result[at]; result[at] = swap;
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
            if (f == null || f.Chosen) return false;
            var card = f.Offers[offer];
            int dest = SlotFor(f, card.Id);
            if (dest >= 0 ? slot != dest : Blades.Active(card.Id) ? slot != 1 && slot != 2 : slot != 3 && slot != 4) return false;
            if (slot > 0) { f.Levels[(int)f.Slots[slot]] = 0; f.Levels[(int)card.Id] = card.Rank; }
            f.Slots[slot] = card.Id; f.Chosen = true;
            if (players.TrueForAll(x => x.Chosen)) NextRoom();
            return true;
        }
        static float Down(float value) => Math.Max(0, value - Dt);
    }
}
