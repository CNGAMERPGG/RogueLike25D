using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    // Per-view playback only. A new reward revision can reuse a tick and its original cues.
    public sealed class CueTimeline
    {
        readonly List<Cue> visuals = new List<Cue>();
        int tick = -1, room = -1;
        public IReadOnlyList<Cue> Active { get; }

        public CueTimeline() { Active = visuals.AsReadOnly(); }

        public void Reset()
        {
            tick = room = -1;
            visuals.Clear();
        }

        public void Advance(Snapshot state, Action<Cue> feedback, Cue[] missed = null)
        {
            if (state.Room < room || state.Tick < tick || (state.Room == room && state.Tick == tick)) return;
            int previous = room == state.Room ? tick : -1;
            if (room != state.Room) visuals.Clear();
            tick = state.Tick;
            room = state.Room;
            if (missed != null)
            {
                foreach (var cue in missed)
                {
                    if (cue.Tick <= previous || cue.Tick >= tick) continue;
                    // Reconstruct persistent effects without replaying old camera kicks or audio.
                    if (tick - cue.Tick <= 5) feedback?.Invoke(cue);
                    if (cue.Kind != "weight") Present(cue);
                }
            }
            for (int i = visuals.Count - 1; i >= 0; i--)
                if (tick - visuals[i].Tick > Duration(visuals[i])) visuals.RemoveAt(i);
            foreach (var cue in state.Events)
            {
                if (cue.Tick != tick) continue;
                feedback?.Invoke(cue);
                if (cue.Kind != "weight") Present(cue);
            }
        }

        public static int Duration(Cue e)
        {
            switch (e.Kind)
            {
                case "ripple": return 17;
                case Cue.Thaw: case "drain": case "rupture": case "wall": case "evade": case "riposte": return 24;
                case "recover": case "spring": return 39;
                case "parry": return 32;
                case "star": return 29;
                case "slash": return e.Value == (int)Skill.Twins ? 7 : 13;
                case "crack": return 240;
                case "skill": case "miss": case "guard": return 43;
                case "crit": case "hit": case "hurt": case "breakGuard": return 34;
                case "spin": return 57;
                default: return 14;
            }
        }

        void Present(Cue cue)
        {
            if (cue.Kind == "parry")
                visuals.RemoveAll(v => v.Owner == cue.Owner && v.Kind == "skill" && v.Value == (int)Skill.Parry);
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
            if (cue.Kind == "stagger")
                visuals.RemoveAll(v => v.Owner == cue.Owner && (v.Kind == "spin" || v.Kind == "dash" || v.Kind == "slash"));
            visuals.Add(cue);
        }
    }
}
