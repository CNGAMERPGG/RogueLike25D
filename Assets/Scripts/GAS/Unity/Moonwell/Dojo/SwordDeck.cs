using System;
using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.GAS
{
    // The dojo owns its own inventory. None of these choices touch a player's ForgeBuild.
    internal sealed class SwordDeck
    {
        const string Key = "Moonwell.Dojo.Sword.v1";
        internal const int Limit = 12;
        internal static readonly string[] Examples = {
            "顺势四连", "升龙坠击", "空中横斩", "穿身反切", "居合横斩", "居合上挑",
            "收刀反拔", "弹反追击", "翻滚突刺", "双跳落剑", "同向复位", "回身反斩"
        };
        static SwordSlot S(SwordMove move, int n = 1, bool sheath = false) => new SwordSlot(move, n, sheath);
        static SwordSlot[] Example(int i)
        {
            const SwordMove H=SwordMove.Slash, R=SwordMove.Reverse, U=SwordMove.Rise, D=SwordMove.Down,
                P=SwordMove.Thrust, F=SwordMove.Dodge, J=SwordMove.Jump, G=SwordMove.Guard, C=SwordMove.Charge;
            switch (i)
            {
                case 1: return new[] { S(U,6), S(D,2) };
                case 2: return new[] { S(U,6), S(H,2) };
                case 3: return new[] { S(P,7), S(R,2) };
                case 4: return new[] { S(C,2), S(H) };
                case 5: return new[] { S(C,5), S(U) };
                case 6: return new[] { S(H,1,true), S(H) };
                case 7: return new[] { S(G,5), S(D) };
                case 8: return new[] { S(F,3), S(P) };
                case 9: return new[] { S(J,3), S(J,6), S(D) };
                case 10: return new[] { S(H), S(H), S(H) };
                case 11: return new[] { S(H,6), S(R,2) };
                default: return new[] { S(H), S(R), S(U), S(D) };
            }
        }

        [Serializable] sealed class Page { public int[] data; }
        [Serializable] sealed class SaveData { public Page[] pages; }
        readonly List<SwordSlot>[] bars = new List<SwordSlot>[3];
        readonly List<SwordSlot[]>[] past = new List<SwordSlot[]>[3];
        readonly bool persist;
        internal int Bar { get; private set; }
        internal int Cursor { get; private set; }
        internal int Count => bars[Bar].Count;
        internal bool AtEnd => Cursor == Count;
        internal bool CanUndo => past[Bar].Count != 0;
        internal IReadOnlyList<SwordSlot> Slots => bars[Bar];
        internal SwordSlot Current => Slots[Cursor];
        internal SwordMove? FirstMove(int bar) => bars[bar].Count == 0 ? (SwordMove?)null : bars[bar][0].Move;
        internal IReadOnlyList<SwordSlot> Row(int bar) => bars[bar];
        internal bool Dirty { get; private set; }
        internal Action Changed;

        internal SwordDeck(bool persist)
        {
            this.persist = persist;
            for (int i = 0; i < bars.Length; ++i)
            {
                bars[i] = new List<SwordSlot>(Example(i == 0 ? 0 : i == 1 ? 4 : 8));
                past[i] = new List<SwordSlot[]>();
            }
            if (persist && PlayerPrefs.HasKey(Key)) Restore(PlayerPrefs.GetString(Key));
        }

        internal void Select(int index) => Cursor = Mathf.Clamp(index, 0, Mathf.Min(Count, Limit-1));
        internal void Switch(int bar)
        {
            if (bar == Bar || bar < 0 || bar >= bars.Length) return;
            Bar = bar;
            Select(0);
            Changed?.Invoke();
        }

        void Edit(Action<List<SwordSlot>> edit, int next)
        {
            var history = past[Bar];
            if (history.Count == 24) history.RemoveAt(0);
            history.Add(bars[Bar].ToArray());
            edit(bars[Bar]);
            Edited(next);
        }
        void Edited(int next)
        {
            Select(next);
            Dirty = true;
            Changed?.Invoke();
        }
        internal void Undo()
        {
            if (!CanUndo) return;
            var history = past[Bar];
            bars[Bar] = new List<SwordSlot>(history[history.Count - 1]);
            history.RemoveAt(history.Count - 1);
            Edited(Math.Min(Cursor, Count-1));
        }
        internal void LoadExample(int i) => Edit(b => { b.Clear(); b.AddRange(Example(i)); }, 0);
        internal void Clear() { if (Count > 0) Edit(b => b.Clear(), 0); }
        internal void Remove()
        {
            if (AtEnd) return;
            Edit(b => b.RemoveAt(Cursor), Math.Min(Cursor, Count-2));
        }
        internal void Place(SwordMove move)
        {
            if (AtEnd)
            {
                if (Count < Limit) Edit(b => b.Add(S(move)), Cursor);
            }
            else if (Current.Move == move) Stack(1);
            else Edit(b => b[Cursor] = S(move), Cursor);
        }
        internal void Stack(int delta)
        {
            if (AtEnd) return;
            var s = Current;
            int n = Mathf.Clamp(s.Count+delta, 1, SwordSequence.Max(s.Move));
            if (n != s.Count) Edit(b => b[Cursor] = S(s.Move,n,s.Sheathe), Cursor);
        }
        internal void Sheathe()
        {
            if (AtEnd || !SwordSequence.CanSheathe(Current.Move)) return;
            var s = Current;
            Edit(b => b[Cursor] = S(s.Move,s.Count,!s.Sheathe), Cursor);
        }
        internal void Reorder(int from, int to)
        {
            to = Math.Min(to, Count-1);
            if (from < 0 || to < 0 || from >= Count || from == to) return;
            Edit(b => { var v = b[from]; b.RemoveAt(from); b.Insert(to,v); }, to);
        }
        internal string Serialize()
        {
            var save = new SaveData { pages = new Page[3] };
            for (int k = 0; k < bars.Length; k++)
            {
                int[] packed = new int[bars[k].Count * 3];
                for (int i = 0; i < bars[k].Count; i++)
                {
                    var s = bars[k][i];
                    packed[3*i] = (int)s.Move; packed[3*i+1] = s.Count; packed[3*i+2] = s.Sheathe ? 1 : 0;
                }
                save.pages[k] = new Page { data = packed };
            }
            return JsonUtility.ToJson(save);
        }
        internal void Restore(string json)
        {
            SaveData save;
            try { save = JsonUtility.FromJson<SaveData>(json); } catch (ArgumentException) { return; }
            if (save?.pages?.Length != 3) return;
            var next = new List<SwordSlot>[3];
            for (int k=0; k<3; k++)
            {
                var data = save.pages[k]?.data;
                if (data == null || data.Length%3 != 0 || data.Length > Limit*3) return;
                next[k] = new List<SwordSlot>();
                for (int i=0; i<data.Length; i+=3)
                {
                    if (data[i] < 0 || data[i] > (int)SwordMove.Charge) return;
                    var move = (SwordMove)data[i];
                    if (data[i+1] < 1 || data[i+1] > SwordSequence.Max(move)) return;
                    next[k].Add(S(move,data[i+1],data[i+2] == 1 && SwordSequence.CanSheathe(move)));
                }
            }
            for (int k=0; k<3; k++) { bars[k]=next[k]; past[k].Clear(); }
            Select(0);
            Changed?.Invoke();
        }
        internal void Save()
        {
            if (!persist || !Dirty) return;
            PlayerPrefs.SetString(Key, Serialize());
            PlayerPrefs.Save();
            Dirty = false;
        }
    }
}
