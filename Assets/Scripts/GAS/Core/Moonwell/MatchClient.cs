using System;

namespace RogueLike25D.Moonwell
{
    public enum RewardAction { Skip, Recover, Claim, Choose, Buy, Train, Refresh, Forge }

    // No player ID in reward payloads. The host binds the sender to a seat.
    [Serializable]
    public struct RewardCommand
    {
        public int Room, Version, Index, Slot;
        public RewardAction Action;
    }

    [Serializable]
    public struct MatchFrame
    {
        public long Revision;
        public int RewardVersion;
        public Snapshot State;
        public Cue[] MissedEvents;
    }

    // One connection for one player in one match. Poll and dispatch on the simulation thread.
    // A remote adapter can queue outgoing requests and return newer authoritative frames here.
    public interface IMatchClient
    {
        int Owner { get; }
        bool Send(Command input);
        bool Send(RewardCommand reward);
        bool TryRead(long afterRevision, out MatchFrame frame);
    }

    // A client never advances the simulation. Only accepted frames move its cursor.
    public sealed class MatchFeed
    {
        readonly IMatchClient client;
        long revision;
        public int Owner { get; }
        public Snapshot State { get; private set; }
        public Cue[] MissedEvents { get; private set; } = Array.Empty<Cue>();
        public Fighter Self { get; private set; }
        public int RewardVersion { get; private set; }

        public MatchFeed(IMatchClient client)
        {
            this.client = client ?? throw new ArgumentNullException(nameof(client));
            Owner = client.Owner;
            if (Owner < 1 || Owner > 99) throw new ArgumentOutOfRangeException(nameof(client));
        }

        public bool Poll()
        {
            if (!client.TryRead(revision, out var frame) || frame.Revision <= revision) return false;
            var next = frame.State;
            if (next?.Players == null || next.Events == null || next.Room < 1 ||
                (State != null && (next.Tick < State.Tick || next.Room < State.Room || next.Seed != State.Seed)))
                return false;
            var self = Find(next, Owner);
            if (self == null) return false;
            revision = frame.Revision;
            RewardVersion = frame.RewardVersion;
            MissedEvents = frame.MissedEvents ?? Array.Empty<Cue>();
            Self = self;
            State = next;
            return true;
        }

        public static Fighter Find(Snapshot state, int owner)
        {
            foreach (var player in state.Players) if (player.Id == owner) return player;
            return null;
        }

        public bool Send(Command input) => State != null && input.Player == Owner &&
            input.Tick == State.Tick + 1 && (State.Phase == Phase.Battle || State.Phase == Phase.Cleared) &&
            client.Send(input);

        public bool Reward(RewardAction action, int index = -1, int slot = -1) =>
            State != null && State.Phase == Phase.Reward && !Self.Chosen &&
            client.Send(new RewardCommand { Room = State.Room, Version = RewardVersion,
                Action = action, Index = index, Slot = slot });
    }
}
