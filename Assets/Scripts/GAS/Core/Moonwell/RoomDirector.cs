using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    // Only the director owns arrival timing. Pending positions are fixed when the warning starts.
    public sealed class RoomDirector
    {
        readonly int seed;
        readonly IReadOnlyList<Fighter> players;
        readonly Func<int> nextId;
        readonly Action<Enemy> spawn;
        V[] pending = Array.Empty<V>();
        public RoomPlan Plan { get; private set; }
        public int Wave { get; private set; }
        public int Delay { get; private set; }
        public V[] CopyArrivals() => (V[])pending.Clone();

        public RoomDirector(int seed, IReadOnlyList<Fighter> players, Func<int> nextId, Action<Enemy> spawn)
        {
            this.seed = seed;
            this.players = players ?? throw new ArgumentNullException(nameof(players));
            this.nextId = nextId ?? throw new ArgumentNullException(nameof(nextId));
            this.spawn = spawn ?? throw new ArgumentNullException(nameof(spawn));
        }

        public void Start(int number)
        {
            if (players.Count == 0) throw new InvalidOperationException("A room needs players");
            Plan = new RoomPlan(number);
            Wave = 1;
            Delay = 0;
            pending = Plan.PlanSpawns(Wave, seed, players);
            Populate();
        }

        // Called by the host only after clearing the current wave.
        public bool QueueNextWave()
        {
            if (Delay != 0 || Wave == 0 || Wave >= Plan.WaveCount) return false;
            pending = Plan.PlanSpawns(++Wave, seed, players);
            Delay = RoomPlan.ArrivalTicks;
            return true;
        }

        public bool TickArrival()
        {
            if (Delay <= 0 || --Delay > 0) return false;
            Populate();
            return true;
        }

        void Populate()
        {
            for (int i = 0; i < pending.Length; i++)
                spawn(Plan.CreateEnemy(Wave, i, nextId(), pending[i], players.Count));
            pending = Array.Empty<V>();
        }

        // Transfer persistent build data. The previous fighter is retired by the session.
        internal static Fighter Enter(Fighter old, int i)
        {
            var f = new Fighter
            {
                Id = old.Id, Forge = old.Forge,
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
            return f;
        }
    }
}
