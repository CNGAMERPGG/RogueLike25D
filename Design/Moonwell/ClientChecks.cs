using System;
using System.Linq;
using RogueLike25D.Moonwell;

static class ClientChecks
{
    static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception("Client boundary: " + message);
    }

    sealed class Playback : IMatchClient
    {
        public int Owner => 9;
        public MatchFrame Frame;
        public bool TryRead(long revision, out MatchFrame next) { next = Frame; return true; }
        public bool Send(Command input) => false;
        public bool Send(RewardCommand reward) => false;
    }

    public static void Run()
    {
        var session = new BladeSession(72);
        var host = new MatchHost(session);
        Check(host.Join(9, Blades.Balanced, Skill.Twins, Skill.Waves, Skill.Bleed) &&
              host.Join(2, Blades.Balanced, Skill.Hammer, Skill.Parry, Skill.Bleed) && host.Begin(), "join");
        var a = host.Connect(9);
        var b = host.Connect(2);
        var local = new MatchFeed(a);
        var other = new MatchFeed(b);
        Check(local.Poll() && other.Poll() && local.Self.Id == 9 && local.State.Players[0].Id == 2 &&
            local.Self.Slots[0] == Skill.Twins && !local.Poll(), "owner lookup and dedup");
        local.Self.Slots[0] = Skill.None;
        Check(other.State.Players[1].Slots[0] == Skill.Twins, "detached client snapshots");
        var move = new Command { Player = 9, Tick = 1, Move = new V(1, 0) };
        Check(!b.Send(move) && local.Send(move) && !a.Send(move) && !other.Poll(), "spoof and duplicate rejected");
        Check(host.Step() && local.Poll() && local.Self.Slots[0] == Skill.Twins && !local.Send(move), "host-only step");
        Check(a.TryRead(0, out var first), "initial replay");
        var replay = new Playback { Frame = first };
        var view = new MatchFeed(replay);
        Check(view.Poll() && !view.Poll(), "transport replay");
        replay.Frame.Revision++;
        replay.Frame.State = new Snapshot { Tick = 0, Room = 1, Seed = first.State.Seed, Players = first.State.Players, Events = Array.Empty<Cue>() };
        Check(!view.Poll(), "late tick");

        var history = new CueTimeline();
        history.Advance(local.State, null);
        Check(local.State.Seed == 0 && local.Send(new Command { Player = 9, Tick = 2, Buttons = Press.Weapon }) &&
              host.Step() && host.Step() && host.Step() && local.Poll(), "delayed client");
        int plays = 0;
        history.Advance(local.State, c => { if (c.Kind == "spin") plays++; }, local.MissedEvents);
        history.Advance(local.State, c => plays++, local.MissedEvents);
        Check(plays == 1 && history.Active.Count(c => c.Kind == "spin") == 1, "recover missed spin once");

        for (int room = 1; room <= 3; room++)
        {
            for (int wave = 1; wave <= RoomPlan.CountWaves(room); wave++)
            {
                if (wave > 1) for (int i = 0; i < RoomPlan.ArrivalTicks; i++) host.Step();
                session.enemies.Clear();
                host.Step();
            }
            session.players[0].Pos = Court.Shrine;
            Check(other.Poll() && other.Send(new Command { Player = 2, Tick = other.State.Tick + 1, Buttons = Press.Interact }),
                "interact");
            Check(host.Step() && local.Poll() && other.Poll() && local.State.Phase == Phase.Reward && !host.Step(), "paused");
            int tick = local.State.Tick;
            var skip = new RewardCommand { Action = RewardAction.Skip, Room = room, Version = local.RewardVersion };
            Check(a.Send(skip) && !a.Send(skip) && local.Poll() && local.State.Tick == tick, "same tick, single acceptance");
            Check(other.Reward(RewardAction.Skip), "other owner keeps independent reward token");
            if (room == 3)
            {
                Check(local.Poll() && local.State.Players[0].Choices.Length == 0 && local.Self.Choices.Length > 0,
                    "other shopper choices hidden");
                Check(local.Self.Page == RewardPage.Shop && local.Reward(RewardAction.Refresh) && local.Poll() &&
                    local.Self.Refreshed && !a.Send(skip), "stale command cannot skip shop");
            }
        }
        Cues();
        Console.WriteLine("PASS match seats, command ownership, snapshot replay, same-tick rewards and presentation");
    }

    static void Cues()
    {
        var timeline = new CueTimeline();
        int count = 0;
        var frame = new Snapshot { Tick = 7, Room = 1, Events = new[] {
            new Cue { Owner = 9, Tick = 7, Kind = "crit", Value = 20 },
            new Cue { Owner = 2, Tick = 7, Kind = "hit", Value = 9 },
            new Cue { Owner = 9, Tick = 7, Kind = "hit", Value = 5 },
            new Cue { Owner = 9, Tick = 7, Kind = "spin" },
            new Cue { Owner = 2, Tick = 7, Kind = "spin" },
            new Cue { Owner = 2, Tick = 7, Kind = "stagger" } } };
        timeline.Advance(frame, cue => count++);
        timeline.Advance(frame, cue => count++);
        Check(count == 6 && timeline.Active.Single(x => x.Kind == "crit").Value == 25 &&
            timeline.Active.Single(x => x.Kind == "spin").Owner == 9 && frame.Events[0].Value == 20, "isolated effects");
        frame.Tick++;
        frame.Events = Array.Empty<Cue>();
        timeline.Advance(frame, null);
        Check(timeline.Active.Count > 0, "effects persist");
        frame.Room++;
        timeline.Advance(frame, null);
        Check(timeline.Active.Count == 0, "same-tick transition clears effects");
    }
}
