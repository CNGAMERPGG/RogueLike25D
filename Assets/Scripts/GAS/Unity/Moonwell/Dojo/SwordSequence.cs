using System;
using System.Collections.Generic;

namespace RogueLike25D.GAS
{
    internal enum SwordMove { Slash, Reverse, Rise, Down, Thrust, Dodge, Jump, Guard, Charge }

    [Serializable]
    internal struct SwordSlot
    {
        public SwordMove Move;
        public int Count;
        public bool Sheathe;
        internal SwordSlot(SwordMove move, int count, bool sheathe = false)
        {
            Move = move;
            Count = Math.Max(1, Math.Min(count, SwordSequence.Max(move)));
            Sheathe = sheathe;
        }
    }

    // Inclusive native 30 Hz frame indices. Each slot owns exactly one event,
    // even when a sheathing transition between attacks has its own animation.
    internal struct SwordBeat
    {
        internal SwordClip Clip;
        internal int From, To, Hit;
        internal string Title, Link, Kind;
        internal bool Turn;
    }

    // This lookup table is immutable and carries no state between play sessions.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class SwordSequence
    {
        sealed class ActionInfo
        {
            internal readonly string Name;
            internal readonly int First, Max;
            internal readonly string[] Ids, Titles;
            internal ActionInfo(string name, int first, int max, string prefix,
                string normal, string strong, string final, string suffix = "")
            {
                Name = name; First = first; Max = max;
                Ids = new[] { prefix + "0" + suffix, prefix + "1" + suffix, prefix + "2" + suffix };
                Titles = new[] { normal, strong, final };
            }
        }

        static readonly ActionInfo[] Actions =
        {
            new ActionInfo("横斩", 2, 6, "H", "普通横斩", "跨步横斩", "大回身横斩"),
            new ActionInfo("逆横斩", 2, 6, "R", "普通逆横斩", "转腰反斩", "大幅回旋反斩"),
            new ActionInfo("上挑", 3, 6, "U", "普通上挑", "踏步挑飞", "腾空升龙斩"),
            new ActionInfo("下劈", 2, 5, "D", "普通下劈", "双手下劈", "纵身劈落"),
            new ActionInfo("突刺", 3, 7, "P", "普通突刺", "踏步突刺", "贯穿突进"),
            new ActionInfo("闪避", 3, 6, "Fw", "短距离闪避", "翻滚", "长距离滑步", "s"),
            new ActionInfo("跳跃", 3, 6, "Fj", "普通跳跃", "屈膝高跳", "超高跳跃", "s"),
            new ActionInfo("格挡", 3, 5, "GD", "普通架挡", "稳固架挡", "强力架挡", "s"),
            new ActionInfo("蓄力", 2, 5, "DR", "普通蓄力", "深度蓄力", "极限蓄力", "s")
        };
        internal static int First(SwordMove move) => Actions[(int)move].First;
        internal static int Max(SwordMove move) => Actions[(int)move].Max;
        internal static string Name(SwordMove move) => Actions[(int)move].Name;
        internal static bool CanSheathe(SwordMove move) => move == SwordMove.Slash || move == SwordMove.Reverse;
        internal static int Tier(SwordSlot s) => s.Count >= Max(s.Move) ? 2 : s.Count >= First(s.Move) ? 1 : 0;
        internal static string Title(SwordSlot s) => Actions[(int)s.Move].Titles[Tier(s)];

        static SwordBeat Part(SwordClip clip, int n, string link)
        {
            var p = clip.parts[n];
            return new SwordBeat
            {
                Clip = clip, From = n == 0 ? 0 : p.start, Hit = p.hit, Kind = p.kind,
                To = n + 1 == clip.parts.Length ? clip.frames.Length - 1 : clip.parts[n + 1].start - 1,
                Link = link, Title = p.name, Turn = n == 1 && clip.id == "P2L"
            };
        }

        // A continuation never discards the landing or the turn after a through-stab.
        static void Recover(ref SwordBeat a, int after)
        {
            int end = Math.Min(a.To, a.Hit + after);
            if (a.Turn) end = Math.Max(end, a.Hit + 10);
            while (end < a.To && a.Clip.frames[end].j > .5f) end++;
            a.To = Math.Min(end, a.To);
        }

        static void Pair(SwordAtlas atlas, ref SwordBeat a, ref SwordBeat b,
            string id, string link, bool sameLead = true)
        {
            var clip = atlas.Get(id);
            int last = clip.parts.Length - 1;
            var next = Part(clip, last, link);
            if (sameLead && a.Clip.parts.Length == 1)
            {
                // An authored pair has no cut or duplicate frame at the join.
                var lead = Part(clip, 0, a.Link);
                // Preserve an earlier jump's hand-off at the same altitude.
                lead.From = Math.Min(a.From, lead.Hit - 1);
                lead.Title = a.Title;
                lead.To = next.From - 1;
                a = lead;
            }
            else
            {
                // Keep the incoming attack from the preceding combination. Only
                // borrow the tail of the new take, including optional sheathing.
                next.From = clip.parts[1].start;
                Recover(ref a, next.From - clip.parts[0].hit - 1);
            }
            b = next;
        }

        static void Connect(SwordAtlas atlas, SwordSlot left, SwordSlot right, ref SwordBeat a, ref SwordBeat b)
        {
            SwordMove p = left.Move, q = right.Move;
            int u = Tier(left), v = Tier(right);
            bool up = q == SwordMove.Rise;
            if ((q == SwordMove.Slash || up) && left.Sheathe && CanSheathe(p) && a.Kind != "air")
            {
                string id = p == SwordMove.Slash ? (up ? "IHR" : "IH") : (up ? "IU" : "IUR");
                Pair(atlas, ref a, ref b, id, "后摇收刀", u == 0);
                return;
            }
            if (p == SwordMove.Charge && (q == SwordMove.Slash || up))
            {
                string id = up ? (u == 0 ? "DR0U" : u == 1 ? "DR1U" : "DR2c")
                               : (u == 0 ? "DR0H" : u == 1 ? "DR1c" : "DR2H");
                Pair(atlas, ref a, ref b, id, "蓄力居合");
                return;
            }
            if (p == SwordMove.Jump && q == SwordMove.Jump)
            {
                // Splice descending and ascending frames at the same altitude.
                // Both apexes remain, but the second jump skips the floor.
                int end = a.Hit;
                while (end < a.To && a.Clip.frames[end+1].j >= 11) end++;
                a.To = end;
                float height = a.Clip.frames[end].j;
                for (int t = 0; t < b.Hit; t++)
                    if (Math.Abs(b.Clip.frames[t].j - height) < Math.Abs(b.Clip.frames[b.From].j - height)) b.From = t;
                b.Link = "空中借力";
                return;
            }
            if (p == SwordMove.Dodge && q == SwordMove.Dodge)
            {
                Recover(ref a, u == 0 ? 3 : 6);
                b.From = 7; b.Link = "连续闪避";
                return;
            }

            string take = null, label = "顺接";
            bool useLead = true;
            if (p == SwordMove.Jump && (q == SwordMove.Slash || q == SwordMove.Down))
            {
                take = q == SwordMove.Slash ? (u == 0 ? "J0H" : u == 1 ? "Fj1c" : "J2H")
                                            : (u == 0 ? "J0D" : u == 1 ? "J1D" : "Fj2c");
                label = "空中接招";
            }
            else if (p == SwordMove.Rise && u == 2 && a.Kind == "rise" &&
                a.Clip.frames[a.Hit].j > 0 && (q == SwordMove.Down || q == SwordMove.Slash))
            {
                take = q == SwordMove.Down ? "U2B" : "U2A";
                label = "浮空追击";
            }
            else if (p == SwordMove.Slash && q == SwordMove.Slash && u == 0 && v == 0)
            { take = "02"; label = "同向复位"; }
            else if (p == SwordMove.Slash && q == SwordMove.Reverse && v < 2)
            {
                take = v == 1 ? "H2L" : u == 0 ? "03" : "H1L";
                useLead = v == 1 ? u == 2 : u < 2;
                label = "反向顺接";
            }
            else if (p == SwordMove.Reverse && up && v < 2)
            { take = v == 0 ? "R1L" : "R2L"; useLead = u == v + 1; label = "低位反挑"; }
            else if (p == SwordMove.Rise && q == SwordMove.Down && v == 0)
            { take = "U1L"; useLead = u == 1; label = "高位下劈"; }
            else if (p == SwordMove.Down && up && v < 2)
            { take = v == 0 ? "D1L" : "D2L"; useLead = u == v + 1; label = "落地反挑"; }
            else if (p == SwordMove.Thrust && u == 1 && q == SwordMove.Slash && v == 1)
            { take = "P1L"; label = "弓步横扫"; }
            else if (p == SwordMove.Thrust && u == 2 && q == SwordMove.Reverse)
            { take = "P2L"; label = "回身反斩"; }
            else if (p == SwordMove.Dodge && u < 2 && q == SwordMove.Thrust && v == 0)
            { take = u == 0 ? "06" : "Fw1c"; label = "闪身反刺"; }
            else if (p == SwordMove.Dodge && u == 2 && up && v == 0)
            { take = "Fw2c"; label = "滑步上挑"; }
            else if (p == SwordMove.Guard && q == SwordMove.Thrust && v == 0)
            { take = u == 0 ? "05" : "GD1c"; useLead = u < 2; label = "格挡反刺"; }
            else if (p == SwordMove.Guard && q == SwordMove.Down && v == 0)
            { take = "GD2c"; useLead = u == 2; label = "架开反劈"; }
            else if (p == SwordMove.Charge && q == SwordMove.Down && v == 0)
            { take = "07"; useLead = false; label = "蓄力重劈"; }
            if (take != null)
            {
                Pair(atlas, ref a, ref b, take, label, useLead);
                return;
            }

            if (p == SwordMove.Reverse && q == SwordMove.Slash && v < 2)
            {
                Recover(ref a, 4);
                b.From = b.Hit - (v == 0 ? 4 : 6);
                b.Link = "反向顺接";
            }
            else if (p == SwordMove.Dodge || p == SwordMove.Guard || p == SwordMove.Charge)
            {
                Recover(ref a, p == SwordMove.Charge ? 4 : 7);
                b.From = 5;
                b.Link = p == SwordMove.Dodge ? "闪避接招" : p == SwordMove.Guard ? "格挡接招" : "蓄力接招";
            }
            else
            {
                // Let unrelated attacks recover fully; skip only idle padding.
                a.To = Math.Max(a.Hit, a.To - 5);
                b.From = 4;
                b.Link = p == q ? "同向复位" : "复位";
            }
        }

        internal static SwordBeat[] Compile(SwordAtlas atlas, IReadOnlyList<SwordSlot> slots)
        {
            if (slots == null || slots.Count == 0) return Array.Empty<SwordBeat>();
            var result = new SwordBeat[slots.Count];
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                var clip = atlas.Get(Actions[(int)slot.Move].Ids[Tier(slot)]);
                result[i] = Part(clip, 0, "");
                result[i].Title = clip.title;
            }
            for (int i = 0; i < slots.Count - 1; i++)
            {
                // Long authored sequences share the actual follow-through frames.
                // Never replace an already consumed incoming link or a draw stance.
                if (result[i].Clip.parts.Length == 1 && result[i].From <= 5)
                {
                    if (i+3 < slots.Count && !slots[i+1].Sheathe &&
                        result[i].Clip.id == "H0" && result[i+1].Clip.id == "R0" &&
                        result[i+2].Clip.id == "U0" && result[i+3].Clip.id == "D0")
                    {
                        var clip = atlas.Get("01");
                        var opening = Part(clip, 0, result[i].Link);
                        opening.From = result[i].From;
                        result[i] = opening;
                        result[i+1] = Part(clip, 1, "反向顺接");
                        result[i+2] = Part(clip, 2, "低位反挑");
                        result[i+3] = Part(clip, 3, "高位下劈");
                        i += 2;
                        continue;
                    }
                    if (i+2 < slots.Count && result[i].Clip.id == "U2" &&
                        slots[i+1].Move == SwordMove.Slash && slots[i+2].Move == SwordMove.Down)
                    {
                        var clip = atlas.Get("09");
                        var opening = Part(clip, 0, result[i].Link);
                        opening.From = result[i].From;
                        result[i] = opening;
                        result[i+1] = Part(clip, 1, "浮空追击");
                        result[i+2] = Part(clip, 2, "空中下劈");
                        i++;
                        continue;
                    }
                }
                Connect(atlas, slots[i], slots[i+1], ref result[i], ref result[i+1]);
            }
            return result;
        }
    }
}
