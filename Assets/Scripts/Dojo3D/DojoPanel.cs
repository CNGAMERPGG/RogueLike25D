using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Moonwell.Dojo3D
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed partial class DojoPanel : IDisposable
    {
        const int Slots = DojoEdit.Capacity;
        const float W = 1120, H = 716;
        static readonly Color Ink = C(0x060d1d), Panel = C(0x0c1629), Slate = C(0x182841),
            Rim = C(0x94b0cf), Light = C(0xfff9e6), Sub = C(0xb7c9df), Faint = C(0x59708d);
        static Color C(int rgb, float alpha = 1f) => new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);
        static readonly string[] Tabs = { "鼠标左键", "鼠标右键", "空格", "左 Shift" };
        static readonly string[] Keys = { "左键", "右键", "空格", "左 Shift" };

        readonly GUIContent content = new GUIContent();
        readonly List<(int tab, List<DojoSlot> slots)> history = new List<(int, List<DojoSlot>)>();
        Font font;
        GUIStyle label;
        bool open, recipes;
        int side, cursor = -1;
        string notice;
        float noticeUntil;
        int source = -1, sourceRow = -1, action = -1;
        Vector2 down, pointer;
        bool pressed;
        internal DojoSlot DragItem { get; private set; }
        bool Held => DragItem != null;
        bool Whole => Held && source >= 0 && sourceRow < 0;
        internal bool Paused { get; set; }
        internal bool Fighting { get; set; }
        internal int Health { get; set; }
        internal string DuelHint { get; set; }
        internal Action SwitchMode { get; set; }
        internal bool Crag { get; set; }
        internal Action SwitchArena { get; set; }
        string ArenaName => Crag ? "枯骨断崖" : "月泉台";
        string TargetName => Fighting ? "月卫" : "木桩";
        int TargetLimit => Fighting ? SentinelRules.MaxFoes : 12;
        string ModeLabel => Fighting ? "切换到木桩" : "切换到近战 AI";
        internal enum PauseAction { None, Resume, Edit, Display, Exit }
        static int PauseCount => Application.isEditor ? 3 : 5;
        static float PauseTop => (H-108-PauseCount*61)*.5f;
        internal static Rect PauseButton(int i) => new Rect(W*.5f-154,PauseTop+85+i*61,308,49);
        public bool Open
        {
            get => open;
            set
            {
                if (open == value) return;
                CancelDrag();
                open = value;
                Array.Clear(firstRows,0,Slots);
                Group = 0;
                recipes = false;
                cursor = -1;
                notice = null;
                history.Clear();
            }
        }
        public int Selected
        {
            get => side;
            set
            {
                if (side == value) return;
                CancelDrag();
                side = Mathf.Clamp(value,0,3);
                Array.Clear(firstRows,0,Slots);
                cursor = -1;
                notice = null;
                recipes = false;
            }
        }

        internal static Rect SlotRect(int index) => new Rect(38 + 180*index,140,144,252);
        internal static Rect HandleRect(int index)
        {
            var slot = SlotRect(index);
            return new Rect(slot.center.x-26,slot.y+5,52,24);
        }
        internal static Rect GapRect(int boundary) => new Rect(SlotRect(boundary).x-36,140,36,252);
        internal static Rect Bin => new Rect(22,630,219,59);
        const int MaxVisible = 9;
        readonly int[] firstRows = new int[Slots];
        internal static Rect RowRect(int slot, int row, int count) => RowRect(SlotRect(slot),row,Math.Min(count,MaxVisible));
        static Rect RowRect(Rect rect, int row, int count)
        {
            const float top = 32;
            float step = Mathf.Min(49, Mathf.Floor((rect.height-top-5)/count));
            float gap = step >= 36 ? 6 : 3;
            return new Rect(rect.x+8,rect.y+top+row*step,rect.width-16,step-gap);
        }
        int RowAt(int index, DojoSlot slot, Vector2 point)
        {
            for (int i=0; i<Math.Min(slot.RowCount,MaxVisible); i++)
                if (RowRect(index,i,slot.RowCount).Contains(point)) return firstRows[index]+i;
            return -1;
        }
        static Rect ScrollRect(int index,bool down)
        {
            Rect r=SlotRect(index);
            return new Rect(r.xMax-(down?23:43),r.y+5,19,24);
        }
        bool ScrollRows(Mouse mouse,List<DojoSlot> bar)
        {
            int index=SlotAt(pointer);
            if (index<0 || index>=bar.Count || bar[index].RowCount<=MaxVisible) return false;
            bool click=mouse.leftButton.wasPressedThisFrame;
            int delta=click ? (ScrollRect(index,false).Contains(pointer) ? -1 :
                ScrollRect(index,true).Contains(pointer) ? 1 : 0) : -Math.Sign(mouse.scroll.ReadValue().y);
            if (delta==0) return false;
            firstRows[index]=Mathf.Clamp(firstRows[index]+delta,0,bar[index].RowCount-MaxVisible);
            return click;
        }
        internal static Rect TabRect(int index) => new Rect(249+index*187,17,175,51);
        internal static Rect Finish => new Rect(850,630,248,59);
        static Rect Close => new Rect(1044,17,54,51);
        internal static Rect Presets => new Rect(554,630,154,59);
        static Rect UndoButton => new Rect(721,630,116,59);
        internal static Rect ModeRect => new Rect(254,630,287,59);
        internal static Rect ArenaRect => new Rect(848,94,234,37);
        internal static Rect Fewer => new Rect(85,561,35,34);
        internal static Rect More => new Rect(197,561,35,34);
        internal static Rect Reset => new Rect(245,561,96,34);
        static int SlotAt(Vector2 point)
        {
            for (int i=0; i<Slots; i++) if (SlotRect(i).Contains(point)) return i;
            return -1;
        }
        static int BoundaryAt(Vector2 point)
        {
            for (int i=1; i<Slots; i++) if (GapRect(i).Contains(point)) return i;
            return -1;
        }

        void Say(string message)
        {
            notice = message;
            noticeUntil = Time.unscaledTime + 2.1f;
        }
        void Commit(List<DojoSlot> bar, List<DojoSlot> edited)
        {
            if (history.Count == 32) history.RemoveAt(0);
            history.Add((side, new List<DojoSlot>(bar)));
            bar.Clear();
            bar.AddRange(edited);
            for (int i=0; i<Slots; i++)
                firstRows[i]=i<bar.Count ? Mathf.Clamp(firstRows[i],0,Math.Max(0,bar[i].RowCount-MaxVisible)) : 0;
            cursor = -1;
            notice = null;
        }
        internal void Undo(DojoLoadout data)
        {
            CancelDrag();
            if (history.Count == 0) return;
            var last = history[history.Count-1];
            history.RemoveAt(history.Count-1);
            Selected = last.tab;
            var bar = data.Bar(side);
            bar.Clear();
            foreach (var slot in last.slots) bar.Add(slot.WithProfile(data.Profile));
            Array.Clear(firstRows,0,Slots);
            cursor = -1;
            Say("已撤销");
        }
        public void CancelDrag()
        {
            source = sourceRow = action = -1;
            DragItem = null;
            pressed = false;
        }
        internal void BeginDrag(DojoLoadout data, Vector2 point)
        {
            CancelDrag();
            notice = null;
            down = point;
            int index = SlotAt(point);
            var bar = data.Bar(side);
            if (index >= 0 && index < bar.Count)
            {
                // Capture exactly what was pressed. Padding remains clickable
                // for selection but cannot start a drag, even over the bin.
                source = index;
                if (HandleRect(index).Contains(point)) DragItem = bar[index];
                else
                {
                    sourceRow = RowAt(index,bar[index],point);
                    if (sourceRow < 0) return;
                    var row = bar[index].Row(sourceRow);
                    DragItem = new DojoSlot(row.id,row.rank).WithProfile(data.Profile);
                }
                return;
            }
            if (recipes) return;
            for (int i=0; i<Groups[group].cards.Length; i++)
                if (CardRect(i).Contains(point))
                {
                    action=i;
                    DragItem=new DojoSlot(Groups[group].cards[i].id).WithProfile(data.Profile);
                    return;
                }
        }

        internal void ReduceAt(DojoLoadout data, Vector2 point)
        {
            var bar = data.Bar(side);
            int i = SlotAt(point);
            if (i < 0 || i >= bar.Count) return;
            int row = RowAt(i,bar[i],point);
            if (row < 0) return;
            var edited = new List<DojoSlot>(bar);
            var reduced = bar[i].Reduce(row);
            if (reduced == null) edited.RemoveAt(i);
            else edited[i] = reduced;
            Commit(bar,edited);
        }

        static void RemoveSource(List<DojoSlot> edited, int slot, int row)
        {
            var remaining = row < 0 ? null : edited[slot].Reduce(row,true);
            if (remaining == null) edited.RemoveAt(slot);
            else edited[slot] = remaining;
        }

        // Apply the entire drop as one history entry. Never remove the source
        // until the destination has accepted the full stack.
        internal void EndDrag(DojoLoadout data, Vector2 point)
        {
            if (!Held && source < 0) return;
            var bar = data.Bar(side);
            int from = source, row = sourceRow;
            var item = DragItem;
            bool whole = Whole;
            CancelDrag();
            Drop(data,point,from,row,item,whole,SlotAt(point),BoundaryAt(point),
                (point-down).sqrMagnitude < 25,Bin.Contains(point),-1);
        }

        void Drop(DojoLoadout data,Vector2 point,int from,int row,DojoSlot item,bool whole,
            int target,int boundary,bool clicked,bool remove,int toRow)
        {
            var bar=data.Bar(side);
            if (clicked)
            {
                if (from >= 0) { cursor = cursor == from ? -1 : from; return; }
                if (cursor<0 && group!=0)
                {
                    Say("先点选目标格再点击词条，或直接拖入格子");
                    return;
                }
                target = cursor < 0 ? bar.Count : cursor;
            }
            if (item == null) return;
            var entry=item.Row(0);
            int focus=-1;
            var edited = new List<DojoSlot>(bar);
            if (from >= 0 && remove)
                RemoveSource(edited,from,row);
            else if (boundary >= 0 || target >= bar.Count)
            {
                int at = boundary >= 0 ? Math.Min(boundary,bar.Count) : bar.Count;
                if (whole || from >= 0 && bar[from].RowCount == 1)
                {
                    if (!DojoEdit.Insert(edited,from,at)) return;
                }
                else
                {
                    if (bar.Count == Slots) { Say("六格已满，仍可叠加或换位"); return; }
                    if (from >= 0) RemoveSource(edited,from,row);
                    edited.Insert(at,item);
                }
            }
            else if (target < 0) return;
            else if (whole)
            {
                if (!DojoEdit.Swap(edited,from,target)) return;
            }
            else if (target == from)
            {
                int to = toRow>=0 ? toRow : RowAt(from,bar[from],point);
                if (to < 0 || to == row) return;
                edited[from] = bar[from].MoveRow(row,to);
            }
            else
            {
                var joined = bar[target].Add(entry.id,entry.rank);
                if (joined == null)
                {
                    Say(Name(entry.id) + " 最多 ×" + DojoSlot.MaxRank + "，已保留原配置");
                    return;
                }
                edited[target] = joined;
                if (from >= 0) RemoveSource(edited,from,row);
                focus=target-(from>=0 && from<target && bar[from].RowCount==1 ? 1 : 0);
            }
            Commit(bar,edited);
            if (focus<0) return;
            if (clicked) cursor=focus;
            var slot=bar[focus];
            for (int i=0; i<slot.RowCount; i++)
                if (slot.Row(i).id==entry.id)
                    firstRows[focus]=Mathf.Clamp(firstRows[focus],i-MaxVisible+1,i);
            if (!Enabled(slot,entry.id)) Say(RowHelp(slot,entry.id));
        }

        static float Scale => Mathf.Min(Screen.width/(W+24),Screen.height/(H+24));
        static Vector2 Offset => new Vector2(Mathf.Floor((Screen.width-W*Scale)*.5f),Mathf.Floor((Screen.height-H*Scale)*.5f));
        internal static Vector2 ToScreen(Vector2 point)
        {
            var screen = Offset + point*Scale;
            return new Vector2(screen.x,Screen.height-screen.y);
        }

        internal PauseAction TickPause(Mouse mouse)
        {
            if (mouse == null || Scale <= 0) { CancelDrag(); return PauseAction.None; }
            Vector2 pos = mouse.position.ReadValue();
            pointer = (new Vector2(pos.x,Screen.height-pos.y)-Offset)/Scale;
            if (mouse.leftButton.wasPressedThisFrame) { down=pointer; pressed=true; }
            if (!pressed || mouse.leftButton.isPressed) return PauseAction.None;
            pressed=false;
            if (!mouse.leftButton.wasReleasedThisFrame) return PauseAction.None;
            for (int i=0; i<PauseCount; i++)
            {
                var button=PauseButton(i);
                if (!button.Contains(down) || !button.Contains(pointer)) continue;
                if (i==2) { SwitchHero?.Invoke(); return PauseAction.None; }
                return i switch { 0=>PauseAction.Resume, 1=>PauseAction.Edit, 3=>PauseAction.Display, _=>PauseAction.Exit };
            }
            return PauseAction.None;
        }

        // Read the same Input System devices as combat, once per Update. OnGUI only paints.
        public void Tick(DojoLoadout data, int count, Action<int> setCount, Action reset)
        {
            var kb = Keyboard.current;
            if (kb != null && kb.ctrlKey.isPressed && kb.zKey.wasPressedThisFrame)
            {
                Undo(data);
                return;
            }
            var mouse = Mouse.current;
            if (mouse == null || Scale <= 0) { CancelDrag(); return; }
            Vector2 pos = mouse.position.ReadValue();
            pointer = (new Vector2(pos.x,Screen.height-pos.y)-Offset)/Scale;
            if (mouse.rightButton.wasPressedThisFrame)
            {
                if (pressed) CancelDrag();
                else ReduceAt(data,pointer);
                return;
            }
            if (ScrollRows(mouse,data.Bar(side))) return;
            if (mouse.leftButton.wasPressedThisFrame)
            {
                BeginDrag(data,pointer);
                pressed = true;
            }
            if (!pressed || mouse.leftButton.isPressed) return;
            pressed = false;
            if (!mouse.leftButton.wasReleasedThisFrame) { CancelDrag(); return; }
            if (Held || source >= 0) { EndDrag(data,pointer); return; }
            bool Click(Rect r) => r.Contains(down) && r.Contains(pointer);
            if (Click(Close) || Click(Finish)) { Open=false; return; }
            if (Click(HeroRect)) { SwitchHero?.Invoke(); return; }
            if (Click(UndoButton)) { Undo(data); return; }
            if (Click(Presets)) { recipes=!recipes; recipeGroup=InitialRecipe(data.Profile); cursor=-1; return; }
            if (Click(ModeRect)) { SwitchMode?.Invoke(); return; }
            if (Click(ArenaRect)) { SwitchArena?.Invoke(); return; }
            for (int i=0; i<GroupCount(data.Profile); i++)
                if (Click(GroupRect(i)))
                {
                    if (recipes) recipeGroup=i;
                    else Group=i;
                    notice=null;
                    return;
                }
            for (int i=0; i<Tabs.Length; i++)
                if (Click(TabRect(i))) { Selected=i; return; }
            if (SlotAt(pointer) >= 0) cursor=-1;
            if (!recipes)
            {
                if (Click(Fewer) && count>1) setCount(count-1);
                if (Click(More) && count<TargetLimit) setCount(count+1);
                if (Click(Reset)) reset();
                return;
            }
            bool isArt=recipeGroup==ArtGroup;
            if (isArt)
                for (int i=0;i<inks.Length;i++)
                    if (Click(ArtTab(i))) { artPage=i; return; }
            bool waves=recipeGroup==1 && KatanaPresets(data.Profile);
            if (waves && PickWave(Click)) return;
            bool special=waves && wavePage<wavePages.Length;
            int length=isArt ? samples[artPage].Length : special ? wavePages[wavePage].Length : ActiveRecipes.Length;
            for (int i=0; i<length; i++)
                if (Click(RecipeRect(i)))
                {
                    var preset = new List<DojoSlot>();
                    var selected=isArt ? samples[artPage][i].bar : special ? wavePages[wavePage][i].slots : ActiveRecipes[i];
                    for (int j=0;j<selected.Length;++j)
                    {
                        var slot=selected[j].WithProfile(data.Profile);
                        if (special && j==selected.Length-1) slot=slot.Add("wave",sampleRank);
                        preset.Add(slot);
                    }
                    Commit(data.Bar(side),preset);
                    recipes=false;
                    Say("已替换"+Tabs[side]+"，可撤销或完成并试招");
                    return;
                }
        }

        public void Draw(DojoLoadout data, int count, string current, int hits, string totalDamage)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (label == null)
            {
                font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC", "Arial" }, 20);
                label = new GUIStyle { font = font, clipping = TextClipping.Clip, wordWrap = false, richText = false };
            }
            Matrix4x4 saved = GUI.matrix;
            Color tint = GUI.color;
            int depth = GUI.depth;
            try
            {
                GUI.depth = -100;
                GUI.color = Color.white;
                float scale = Open || Paused ? Scale : Mathf.Min(Screen.width/1312f,Screen.height/738f);
                if (scale <= 0) return;
                var pos = Vector3.zero;
                if (Open || Paused)
                {
                    Fill(0,0,Screen.width,Screen.height,C(0x020712,.73f));
                    pos = Offset;
                }
                GUI.matrix = Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(scale,scale,1));
                if (Paused) PauseMenu();
                else if (Open) Editor(data,count);
                else Hud(data,Screen.width/scale,Screen.height/scale,count,current,hits,totalDamage);
            }
            finally { GUI.matrix = saved; GUI.color = tint; GUI.depth = depth; }
        }

        void PauseMenu()
        {
            Frame(new Rect(W*.5f-180,PauseTop,360,H-2*PauseTop),Rim,Panel);
            Text(W*.5f-154,PauseTop+14,308,57,"演武暂停  ·  "+HeroName,25,Light,true,TextAnchor.MiddleCenter);
            Button(PauseButton(0),"继续演武    Esc",true);
            Button(PauseButton(1),WeaveTitle+"    Tab");
            Button(PauseButton(2),SwitchTitle);
            if (Application.isEditor) return;
            Button(PauseButton(3),Screen.fullScreen ? "切到窗口    F11" : "切到全屏    F11");
            Button(PauseButton(4),"退出游戏");
        }

        void Editor(DojoLoadout data, int count)
        {
            Fill(0,0,W,H,Ink);
            Button(HeroRect,HeroName+"    /    换人",false,true,20);
            for (int i=0; i<Tabs.Length; i++)
                Button(TabRect(i),Tabs[i],i==side);
            Button(Close,"×");

            var bar = data.Bar(side);
            var mouse = pointer;
            bool moving = Held && (mouse-down).sqrMagnitude >= 25;
            bool deleting = moving && source >= 0 && Bin.Contains(mouse);
            int over = SlotAt(mouse), gap = BoundaryAt(mouse);
            Frame(new Rect(20,86,1080,Mage?335:323),Rim,Ink);
            Text(39,88,165,49,WeaveTitle,24,Light,true);
            string hint = !Held && HeroRect.Contains(mouse) ? SwitchTitle : "拖顶部 === 移动整格    /    拖词条移动一行    /    拖到箭头插入";
            string binLabel = "移除整格";
            int reorder = -1;
            if (moving)
            {
                if (deleting)
                {
                    if (!Whole) binLabel = "移除 " + Part(DragItem.Row(0));
                    hint = Whole ? "移除第 " + (source+1) + " 格" : "第 " + (source+1) + " 格    /    " + binLabel;
                }
                else if (gap >= 0 || over >= bar.Count)
                {
                    bool needsSlot = source < 0 || !Whole && bar[source].RowCount > 1;
                    if (needsSlot && bar.Count == Slots) hint = "六格已满，无法插入";
                    else hint = (Whole ? "整格" : Part(DragItem.Row(0))) + (gap >= 0 ? "    /    插入此处" : "    /    移至末尾");
                }
                else if (sourceRow >= 0 && over == source)
                {
                    int to = RowAt(source,bar[source],mouse);
                    if (to >= 0 && to != sourceRow) reorder = to;
                    hint = reorder < 0 ? "松开取消" : Part(DragItem.Row(0)) + "    /    移到第 " + (reorder+1) + " 行";
                }
                else if (over < 0 || over == source) hint = "松开取消";
                else if (Whole) hint = "第 " + (source+1) + " 格  ⇄  第 " + (over+1) + " 格";
                else
                {
                    var entry=DragItem.Row(0);
                    var joined=bar[over].Add(entry.id,entry.rank);
                    hint = joined == null ? Name(entry.id) + " 最多 ×" + DojoSlot.MaxRank + "，无法放入"
                        : !Enabled(joined,entry.id) ? RowHelp(joined,entry.id)
                        : Part(entry) + " 放入第 " + (over+1) + " 格    /    出招    " + Summary(joined);
                }
            }
            else if (recipes && recipeGroup==ArtGroup) hint = "对应元素 ×2 改变动作    /    后两格加入剑气 ×3    /    按住可接居合";
            else if (notice != null && Time.unscaledTime < noticeUntil) hint = notice;
            else if (cursor >= 0) hint = "已选第 " + (cursor+1) + " 格    /    出招    " + Summary(bar[cursor]) + "    /    点下方词条加入";
            else if (over >= 0 && over < bar.Count)
                hint = (bar[over].RowCount>MaxVisible ? "滚轮查看全部 " + bar[over].RowCount + " 行" :
                    HandleRect(over).Contains(mouse) ? "拖动整格" :
                    RowAt(over,bar[over],mouse) >= 0 ? "拖动这一行    /    右键减一份" : "点击选中格子")
                    + "    /    出招    " + Summary(bar[over]);
            var arena = ArenaRect;
            Text(210,90,arena.x-228,45,hint,17,moving ? Light : Sub,false,TextAnchor.MiddleRight);
            bool hoverArena = !Held && arena.Contains(mouse);
            Frame(arena,hoverArena ? Light : Rim,hoverArena ? Slate : Panel);
            Keycap(arena.x+12,arena.y+6,"M");
            Text(arena.x+42,arena.y,arena.width-50,arena.height,ArenaName+"  ·  切换地图",17,Light,true,TextAnchor.MiddleCenter);
            for (int i=0; i<Slots; ++i)
            {
                Rect rect = SlotRect(i);
                bool has = i < bar.Count;
                bool target = moving && over == i && source != i;
                bool selected = !moving && cursor == i;
                bool lifted = moving && source == i && Whole;
                if (has || target)
                {
                    bool emph = selected || target;
                    Frame(rect,emph ? Light : lifted ? Faint : Rim,emph ? Slate : Panel);
                    if (target || selected) Frame(Inset(rect,5),Light,Slate);
                }
                else DashBox(rect,Faint);
                Text(rect.x+10,rect.y+5,30,26,(i+1).ToString(),16,has?Sub:Rim,true);
                if (has)
                {
                    Rect handle = HandleRect(i);
                    bool hoverHandle = !Held && handle.Contains(mouse);
                    if (hoverHandle) Frame(handle,Light,Slate);
                    DrawGrip(handle, lifted ? Faint : hoverHandle ? Light : Sub);
                    if (bar[i].RowCount>MaxVisible)
                    {
                        Button(ScrollRect(i,false),"↑",false,firstRows[i]>0,15);
                        Button(ScrollRect(i,true),"↓",false,firstRows[i]+MaxVisible<bar[i].RowCount,15);
                    }
                    Lines(rect,bar[i],lifted ? Faint : Light,moving && source==i ? sourceRow : -1,
                        over==i ? reorder : -1,firstRows[i]);
                    if (Mage && bar[i].HasStrike)
                        Text(rect.x,rect.yMax,rect.width,27,CastStage(bar[i]),16,lifted?Faint:Light,true,TextAnchor.MiddleCenter);
                }
                if (i == 0) continue;
                Rect between = GapRect(i);
                bool insert = moving && gap == i;
                if (insert) Fill(between.center.x-2,between.y+7,4,between.height-14,Light);
                Fill(between.x,between.center.y-18,between.width,36,Ink);
                bool link=!insert && HasStarLink(bar,i);
                if(link) Text(between.x,between.center.y-40,between.width,24,"连",15,Mint,true,TextAnchor.MiddleCenter);
                Text(between.x,between.y,between.width,between.height,insert?"＋":"→",24,link?Mint:Light,true,TextAnchor.MiddleCenter);
            }

            Palette(bar,count,data.Profile);
            if (deleting)
            {
                Frame(Bin,Light,Slate);
                Text(Bin.x,Bin.y,Bin.width,Bin.height,binLabel,20,Light,true,TextAnchor.MiddleCenter);
            }
            else
            {
                DashBox(Bin,Rim);
                Text(Bin.x,Bin.y+3,Bin.width,29,"拖到这里移除",19,Light,true,TextAnchor.MiddleCenter);
                Text(Bin.x+5,Bin.y+31,Bin.width-10,23,"拖词条删一行 · 拖把手删整格",14,Sub,false,TextAnchor.MiddleCenter);
            }
            var mode = ModeRect;
            bool hoverMode = !Held && mode.Contains(pointer);
            Frame(mode,hoverMode ? Light : Rim,hoverMode ? Slate : Panel);
            Keycap(mode.x+16,mode.y+17,"G");
            Text(mode.x+52,mode.y+3,mode.width-64,29,ModeLabel,19,Light,true,TextAnchor.MiddleCenter);
            Text(mode.x+52,mode.y+30,mode.width-64,23,"当前 · "+TargetName+" ×"+count,15,Sub,false,TextAnchor.MiddleCenter);
            Button(Presets,recipes?"返回词条":"连段预设",recipes);
            Button(UndoButton,"撤销",false,history.Count>0);
            Button(Finish,"完成并试招    Tab / Esc",true,true,20);

            if (moving && !deleting)
            {
                float height = Whole ? Mathf.Min(636,DragItem.RowCount*33+37) : 40;
                float width = Whole ? 144 : 128;
                var ghost = new Rect(Mathf.Clamp(mouse.x+14,5,W-width-5),Mathf.Clamp(mouse.y+13,5,H-height-4),width,height);
                Frame(ghost,Light,Panel);
                if (Whole)
                {
                    DrawGrip(new Rect(ghost.center.x-26,ghost.y+5,52,24),Light);
                    Lines(ghost,DragItem,Light);
                }
                else Text(ghost.x,ghost.y,width,height,Part(DragItem.Row(0)),20,Light,true,TextAnchor.MiddleCenter);
            }
        }

        static void DrawGrip(Rect handle, Color color)
        {
            for (int g=-1; g<=1; g++)
                for (int j=0; j<2; j++)
                    Fill(handle.center.x+g*10-4,handle.center.y-4+j*6,8,2,color);
        }

        void Lines(Rect rect, DojoSlot s, Color color, int liftedRow=-1, int targetRow=-1, int start=-1)
        {
            // The floating grip preview can be taller and show every row.
            int length=start<0 ? s.RowCount : Math.Min(s.RowCount,MaxVisible);
            for (int j=0; j<length; j++)
            {
                int i=Math.Max(0,start)+j;
                var row=s.Row(i);
                var line=RowRect(rect,j,length);
                bool hover = targetRow==i || !Held && line.Contains(pointer);
                bool active=Enabled(s,row.id);
                Frame(line,hover ? Light : Faint,hover ? Slate : Ink);
                if (!active) Text(line.x+5,line.y,15,line.height,"备",12,Sub);
                Text(line.x,line.y,line.width,line.height,Part(row),
                    Mathf.Min(20,(int)line.height-4),i==liftedRow ? Faint : !active ? Sub : color,active,TextAnchor.MiddleCenter);
            }
        }

        void Keycap(float x,float y,string key)
        {
            Fill(x,y,25,25,Light);
            Text(x,y,25,25,key,16,Ink,true,TextAnchor.MiddleCenter);
        }

        void HeroHealth(Color glass)
        {
            int hp = Mathf.Clamp(Health,0,SentinelRules.HeroMax);
            float fraction = hp/(float)SentinelRules.HeroMax;
            Color fill = fraction <= .25f ? C(0xff7966) : C(0x77e6c9);
            Text(34,53,39,26,"生命",15,Light,true);
            Fill(77,58,172,16,Slate);
            if (hp>0) Fill(79,60,Mathf.Max(1,Mathf.Round(168*fraction)),12,fill);
            for (int i=1; i<6; i++) Fill(79+i*28,60,2,12,Slate);
            Text(253,53,83,26,hp+" / "+SentinelRules.HeroMax,15,Light,true,TextAnchor.MiddleRight);
            if (string.IsNullOrEmpty(DuelHint)) return;
            Fill(18,119,334,34,glass);
            Text(34,119,302,34,DuelHint,16,Light,true);
        }

        void Hud(DojoLoadout data, float w, float h, int count, string current, int hits, string totalDamage)
        {
            var glass = C(0x06121e,.88f);
            Fill(18,18,334,Fighting ? 97 : 68,glass);
            Text(34,21,171,31,ArenaName+" · "+TargetName+" ×"+count,17,Light,true);
            Keycap(211,24,"G");
            Text(243,21,101,31,ModeLabel,15,Light);
            if (Fighting) HeroHealth(glass);
            float statsY = Fighting ? 81 : 52;
            Text(34,statsY,171,26,"命中 "+hits+"    总伤害 "+totalDamage,15,Sub);
            Keycap(211,statsY,"M");
            Text(243,statsY,101,26,"切换地图",15,Light);
            Fill(w-416,18,398,42,glass);
            Text(w-408,18,382,42,"T 加"+TargetName+"   R 复位   F 模拟受击   Tab 编织   Esc 换人 / 暂停",17,Light,false,TextAnchor.MiddleCenter);
            if (!string.IsNullOrEmpty(current))
            {
                Fill(w-318,64,300,36,glass);
                Text(w-311,64,286,36,current,16,Light,true,TextAnchor.MiddleCenter);
            }
            for (int j=0; j<4; j++)
            {
                var bar = data.Bar(j);
                float x = 18 + (j/2)*(w*.5f-4), y = h-108+(j%2)*46;
                Fill(x,y,72,43,Light);
                Text(x,y,72,43,Keys[j],16,Ink,true,TextAnchor.MiddleCenter);
                if (bar.Count==0) Text(x+80,y,74,43,"未配置",15,Light);
                for (int i=0; i<bar.Count; i++)
                {
                    float at=x+75+i*92;
                    var s=bar[i];
                    Fill(at,y,89,43,glass);
                    DrawBinding(j,i,at,y,s);
                }
            }
        }

        static Rect Inset(Rect r, float d) => new Rect(r.x+d,r.y+d,r.width-2*d,r.height-2*d);
        static void Fill(float x,float y,float w,float h,Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.color=c;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        static void Frame(Rect r, Color border, Color inside)
        {
            if (Event.current.type != EventType.Repaint) return;
            Fill(r.x+3,r.y,r.width-6,r.height,border);
            Fill(r.x,r.y+3,r.width,r.height-6,border);
            Fill(r.x+2,r.y+2,r.width-4,r.height-4,inside);
        }
        static void DashBox(Rect r, Color border)
        {
            if (Event.current.type != EventType.Repaint) return;
            for (int i=0; i<2; i++)
            {
                for (float x=0; x<r.width; x+=15)
                    Fill(r.x+x,r.y+i*(r.height-2),Mathf.Min(9,r.width-x),2,border);
                for (float y=0; y<r.height; y+=15)
                    Fill(r.x+i*(r.width-2),r.y+y,2,Mathf.Min(9,r.height-y),border);
            }
        }
        void Button(Rect r,string name,bool chosen=false,bool enabled=true,int size=19)
        {
            bool hover = enabled && !Held && r.Contains(pointer);
            Frame(r,chosen || hover ? Light : enabled ? Rim : Faint,chosen ? Light : hover ? Slate : Panel);
            Text(r.x+5,r.y,r.width-10,r.height,name,size,!enabled ? Faint : chosen ? Ink : Light,true,TextAnchor.MiddleCenter);
        }
        void Text(float x,float y,float w,float h,string value,int size,Color color,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
        {
            if (Event.current.type != EventType.Repaint) return;
            content.text=value;
            label.fontSize=size;
            label.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            label.alignment=align;
            label.normal.textColor=color;
            float width=label.CalcSize(content).x;
            if (width>w) label.fontSize=Mathf.Max(10,Mathf.FloorToInt(size*w/width));
            GUI.Label(new Rect(x,y,w,h),content,label);
        }
        public void Dispose()
        {
            CancelDrag();
            if (font != null && !borrowedFont) UnityEngine.Object.Destroy(font);
            if (disc) UnityEngine.Object.Destroy(disc);
            foreach(var texture in glyphs.Values) UnityEngine.Object.Destroy(texture);
            glyphs.Clear();
            font=null;
            label=null;
        }
    }
}
