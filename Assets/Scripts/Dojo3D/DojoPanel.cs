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
        const float W = 1120, H = 628;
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
        int source = -1, action = -1;
        Vector2 down, pointer;
        bool pressed;
        bool Held => source >= 0 || action >= 0;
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
        public static string Summary(DojoSlot s) => Part(s.First,s.FirstRank) +
            (s.Fused ? "＋" + Part(s.Second,s.rank) : "");
        internal static Rect SlotRect(int index) => new Rect(38 + 180*index,147,144,145);
        internal static Rect GapRect(int boundary) => new Rect(38 + 180*boundary - 36,147,36,145);
        internal static Rect ActionRect(int index) => new Rect(38 + 117*index,399,108,66);
        internal static Rect Bin => new Rect(22,542,219,59);
        // Use the label's actual bounds for both drawing and picking. The handle
        // and padding belong to the whole group. Only the bin splits a group.
        static Rect LineRect(Rect rect, bool fused, bool lower, bool ghost = false)
        {
            float y = rect.center.y + (ghost ? 0 : 7);
            if (fused) y += lower ? 19 : -19;
            return new Rect(rect.x + 6, y - 18, rect.width - 12, 36);
        }
        enum Removal { Group, Upper, Lower }
        Removal RemovalAt(int index, DojoSlot slot)
        {
            if (!slot.Fused) return Removal.Group;
            var rect = SlotRect(index);
            if (LineRect(rect, true, false).Contains(down)) return Removal.Upper;
            if (LineRect(rect, true, true).Contains(down)) return Removal.Lower;
            return Removal.Group;
        }
        internal static Rect TabRect(int index) => new Rect(249+index*187,17,175,51);
        internal static Rect Finish => new Rect(850,542,248,59);
        static Rect Close => new Rect(1044,17,54,51);
        static Rect Presets => new Rect(554,542,154,59);
        static Rect UndoButton => new Rect(721,542,116,59);
        static Rect RecipeRect(int i) => new Rect(38+351*(i%3),397+52*(i/3),342,44);
        static Rect Fewer => new Rect(85,473,35,34);
        static Rect More => new Rect(197,473,35,34);
        static Rect Reset => new Rect(245,473,96,34);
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
            source = action = -1;
            pressed = false;
        }
        internal void BeginDrag(DojoLoadout data, Vector2 point)
        {
            CancelDrag();
            notice = null;
            down = point;
            int index = SlotAt(point);
            if (index >= 0 && index < data.Bar(side).Count) source = index;
            else if (!recipes)
                for (int i=0; i<Actions.Length; i++)
                    if (ActionRect(i).Contains(point)) { action=i; break; }
        }

        internal void ReduceAt(DojoLoadout data, Vector2 point)
        {
            var bar = data.Bar(side);
            int i = SlotAt(point);
            if (i < 0 || i >= bar.Count) return;
            var edited = new List<DojoSlot>(bar);
            var reduced = bar[i].Reduce(point.y >= SlotRect(i).center.y + 7);
            if (reduced == null) edited.RemoveAt(i);
            else edited[i] = reduced;
            Commit(bar,edited);
        }

        // One hit test for clicks, pointer release, and the in-game input checks.
        // Dropping a whole slot on another slot never recombines their components.
        internal void EndDrag(DojoLoadout data, Vector2 point)
        {
            if (!Held) return;
            var bar = data.Bar(side);
            int from = source, item = action;
            CancelDrag();
            int target = SlotAt(point), boundary = BoundaryAt(point);
            if ((point-down).sqrMagnitude < 25)
            {
                if (from >= 0) { cursor = cursor == from ? -1 : from; return; }
                target = cursor < 0 ? bar.Count : cursor;
            }
            var edited = new List<DojoSlot>(bar);
            if (from >= 0)
            {
                if (Bin.Contains(point))
                {
                    var slot = bar[from];
                    switch (RemovalAt(from, slot))
                    {
                        case Removal.Upper: edited[from] = new DojoSlot(slot.Second, slot.rank); break;
                        case Removal.Lower: edited[from] = new DojoSlot(slot.First, slot.FirstRank); break;
                        default: edited.RemoveAt(from); break;
                    }
                }
                else if (boundary >= 0 || target >= bar.Count)
                {
                    if (!DojoEdit.Insert(edited,from,boundary >= 0 ? Math.Min(boundary,bar.Count) : bar.Count)) return;
                }
                else if (!DojoEdit.Swap(edited,from,target)) return;
            }
            else
            {
                string id = Actions[item];
                if (boundary >= 0 || target >= bar.Count)
                {
                    if (bar.Count == Slots) { Say("六格已满，仍可叠加或换位"); return; }
                    edited.Insert(boundary >= 0 ? Math.Min(boundary,bar.Count) : bar.Count, new DojoSlot(id));
                }
                else if (target >= 0)
                {
                    var old = bar[target];
                    var joined = old.Add(id);
                    if (joined == null)
                    {
                        Say(id == old.First || id == old.Second ? Name(id) + " 已达到 ×6" : "无法同格，已保留原动作");
                        return;
                    }
                    edited[target] = joined;
                }
                else return;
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
            if (Held) { EndDrag(data,pointer); return; }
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
                float scale = Open ? Scale : Mathf.Min(Screen.width/1312f,Screen.height/738f);
                if (scale <= 0) return;
                var pos = Vector3.zero;
                if (Open)
                {
                    Fill(0,0,Screen.width,Screen.height,C(0x020712,.73f));
                    pos = Offset;
                }
                GUI.matrix = Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(scale,scale,1));
                if (Open) Editor(data,count);
                else Hud(data,Screen.width/scale,Screen.height/scale,count,current,hits,totalDamage);
            }
            finally { GUI.matrix = saved; GUI.color = tint; GUI.depth = depth; }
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
            Frame(new Rect(20,89,1080,233),Rim,Ink);
            Text(39,94,255,49,"→  连段顺序",24,Light,true);
            string hint = "拖动整格换位    /    拖到箭头插入";
            string binLabel = "移除整格";
            if (moving)
            {
                if (deleting)
                {
                    var slot = bar[source];
                    var removal = RemovalAt(source, slot);
                    if (removal == Removal.Group)
                        hint = "移除第 " + (source+1) + " 格    " + Summary(slot);
                    else
                    {
                        bool upper = removal == Removal.Upper;
                        string first = Part(slot.First, slot.FirstRank), second = Part(slot.Second, slot.rank);
                        binLabel = "移除 " + (upper ? first : second);
                        hint = "第 " + (source+1) + " 格    " + binLabel + "    /    保留 " + (upper ? second : first);
                    }
                }
                else if (gap >= 0) hint = action >= 0 && bar.Count == Slots ? "六格已满" : "插入此处";
                else if (over >= bar.Count) hint = "移至末尾";
                else if (over < 0 || over == source) hint = "松开取消";
                else if (source >= 0) hint = "第 " + (source+1) + " 格  ⇄  第 " + (over+1) + " 格";
                else
                {
                    var joined = bar[over].Add(Actions[action]);
                    hint = joined == null ? "保留原动作" : Summary(joined);
                }
            }
            else if (notice != null && Time.unscaledTime < noticeUntil) hint = notice;
            else if (cursor >= 0) hint = "已选第 " + (cursor+1) + " 格，点选下方动作加入";
            Text(314,96,766,45,hint,17,moving ? Light : Sub,false,TextAnchor.MiddleRight);
            for (int i=0; i<Slots; ++i)
            {
                Rect rect = SlotRect(i);
                bool has = i < bar.Count;
                bool target = moving && over == i;
                bool selected = !moving && cursor == i;
                bool lifted = moving && source == i;
                if (has || target)
                {
                    bool emph = selected || target || !Held && over == i;
                    Frame(rect,emph ? Light : lifted ? Faint : Rim,emph ? Slate : Panel);
                    if (target || selected) Frame(Inset(rect,5),Light,Slate);
                }
                else DashBox(rect,Faint);
                Text(rect.x+10,rect.y+5,30,26,(i+1).ToString(),16,has?Sub:Rim,true);
                if (has)
                {
                    for (int g=-1; g<=1; g++)
                        for (int j=0; j<2; j++)
                            Fill(rect.center.x+g*9-3,rect.y+13+j*5,6,2,Sub);
                    Lines(rect,bar[i],lifted ? Faint : Light);
                }
                if (i == 0) continue;
                Rect between = GapRect(i);
                bool insert = moving && gap == i;
                if (insert) Fill(between.center.x-2,between.y+7,4,between.height-14,Light);
                Fill(between.x,between.center.y-18,between.width,36,Ink);
                Text(between.x,between.y,between.width,between.height,insert?"＋":"→",24,Light,true,TextAnchor.MiddleCenter);
            }

            Frame(new Rect(20,339,1080,179),Rim,Ink);
            Text(39,344,212,49,recipes?"连段预设":"基础动作",24,Light,true);
            Text(250,346,827,45,recipes?"点选整套替换当前按键，可撤销":"拖入格子组合或叠加    /    右键点动作减少一份",17,Sub,false,TextAnchor.MiddleRight);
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
                Text(38,472,420,36,"木桩",16,Sub);
                Button(Fewer,"−",false,count>1);
                Text(120,473,77,34,count+" / 12",16,Light,false,TextAnchor.MiddleCenter);
                Button(More,"＋",false,count<12);
                Button(Reset,"复位木桩",false,true,15);
                Text(357,472,722,36,"同一动作最多 ×6     ·     蓄力 → 逆横斩 / 上挑 可接居合",16,Sub,false,TextAnchor.MiddleRight);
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
            Text(270,545,255,52,"Tab / Esc  返回演武场",16,Sub);
            Button(Presets,recipes?"基础动作":"连段预设",recipes);
            Button(UndoButton,"撤销",false,history.Count>0);
            Button(Finish,"完成并试招",true,true,23);

            if (moving && !deleting)
            {
                var item = source >= 0 ? bar[source] : new DojoSlot(Actions[action]);
                float height = item.Fused ? 89 : 53;
                var ghost = new Rect(Mathf.Clamp(mouse.x+14,5,W-151),Mathf.Clamp(mouse.y+13,5,H-height-4),144,height);
                Frame(ghost,Light,Panel);
                Lines(ghost,item,Light,true);
            }
        }

        void Lines(Rect rect, DojoSlot s, Color color, bool ghost=false)
        {
            void DrawLine(bool lower, string value)
            {
                var line = LineRect(rect, s.Fused, lower, ghost);
                Text(line.x,line.y,line.width,line.height,value,21,color,true,TextAnchor.MiddleCenter);
            }
            DrawLine(false, Part(s.First,s.FirstRank));
            if (s.Fused) DrawLine(true, Part(s.Second,s.rank));
        }

        void Hud(DojoLoadout data, float w, float h, int count, string current, int hits, string totalDamage)
        {
            var glass = C(0x06121e,.88f);
            Fill(18,18,280,68,glass);
            Text(35,21,248,31,"月泉演武场   ·   木桩 "+count,18,Light,true);
            Text(35,52,248,26,"命中 "+hits+"    总伤害 "+totalDamage,15,Sub);
            Fill(w-416,18,398,42,glass);
            Text(w-408,18,382,42,"T 加木桩   R 复位   F 试挡   Tab 编织   Esc 返回",17,Light,false,TextAnchor.MiddleCenter);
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
