using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Moonwell.Dojo3D
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class DojoPanel : IDisposable
    {
        const int Slots = DojoEdit.Capacity;
        const float W = 1120, H = 716;
        static readonly Color Ink = C(0x060d1d), Panel = C(0x0c1629), Slate = C(0x182841),
            Rim = C(0x94b0cf), Light = C(0xfff9e6), Sub = C(0xb7c9df), Faint = C(0x59708d);
        static Color C(int rgb, float alpha = 1f) => new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);
        static readonly string[] Tabs = { "鼠标左键", "鼠标右键", "空格", "左 Shift" };
        static readonly string[] Keys = { "左键", "右键", "空格", "左 Shift" };
        static readonly string[] Actions = { "slash","reverse","rise","cleave","thrust","charge","guard","jump","dash" };
        static readonly string[] Names = { "横斩","逆横斩","上挑","下劈","突刺","蓄力","格挡","跳跃","闪避" };
        static readonly DojoSlot[][] Recipes = {
            new[] { new DojoSlot("slash"), new DojoSlot("reverse"), new DojoSlot("rise",3), new DojoSlot("cleave",3) },
            new[] { new DojoSlot("slash"), new DojoSlot("charge",3), new DojoSlot("reverse",6) },
            new[] { new DojoSlot("charge",3), new DojoSlot("rise",6), new DojoSlot("cleave",6) },
            new[] { new DojoSlot("thrust",6), new DojoSlot("slash",3) },
            new[] { new DojoSlot("FC",3), new DojoSlot("reverse",3) },
            new[] { new DojoSlot("JU"), new DojoSlot("cleave",3) }
        };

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
        internal enum PauseAction { None, Resume, Edit, Display, Exit }
        static int PauseCount => Application.isEditor ? 2 : 4;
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
                cursor = -1;
                notice = null;
                recipes = false;
            }
        }

        static string Name(string id) => Names[Array.IndexOf(Actions, id)];
        static string Part(string id, int rank) => Name(id) + " ×" + rank;
        static string Part(DojoRow row) => Part(row.id, row.rank);
        public static string Summary(DojoSlot s) => Part(s.First,s.FirstRank) +
            (s.Fused ? "＋" + Part(s.Second,s.rank) : "");
        internal static Rect SlotRect(int index) => new Rect(38 + 180*index,140,144,252);
        internal static Rect HandleRect(int index)
        {
            var slot = SlotRect(index);
            return new Rect(slot.center.x-26,slot.y+5,52,24);
        }
        internal static Rect GapRect(int boundary) => new Rect(SlotRect(boundary).x-36,140,36,252);
        internal static Rect ActionRect(int index) => new Rect(38 + 117*index,487,108,66);
        internal static Rect Bin => new Rect(22,630,219,59);
        // All nine distinct actions fit. Keep the handle outside the row hit areas.
        internal static Rect RowRect(int slot, int row, int count) => RowRect(SlotRect(slot),row,count);
        static Rect RowRect(Rect rect, int row, int count)
        {
            const float top = 32;
            float step = Mathf.Min(49, Mathf.Floor((rect.height-top-5)/count));
            float gap = step >= 36 ? 6 : 3;
            return new Rect(rect.x+8,rect.y+top+row*step,rect.width-16,step-gap);
        }
        static int RowAt(int index, DojoSlot slot, Vector2 point)
        {
            for (int i=0; i<slot.RowCount; i++)
                if (RowRect(index,i,slot.RowCount).Contains(point)) return i;
            return -1;
        }
        internal static Rect TabRect(int index) => new Rect(249+index*187,17,175,51);
        internal static Rect Finish => new Rect(850,630,248,59);
        static Rect Close => new Rect(1044,17,54,51);
        static Rect Presets => new Rect(554,630,154,59);
        static Rect UndoButton => new Rect(721,630,116,59);
        static Rect RecipeRect(int i) => new Rect(38+351*(i%3),485+52*(i/3),342,44);
        static Rect Fewer => new Rect(85,561,35,34);
        static Rect More => new Rect(197,561,35,34);
        static Rect Reset => new Rect(245,561,96,34);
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
            bar.AddRange(last.slots);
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
                    DragItem = new DojoSlot(row.id,row.rank);
                }
                return;
            }
            if (recipes) return;
            for (int i=0; i<Actions.Length; i++)
                if (ActionRect(i).Contains(point))
                {
                    action=i;
                    DragItem=new DojoSlot(Actions[i]);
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
            int target = SlotAt(point), boundary = BoundaryAt(point);
            if ((point-down).sqrMagnitude < 25)
            {
                if (from >= 0) { cursor = cursor == from ? -1 : from; return; }
                target = cursor < 0 ? bar.Count : cursor;
            }
            if (item == null) return;
            var edited = new List<DojoSlot>(bar);
            if (from >= 0 && Bin.Contains(point))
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
                int to = RowAt(from,bar[from],point);
                if (to < 0 || to == row) return;
                edited[from] = bar[from].MoveRow(row,to);
            }
            else
            {
                var joined = bar[target].Add(item.id,item.rank);
                if (joined == null)
                {
                    Say(Name(item.id) + " 最多 ×" + DojoSlot.MaxRank + "，已保留原配置");
                    return;
                }
                edited[target] = joined;
                if (from >= 0) RemoveSource(edited,from,row);
            }
            Commit(bar,edited);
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
                if (button.Contains(down) && button.Contains(pointer)) return (PauseAction)(i+1);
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
            if (Click(UndoButton)) { Undo(data); return; }
            if (Click(Presets)) { recipes=!recipes; cursor=-1; return; }
            for (int i=0; i<Tabs.Length; i++)
                if (Click(TabRect(i))) { Selected=i; return; }
            if (SlotAt(pointer) >= 0) cursor=-1;
            if (!recipes)
            {
                if (Click(Fewer) && count>1) setCount(count-1);
                if (Click(More) && count<12) setCount(count+1);
                if (Click(Reset)) reset();
                return;
            }
            for (int i=0; i<Recipes.Length; i++)
                if (Click(RecipeRect(i)))
                {
                    Commit(data.Bar(side),new List<DojoSlot>(Recipes[i]));
                    recipes=false;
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
            Text(W*.5f-154,PauseTop+14,308,57,"演武暂停",29,Light,true,TextAnchor.MiddleCenter);
            Button(PauseButton(0),"继续演武    Esc",true);
            Button(PauseButton(1),"武技编织    Tab");
            if (Application.isEditor) return;
            Button(PauseButton(2),Screen.fullScreen ? "切到窗口    F11" : "切到全屏    F11");
            Button(PauseButton(3),"退出游戏");
        }

        void Editor(DojoLoadout data, int count)
        {
            Fill(0,0,W,H,Ink);
            Text(29,14,205,57,"武技编织",36,Light,true);
            for (int i=0; i<Tabs.Length; i++)
                Button(TabRect(i),Tabs[i],i==side);
            Button(Close,"×");

            var bar = data.Bar(side);
            var mouse = pointer;
            bool moving = Held && (mouse-down).sqrMagnitude >= 25;
            bool deleting = moving && source >= 0 && Bin.Contains(mouse);
            int over = SlotAt(mouse), gap = BoundaryAt(mouse);
            Frame(new Rect(20,86,1080,323),Rim,Ink);
            Text(39,88,255,49,"→  连段顺序",24,Light,true);
            string hint = "拖顶部 === 移动整格    /    拖动作只移动这一行    /    拖到箭头插入";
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
                    var joined = bar[over].Add(DragItem.id,DragItem.rank);
                    hint = joined == null ? Name(DragItem.id) + " 最多 ×" + DojoSlot.MaxRank + "，无法放入"
                        : Part(DragItem.Row(0)) + " 放入第 " + (over+1) + " 格    /    出招    " + Summary(joined);
                }
            }
            else if (notice != null && Time.unscaledTime < noticeUntil) hint = notice;
            else if (cursor >= 0) hint = "已选第 " + (cursor+1) + " 格    /    出招    " + Summary(bar[cursor]) + "    /    点下方动作加入";
            else if (over >= 0 && over < bar.Count)
                hint = (HandleRect(over).Contains(mouse) ? "拖动整格" :
                    RowAt(over,bar[over],mouse) >= 0 ? "拖动这一行    /    右键减一份" : "点击选中格子")
                    + "    /    出招    " + Summary(bar[over]);
            Text(314,90,766,45,hint,17,moving ? Light : Sub,false,TextAnchor.MiddleRight);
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
                    Lines(rect,bar[i],lifted ? Faint : Light, moving && source == i ? sourceRow : -1,
                        over == i ? reorder : -1);
                }
                if (i == 0) continue;
                Rect between = GapRect(i);
                bool insert = moving && gap == i;
                if (insert) Fill(between.center.x-2,between.y+7,4,between.height-14,Light);
                Fill(between.x,between.center.y-18,between.width,36,Ink);
                Text(between.x,between.y,between.width,between.height,insert?"＋":"→",24,Light,true,TextAnchor.MiddleCenter);
            }

            Frame(new Rect(20,427,1080,179),Rim,Ink);
            Text(39,432,212,49,recipes?"连段预设":"基础动作",24,Light,true);
            Text(250,434,827,45,recipes?"点选整套替换当前按键，可撤销":"拖入格子向下追加    /    同名叠加    /    右键点动作减少一份",17,Sub,false,TextAnchor.MiddleRight);
            if (recipes)
            {
                for (int i=0; i<Recipes.Length; i++)
                {
                    var row = Recipes[i];
                    Button(RecipeRect(i),string.Join(" → ",Array.ConvertAll(row,Summary)),false,true,15);
                }
            }
            else
            {
                for (int i=0; i<Actions.Length; i++)
                {
                    Rect rect = ActionRect(i);
                    bool active = i == action || (!Held && rect.Contains(mouse));
                    Frame(rect,active ? Light : Rim,active ? Slate : Panel);
                    Text(rect.x,rect.y,rect.width,rect.height,Names[i],21,Light,true,TextAnchor.MiddleCenter);
                }
                Text(38,560,420,36,"木桩",16,Sub);
                Button(Fewer,"−",false,count>1);
                Text(120,561,77,34,count+" / 12",16,Light,false,TextAnchor.MiddleCenter);
                Button(More,"＋",false,count<12);
                Button(Reset,"复位木桩",false,true,15);
                Text(357,560,722,36,"同名最多 ×6    ·    同格叠加跳高或闪避距离，分格连续释放",16,Sub,false,TextAnchor.MiddleRight);
            }
            if (deleting)
            {
                Frame(Bin,Light,Slate);
                Text(Bin.x,Bin.y,Bin.width,Bin.height,binLabel,20,Light,true,TextAnchor.MiddleCenter);
            }
            else
            {
                DashBox(Bin,Rim);
                Text(Bin.x,Bin.y+3,Bin.width,29,"拖到这里移除",19,Light,true,TextAnchor.MiddleCenter);
                Text(Bin.x+5,Bin.y+31,Bin.width-10,23,"拖动作删一行 · 拖把手删整格",14,Sub,false,TextAnchor.MiddleCenter);
            }
            Text(270,633,255,52,"Tab / Esc  返回演武场",16,Sub);
            Button(Presets,recipes?"基础动作":"连段预设",recipes);
            Button(UndoButton,"撤销",false,history.Count>0);
            Button(Finish,"完成并试招",true,true,23);

            if (moving && !deleting)
            {
                float height = Whole ? DragItem.RowCount*33+37 : 40;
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

        void Lines(Rect rect, DojoSlot s, Color color, int liftedRow=-1, int targetRow=-1)
        {
            for (int i=0; i<s.RowCount; i++)
            {
                var line = RowRect(rect,i,s.RowCount);
                bool hover = targetRow==i || !Held && line.Contains(pointer);
                Frame(line,hover ? Light : Faint,hover ? Slate : Ink);
                Text(line.x,line.y,line.width,line.height,Part(s.Row(i)),
                    Mathf.Min(20,(int)line.height-4),i==liftedRow ? Faint : color,true,TextAnchor.MiddleCenter);
            }
        }

        void Hud(DojoLoadout data, float w, float h, int count, string current, int hits, string totalDamage)
        {
            var glass = C(0x06121e,.88f);
            Fill(18,18,280,68,glass);
            Text(35,21,248,31,"月泉演武场   ·   木桩 "+count,18,Light,true);
            Text(35,52,248,26,"命中 "+hits+"    总伤害 "+totalDamage,15,Sub);
            Fill(w-416,18,398,42,glass);
            Text(w-408,18,382,42,"T 加木桩   R 复位   F 模拟受击   Tab 编织   Esc 暂停",17,Light,false,TextAnchor.MiddleCenter);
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
                    Text(at+1,y,87,s.Fused?22:43,Part(s.First,s.FirstRank),15,Light,false,TextAnchor.MiddleCenter);
                    if (s.Fused) Text(at+1,y+21,87,22,Part(s.Second,s.rank),15,Light,false,TextAnchor.MiddleCenter);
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
            if (font != null) UnityEngine.Object.Destroy(font);
            font=null;
            label=null;
        }
    }
}
