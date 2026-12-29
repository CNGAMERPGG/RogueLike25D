using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    // In-process authority and reference transport. Only the host chooses IDs and steps time.
    public sealed class MatchHost : IMatchSetup
    {
        readonly BladeSession session;
        readonly Dictionary<int, Seat> seats = new Dictionary<int, Seat>();
        // Bounded history for clients that render less frequently than the authority steps.
        const int HistoryTicks = BladeSession.Hz;
        readonly Queue<(long revision, int room, Cue[] cues)> history = new Queue<(long, int, Cue[])>();
        long revision;

        public MatchHost(int seed) : this(new BladeSession(seed)) { }
        internal MatchHost(BladeSession session) { this.session = session; }

        public bool Join(int owner, int[] allocation, Skill weapon, Skill active, Skill passive)
        {
            if (!session.Join(owner, allocation, weapon, active, passive)) return false;
            seats.Add(owner, new Seat(this, owner));
            return true;
        }

        public bool EquipForge(int owner, ForgeBuild build) => session.EquipForge(owner, build);

        // Local authority edit. No simulation step or reward is spent while the menu is open.
        public bool PurchaseTrait(int owner, int bar, int id)
        {
            if (!session.PurchaseTrait(owner, bar, id)) return false;
            revision++;
            return true;
        }

        public bool EditRules(int owner, ForgeRule[] rules)
        {
            if (!session.EditRules(owner, rules)) return false;
            revision++;
            return true;
        }

        public bool EditWeave(int owner, WeaveCard[] cards)
        {
            if (!session.EditWeave(owner, cards)) return false;
            revision++;
            return true;
        }

        public bool EditWeave(int owner, WeaveCard[] left, WeaveCard[] right, WeaveCard[] dash)
        {
            if (!session.EditWeave(owner, left, right, dash)) return false;
            revision++;
            return true;
        }

        public bool EditWeave(int owner, WeaveCard[] left, WeaveCard[] right, WeaveCard[] dash, int[] traits)
        {
            if (!session.EditWeave(owner, left, right, dash, traits)) return false;
            revision++;
            return true;
        }

        public bool Begin()
        {
            if (!session.Begin()) return false;
            revision++;
            return true;
        }

        // The transport must select the seat from the authenticated connection, never a packet.
        public IMatchClient Connect(int owner)
        {
            if (!seats.TryGetValue(owner, out var seat)) throw new ArgumentException("Unknown participant", nameof(owner));
            return seat;
        }

        public bool Step()
        {
            if (session.CurrentPhase != Phase.Battle && session.CurrentPhase != Phase.Cleared) return false;
            session.Step();
            revision++;
            while (history.Count > 0 && history.Peek().revision < revision - HistoryTicks) history.Dequeue();
            var events = session.CopyEvents();
            if (events.Length > 0) history.Enqueue((revision, session.CurrentRoom, events));
            return true;
        }

        Cue[] Missed(long after, Snapshot state)
        {
            if (after <= 0 || after >= revision - 1) return Array.Empty<Cue>();
            List<Cue> result = null;
            foreach (var entry in history)
            {
                if (entry.revision <= after || entry.room != state.Room || entry.cues[0].Tick >= state.Tick) continue;
                if (result == null) result = new List<Cue>();
                result.AddRange(entry.cues);
            }
            return result == null ? Array.Empty<Cue>() : result.ToArray();
        }

        sealed class Seat : IMatchClient
        {
            readonly MatchHost host;
            int rewardVersion;
            public int Owner { get; }

            internal Seat(MatchHost host, int owner) { this.host = host; Owner = owner; }

            public bool TryRead(long afterRevision, out MatchFrame frame)
            {
                frame = default;
                if (host.revision == 0 || afterRevision >= host.revision) return false;
                var snapshot = host.session.Read();
                snapshot.Seed = 0;
                foreach (var player in snapshot.Players)
                {
                    player.LastDraft = player.OlderDraft = default;
                    player.LastShelf = player.OlderShelf = 0;
                    if (player.Id == Owner) continue;
                    if (player.Forge != null) player.Forge.Deals = Array.Empty<int>();
                    player.Offers = Array.Empty<Offer>();
                    player.Choices = Array.Empty<Blessing>();
                    player.BonusGold = player.Sold = 0;
                    player.Prize = default;
                }
                frame = new MatchFrame
                {
                    Revision = host.revision,
                    RewardVersion = rewardVersion,
                    State = snapshot,
                    MissedEvents = host.Missed(afterRevision, snapshot)
                };
                return true;
            }

            public bool Send(Command input) => host.session.Submit(Owner, input);

            public bool Send(RewardCommand reward)
            {
                if (reward.Version != rewardVersion || !Apply(reward)) return false;
                // Settlement is paused. Each owner can commit independently at the same simulation tick.
                rewardVersion++;
                host.revision++;
                return true;
            }

            bool Apply(RewardCommand r)
            {
                var s = host.session;
                switch (r.Action)
                {
                    case RewardAction.Forge: return s.ForgePick(Owner, r.Room, r.Index, r.Slot);
                    case RewardAction.Skip: return s.Skip(Owner, r.Room);
                    case RewardAction.Recover: return s.Claim(Owner, r.Room, true);
                    case RewardAction.Claim: return s.Claim(Owner, r.Room, false);
                    case RewardAction.Choose: return s.Choose(Owner, r.Room, r.Index, r.Slot);
                    case RewardAction.Buy: return s.Buy(Owner, r.Room, r.Index);
                    case RewardAction.Train: return s.Train(Owner, r.Room, r.Slot);
                    case RewardAction.Refresh: return s.Refresh(Owner, r.Room);
                    default: return false;
                }
            }
        }
    }
}
