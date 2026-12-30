using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    // Input and persistence are owned by the scene. This panel only edits its loadout in place.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Immutable label, recipe and glyph tables.
    internal sealed class DojoPanel : IDisposable
    {
        const int Slots = 6;
        const float W = 1072, H = 632;
        static readonly Color Ink = C(0x081622), Panel = C(0x0e2332), Slate = C(0x152f40),
            Rim = C(0x335367), Light = C(0xf4f2df), Sub = C(0xabcad4), Mint = C(0x80ead6),
            Gold = C(0xffcc78), Violet = C(0xc1b7ff), Faint = C(0x708a98), Danger = C(0xffaa95);
        static Color C(int rgb, float alpha = 1f) => new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

        static readonly string[][] Pages = {
            new [] { "slash","reverse","rise","cleave","thrust","charge","guard","jump","dash" },
            new [] { "FH","FR","FU","FD","FP","FC" },
            new [] { "JH","JR","JU","JD","JP","JC","JF" }
        };
        static readonly string[] Categories = { "基础动作", "闪避融合", "跳跃融合" };
        static readonly Dictionary<string, string> Names = new Dictionary<string, string> {
            {"slash","横斩"},{"reverse","逆横斩"},{"rise","上挑"},{"cleave","下劈"},{"thrust","突刺"},
            {"charge","蓄力"},{"guard","格挡"},{"jump","跳跃"},{"dash","闪避"},
            {"FH","滑步横斩"},{"FR","滑步反斩"},{"FU","突进上挑"},{"FD","突进重劈"},{"FP","突进刺击"},{"FC","滑步收刀"},
            {"JH","腾身横斩"},{"JR","腾身反斩"},{"JU","升龙斩"},{"JD","跃起砸地"},{"JP","飞身刺"},{"JC","腾空收刀"},{"JF","飞跃"}
        };
        static readonly Dictionary<char, string> Components = new Dictionary<char, string> {
            {'H',"slash"},{'R',"reverse"},{'U',"rise"},{'D',"cleave"},{'P',"thrust"},{'C',"charge"},{'F',"dash"},{'J',"jump"}
        };
        static readonly string[] Presets = { "顺势四连", "镜花水月", "天隙追斩", "御剑横扫", "滑步拔刀", "空中追击" };
        static readonly string[] PresetNotes = { "横斩 → 逆横斩 → 上挑 → 下劈", "横斩 → 蓄力 → 逆横斩", "蓄力 → 上挑 → 下劈", "御剑飞行 → 回身横斩", "闪避＋蓄力 → 逆横斩", "跳跃＋上挑 → 下劈" };
        static readonly int[] GuardBonus = { 10,15,20,25,30,40 }, Stagger = { 100,115,130,150,175,200 }, ChargeBonus = { 0,10,20,30,40,60 };

        // Each glyph is drawn on a 12-pixel grid and tinted to match its bar.
        static readonly Dictionary<string, string> Glyphs = new Dictionary<string, string> {
            { "moon", "078/1e0/3c0/380/700/700/706/38e/3fc/1f8/0f0/000" },
            { "slash", "000/000/030/018/00c/006/1fe/ffc/7f0/000/000/000" },
            { "reverse", "000/000/0c0/180/300/600/7f8/3ff/0fe/000/000/000" },
            { "rise", "00e/03c/078/0e0/1c0/180/380/300/300/100/080/000" },
            { "cleave", "180/0e0/070/038/01c/01c/00c/00c/008/010/000/000" },
            { "thrust", "003/00f/03e/07c/0f8/1f0/2c0/580/200/500/c00/000" },
            { "guard", "060/1f8/7fe/606/666/666/666/324/39c/1f8/060/000" },
            { "dash", "000/070/038/01c/78e/007/38e/01c/038/070/000/000" },
            { "jump", "000/060/0f0/198/30c/606/060/0f0/198/30c/000/000" },
            { "charge", "060/060/060/0f0/1f8/fff/1f8/0f0/060/060/060/000" }
        };
        readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
        readonly GUIContent text = new GUIContent();
        Font font;
        GUIStyle label;
        bool open;
        int side, cursor, page;
        DojoLoadout undo;
        public bool Open
        {
            get => open;
            set { if (value && !open) { cursor = page = 0; undo = null; } open = value; }
        }
        public int Selected
        {
            get => side;
            set { if (side != value) cursor = page = 0; side = Mathf.Clamp(value, 0, 1); }
        }
        Color Accent => side == 0 ? Mint : Gold;

        static string Name(string id) => Names.TryGetValue(id, out string value) ? value : id;
        static bool Charge(string id) => id == "charge" || id == "FC" || id == "JC";
        static bool Fixed(string id) => id.Length == 2 && !Charge(id);
        static bool DrawCut(List<DojoSlot> bar, int i) => i > 0 && Charge(bar[i - 1].id) && (bar[i].id == "reverse" || bar[i].id == "rise");
        static string TierName(int rank, string first, string second, string last) => rank == 6 ? last : rank >= 3 ? second : first;
        static string Move(List<DojoSlot> bar, int i)
        {
            var s = bar[i];
            switch (s.id)
            {
                case "slash": return TierName(s.rank,"横斩","回身横斩","双重回旋斩");
                case "reverse": return DrawCut(bar,i) ? TierName(s.rank,"一闪","弦月","镜花水月") : TierName(s.rank,"逆横斩","双月反斩","乱月连斩");
                case "rise": return DrawCut(bar,i) ? TierName(s.rank,"破空","断流","天隙") : TierName(s.rank,"上挑","破空挑","双重升月");
                case "cleave": return TierName(s.rank,"下劈","沉锋劈","崩山连劈");
                case "thrust": return TierName(s.rank,"直刺","五月雨突","御剑飞行");
                default: return Name(s.id);
            }
        }
        static string Detail(List<DojoSlot> bar, int i)
        {
            var s = bar[i];
            int r = Mathf.Clamp(s.rank,1,6), k = r - 1;
            var fuse = s.id.Length == 2 ? Name(Components[s.id[0]]) + " ＋ " + Name(Components[s.id[1]]) + "  ·  " : "";
            if (Charge(s.id))
                return fuse + "收刀时间 −" + (k * 10) + "%   居合伤害 +" + ChargeBonus[k] + "%";
            if (DrawCut(bar,i))
                return "居合  /  " + (s.id == "rise" ? TierName(r,"短突挑飞","沿途挑飞","贯穿后剑痕爆发") : TierName(r,"160° 横扫","270° 回扫","360° 延迟环斩")) +
                    "   ·   蓄力增伤 +" + ChargeBonus[Mathf.Clamp(bar[i-1].rank,1,6)-1] + "%";
            if (Fixed(s.id)) return fuse + (s.id == "JD" ? "落地砸出冲击" : s.id == "JF" ? "减少高度与距离" : s.id[0]=='F' ? "滑步中出刀，位移与无敌缩短" : "腾空出刀，高度降低");
            switch (s.id)
            {
                case "guard": return "按 F 后倒数 0.65 秒  ·  僵直 " + Stagger[k] + "%   成功后下一招伤害 +" + GuardBonus[k] + "%";
                case "slash": return "×3 回身横扫   ·   ×6 换步再转一圈";
                case "reverse": return "×3 交叉双斩   ·   ×6 四次反切";
                case "rise": return "×3 沉身挑飞   ·   ×6 地面连续上挑两次";
                case "cleave": return "×3 双手重劈   ·   ×6 回弹后接第二记重劈";
                case "thrust": return "×3 五次连刺   ·   ×6 踏剑向前飞行";
                case "jump": return "升级仅增加跳跃高度";
                default: return "升级仅增加闪避距离";
            }
        }

        static void Copy(List<DojoSlot> from, List<DojoSlot> to)
        {
            to.Clear();
            foreach (var s in from) to.Add(new DojoSlot(s.id, s.rank));
        }
        void Remember(DojoLoadout d)
        {
            undo = new DojoLoadout { jump = d.jump, dash = d.dash, left = new List<DojoSlot>(), right = new List<DojoSlot>() };
            Copy(d.left, undo.left); Copy(d.right, undo.right);
        }
        static void Template(int i, List<DojoSlot> bar)
        {
            bar.Clear();
            void Add(string key, int rank = 1) => bar.Add(new DojoSlot(key,rank));
            switch (i)
            {
                case 0: Add("slash"); Add("reverse"); Add("rise",3); Add("cleave",3); break;
                case 1: Add("slash"); Add("charge",3); Add("reverse",6); break;
                case 2: Add("charge",3); Add("rise",6); Add("cleave",6); break;
                case 3: Add("thrust",6); Add("slash",3); break;
                case 4: Add("FC",3); Add("reverse",3); break;
                case 5: Add("JU"); Add("cleave",3); break;
            }
        }

        public void Draw(DojoLoadout data, int count, string current, int hits, string totalDamage, Action<int> changeDummies, Action reset)
        {
            if (!Open && Event.current.type != EventType.Repaint) return;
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
                float scale = Mathf.Min(Screen.width / (Open ? W + 24 : 1312f), Screen.height / (Open ? H + 24 : 738f));
                if (scale <= 0) return;
                var pos = Vector3.zero;
                if (Open)
                {
                    Fill(0,0,Screen.width,Screen.height,C(0x020a13,.7f));
                    pos = new Vector3(Mathf.Floor((Screen.width-W*scale)*.5f),Mathf.Floor((Screen.height-H*scale)*.5f),0);
                }
                GUI.matrix = Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(scale,scale,1));
                if (Open) Editor(data, count, changeDummies, reset);
                else Hud(data, Screen.width/scale, Screen.height/scale, count, current, hits, totalDamage);
            }
            finally { GUI.matrix = saved; GUI.color = tint; GUI.depth = depth; }
        }

        void Editor(DojoLoadout d, int count, Action<int> setCount, Action reset)
        {
            Box(0,0,W,H,Rim,Ink);
            Fill(1,1,W-2,63,Panel);
            Fill(0,0,W,3,Mint);
            Icon("moon",22,17,34,Gold);
            Text(67,13,180,42,"武 技 编 排",25,Light,true);
            Text(229,14,327,40,"选一格替换动作，或点 ＋ 追加下一招",16,Sub);
            Text(603,14,56,40,"木桩",16,Sub);
            if (Btn(657,16,36,35,"−",false,count>1)) setCount(count-1);
            Text(696,16,78,35,count+" / 12",17,Light,true,true);
            if (Btn(777,16,36,35,"＋",false,count<12)) setCount(count+1);
            if (Btn(825,16,107,35,"复位木桩")) reset();
            if (Btn(943,16,107,35,"撤销改动",false,undo!=null))
            {
                Copy(undo.left,d.left); Copy(undo.right,d.right);
                d.jump = undo.jump; d.dash = undo.dash; undo = null; cursor = page = 0;
            }
            if (Btn(22,80,145,40,"鼠标左键",side==0,true,Mint)) Selected=0;
            if (Btn(174,80,145,40,"鼠标右键",side==1,true,Gold)) Selected=1;
            var bar = side==0 ? d.left : d.right;
            cursor=Mathf.Clamp(cursor,0,Mathf.Min(Slots-1,bar.Count));
            bool valid=cursor<bar.Count;
            Text(340,80,114,40,bar.Count+" / 6 格",16,Sub);
            if (Btn(464,82,86,36,"前移",false,valid && cursor>0)) Shift(d,bar,-1);
            if (Btn(557,82,86,36,"后移",false,valid && cursor<bar.Count-1)) Shift(d,bar,1);
            if (Btn(650,82,90,36,"移除",false,valid && bar.Count>1,falseColor:Danger))
            {
                Remember(d); bar.RemoveAt(cursor); cursor = Mathf.Min(cursor,bar.Count-1);
            }
            for (int i=0;i<Slots;++i)
            {
                int x=22+121*i;
                bool have=i<bar.Count, canPick=i<=bar.Count, chosen=cursor==i;
                var rect=new Rect(x,132,113,92);
                Box(x,132,113,92,chosen?Accent:canPick?Rim:Panel,chosen?C(side==0?0x103b41:0x3c3023):Hover(rect)&&canPick?Slate:Panel);
                if (chosen) Fill(x,132,113,3,Accent);
                if (canPick && GUI.Button(rect,GUIContent.none,GUIStyle.none))
                {
                    cursor=i;
                    page=have && bar[i].id.Length==2 ? (bar[i].id[0]=='F'?1:2) : 0;
                }
                Text(x+9,137,28,25,"0"+(i+1),13,chosen?Accent:Faint);
                if (!have)
                {
                    if (canPick) Text(x,149,113,65,"＋",30,Accent,true,true);
                    continue;
                }
                var s=bar[i];
                var tone=DrawCut(bar,i)?Violet:s.rank==6?Gold:Accent;
                Text(x+66,137,39,25,Fixed(s.id)?"融合":"×"+s.rank,14,tone,true,true);
                Icon(s.id,x+39,154,35,tone);
                Text(x+3,189,107,30,Move(bar,i),17,Light,true,true);
            }
            Box(22,236,718,82,Rim,Panel);
            if (cursor<bar.Count)
            {
                var s=bar[cursor];
                string title=Name(s.id), result=Move(bar,cursor);
                if (title!=result) title+=" → "+result;
                Text(38,244,302,34,title,19,DrawCut(bar,cursor)?Violet:Accent,true);
                if (!Fixed(s.id))
                {
                    Text(359,244,64,34,Charge(s.id)?"蓄力级":"等级",16,Sub);
                    for (int j=1;j<=6;++j)
                    {
                        if (Btn(425+51*(j-1),244,45,34,"×"+j,s.rank==j,true,Accent) && s.rank!=j)
                        {
                            Remember(d); s.rank=j;
                        }
                    }
                }
                Text(38,278,686,33,Detail(bar,cursor),16,Light);
            }
            else
            {
                Text(38,243,610,34,"追加第 "+(cursor+1)+" 招",19,Accent,true);
                Text(38,277,670,32,"从下方选择动作。相邻的格子会按顺序释放。",16,Sub);
            }

            for (int i=0;i<3;++i)
                if (Btn(22+139*i,332,132,36,Categories[i],page==i,true,Accent)) page=i;
            Text(450,333,290,35,page==0?"×3、×6 解锁新的攻击动作":"＋ 两个动作共用一格",15,Sub,false,true);
            for (int i=0;i<Pages[page].Length;i++)
            {
                string id=Pages[page][i];
                int x=22+145*(i%5),y=379+52*(i/5);
                var rect=new Rect(x,y,138,45);
                bool on=cursor<bar.Count && bar[cursor].id==id;
                Box(x,y,138,45,on?Accent:Rim,on?C(side==0?0x103b41:0x3c3023):Hover(rect)?Slate:Panel);
                Icon(id,x+11,y+10,24,on?Accent:Sub);
                string title=id.Length==2?Name(Components[id[0]])+"＋"+Name(Components[id[1]]):Name(id);
                Text(x+38,y,94,45,title,16,on?Accent:Light,on,true);
                if (GUI.Button(rect,GUIContent.none,GUIStyle.none) && !on)
                {
                    Remember(d);
                    if (cursor==bar.Count) bar.Add(new DojoSlot(id));
                    else bar[cursor]=new DojoSlot(id,Fixed(id)?1:bar[cursor].rank);
                }
            }
            Fill(22,493,4,50,Violet);
            Text(39,488,698,29,"居合    蓄力 → 逆横斩  /  上挑       收刀后拔刀，出刀等级决定形态",16,Violet,true);
            Text(39,518,698,27,"蓄力升级只缩短收刀时间、增加伤害。滑步收刀和腾空收刀也能触发居合。",15,Sub);

            Fill(755,80,1,465,Rim);
            Text(774,78,276,35,"套用连招",19,Gold,true);
            Text(892,78,158,35,side==0?"替换左键整栏":"替换右键整栏",15,Sub,false,true);
            for (int i=0;i<Presets.Length;i++)
            {
                int y=117+i*51;
                var rect=new Rect(774,y,276,46);
                Fill(774,y,276,46,Hover(rect)?Slate:Panel);
                Fill(774,y,3,46,Hover(rect)?Accent:Rim);
                Text(787,y,236,25,Presets[i],16,Light,true);
                Text(787,y+22,233,23,PresetNotes[i],14,Sub);
                Text(1022,y,23,46,"›",22,Accent,true,true);
                if (GUI.Button(rect,GUIContent.none,GUIStyle.none))
                {
                    Remember(d); Template(i,bar); cursor=page=0;
                }
            }
            Text(774,425,276,30,"独立按键",17,Mint,true);
            d.jump = Step(d,461,"空格   跳跃高度",d.jump);
            d.dash = Step(d,504,"左 Shift   闪避距离",d.dash);

            Fill(1,562,W-2,69,Panel);
            Text(24,574,734,43,"按下鼠标逐招释放，长按连续出招。  Tab / Esc 返回演武场",17,Sub);
            if (Btn(833,575,217,43,"完成并试招",true,true,Mint)) Open=false;
        }

        void Shift(DojoLoadout d,List<DojoSlot> bar,int dir)
        {
            Remember(d);
            var s=bar[cursor]; bar.RemoveAt(cursor); cursor+=dir; bar.Insert(cursor,s);
        }
        int Step(DojoLoadout d,int y,string name,int level)
        {
            Text(774,y,143,36,name,15,Light);
            if (Btn(921,y,36,36,"−",false,level>1)) { Remember(d); return level-1; }
            Text(958,y,55,36,"×"+level,17,Mint,true,true);
            if (Btn(1014,y,36,36,"＋",false,level<6)) { Remember(d); return level+1; }
            return level;
        }

        void Hud(DojoLoadout d,float w,float h,int count,string current,int hits,string totalDamage)
        {
            const int margin = 18;
            var glass = C(0x06121e,.89f);
            Fill(margin,margin,304,68,glass);
            Fill(margin,margin,3,68,Gold);
            Icon("moon",32,33,36,Gold);
            Text(79,21,225,31,"月泉演武场   ·   木桩 "+count,18,Light,true);
            Text(79,52,225,26,"命中 "+hits+"    总伤害 "+totalDamage,15,Sub);
            Fill(w-367,margin,349,42,glass);
            Text(w-360,margin,335,42,"T 加木桩  R 复位  F 试挡  Tab 配招  Esc 返回",17,Mint,true,true);
            for (int j = 0; j < 2; j++)
            {
                var bar=j==0?d.left:d.right;
                var accent=j==0?Mint:Gold;
                float y=h-100+44*j;
                Fill(margin,y,67,38,accent);
                Text(margin,y,67,38,j==0?"左键":"右键",16,Ink,true,true);
                for (int i=0;i<bar.Count;i++)
                {
                    float x=88+i*127;
                    var tint=DrawCut(bar,i)?Violet:accent;
                    Fill(x,y,124,38,glass);
                    Icon(bar[i].id,x+6,y+9,20,tint);
                    Text(x+33,y,84,38,Move(bar,i),15,Light);
                }
            }
            Fill(w-399,h-56,381,38,glass);
            Text(w-395,h-56,373,38,"WASD  移动    空格  跳跃 ×"+d.jump+"    左 Shift  闪避 ×"+d.dash,16,Light,false,true);
            if (!string.IsNullOrEmpty(current))
            {
                Fill(w-254,h-100,236,38,glass);
                Text(w-247,h-100,222,38,current,16,Gold,true,true);
            }
        }

        static bool Hover(Rect r) => r.Contains(Event.current.mousePosition);

        static void Fill(float x,float y,float w,float h,Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.color=c;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        static void Box(float x,float y,float w,float h,Color border,Color inside)
        {
            Fill(x,y,w,h,border);
            Fill(x+1,y+1,w-2,h-2,inside);
        }
        bool Btn(float x,float y,float w,float h,string name,bool chosen=false,bool enabled=true,Color? tone=null,Color? falseColor=null)
        {
            var r=new Rect(x,y,w,h);
            var accent=tone??Accent;
            bool hover=enabled && Hover(r);
            Box(x,y,w,h,chosen || hover?accent:enabled?Rim:Panel,chosen?accent:hover?Slate:enabled?Panel:Ink);
            Text(x+3,y,w-6,h,name,16,!enabled?Faint:chosen?Ink:hover?accent:(falseColor??Light),chosen,true);
            return enabled && GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        void Text(float x,float y,float w,float h,string value,int size,Color color,bool bold=false,bool center=false)
        {
            if (Event.current.type != EventType.Repaint) return;
            text.text=value;
            label.fontSize=size;
            label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            label.normal.textColor=color;
            float width=label.CalcSize(text).x;
            if (width>w) label.fontSize=Mathf.Max(10,Mathf.FloorToInt(size*w/width));
            GUI.Label(new Rect(x,y,w,h),text,label);
        }
        void Icon(string id,float x,float y,float size,Color color)
        {
            if (Event.current.type!=EventType.Repaint) return;
            if (id.Length==2) id=Components[id[1]];
            if (!icons.TryGetValue(id,out var tex))
            {
                if (!Glyphs.TryGetValue(id,out var glyph)) return;
                tex=new Texture2D(12,12,TextureFormat.RGBA32,false) {
                    filterMode=FilterMode.Point, hideFlags=HideFlags.HideAndDontSave
                };
                var rows=glyph.Split('/');
                for (int row=0;row<12;row++)
                {
                    int bits=Convert.ToInt32(rows[row],16);
                    for (int col=0;col<12;col++)
                        tex.SetPixel(col,11-row,(bits&(1<<(11-col)))!=0?Color.white:Color.clear);
                }
                tex.Apply(false,true);
                icons.Add(id,tex);
            }
            GUI.color=color;
            GUI.DrawTexture(new Rect(x,y,size,size),tex);
            GUI.color=Color.white;
        }
        public void Dispose()
        {
            foreach (var tex in icons.Values) UnityEngine.Object.Destroy(tex);
            icons.Clear();
            if (font!=null) UnityEngine.Object.Destroy(font);
            font=null;
            label=null;
        }
    }
}
