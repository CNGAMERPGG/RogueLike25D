using System;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        float ArenaX => (w-1440)*.5f;
        float ArenaY => (h-810)*.5f;
        internal Rect DojoStage => new Rect(ArenaX+24,ArenaY+68,896,504);
        Rect PracticeMove(int i) => new Rect(ArenaX+953+(i%3)*151,ArenaY+133+(i/3)*68,142,61);
        Rect PracticeSlot(int i) => new Rect(ArenaX+40+i*114,ArenaY+649,106,106);
        Vector2 PracticeDefault => new Vector2(ArenaX+822,ArenaY+34);

        void PaintLayer(SwordFrame pose,int layer,Vector2 feet,int facing,float size)
        {
            var cells=pose.cells;
            int i=layer*7;
            if (cells[i]<0) return;
            var tex=Practice.Atlas.Sheet(cells[i]);
            float sw=cells[i+3], sh=cells[i+4];
            float dx=cells[i+5]-138-pose.x, dy=cells[i+6]-158-pose.y;
            float sx=cells[i+1],sy=cells[i+2];
            if (facing<0) { dx=-dx-sw; sx+=sw; }
            var area=new Rect(Mathf.Round(feet.x+dx*size),Mathf.Round(feet.y+dy*size),sw*size,sh*size);
            var uv=new Rect(sx/tex.width,1-(sy+sh)/tex.height,facing*sw/tex.width,sh/tex.height);
            GUI.DrawTextureWithTexCoords(area,tex,uv);
        }

        void DrawPost(Vector2 point,float size)
        {
            var s=Practice;
            var center=point+new Vector2(s.Recoil,12-s.Lift)*size;
            var tex=s.Atlas.Dummy;
            Rect box=new Rect(center.x-24*size,center.y-70*size,tex.width*size,tex.height*size);
            if (s.Lift>1)
            {
                Box(point.x-16*size,point.y+10*size,32*size,3*size,Fade(ink,.45f));
                Box(point.x-10*size,point.y+9*size,20*size,5*size,Fade(ink,.3f));
            }
            var saved=GUI.matrix;
            GUIUtility.RotateAroundPivot(s.Recoil*1.5f,center);
            GUI.DrawTexture(box,tex);
            if (s.Rebound>6)
            {
                GUI.color=Fade(ivory,(s.Rebound-6)*.29f);
                GUI.DrawTexture(box,s.Atlas.Flash);
                GUI.color=Color.white;
            }
            GUI.matrix=saved;
        }

        void DrawFloor()
        {
            if (layoutOnly) return;
            var s=Practice;
            var rect=DojoStage;
            float z=rect.width/384;
            GUI.BeginGroup(rect);
            try
            {
                GUI.DrawTexture(new Rect(0,0,rect.width,rect.height),s.Atlas.Background);
                var p=s.Feet*z;
                var target=s.Target*z;
                PaintLayer(s.Pose,0,p,s.Facing,z);
                bool front=s.Playing || s.Feet.y>=s.Target.y-5;
                if (front) DrawPost(target,z);
                if (s.Effects) PaintLayer(s.Pose,2,p,s.Facing,z);
                PaintLayer(s.Pose,3,p,s.Facing,z);
                if (!front) DrawPost(target,z);
                if (s.Effects && s.ShowSpark) PaintLayer(s.Pose,4,p,s.Facing,z);
                if (s.Rebound>0)
                    FloatText(s.LastHit.ToString(),target.x+40,target.y-(70+s.Lift)*z-(9-s.Rebound)*4,gold,31);
                Box(0,0,rect.width,49,Fade(ink,.85f));
                Text("命中   "+s.Hits,19,0,119,49,20,mint,true);
                Text("演练伤害   "+s.Damage,146,0,193,49,19,ivory,true);
                Text("空挥   "+s.Whiffs,345,0,145,49,19,s.Whiffs>0 ? gold:muted,true);
                Text(s.Playing ? (s.Active+1)+" / "+s.Plan.Length+"     "+s.Note : s.Note,
                    524,0,363,49,20,s.Note=="空挥" ? gold : ivory);
                Box(0,rect.height-49,rect.width,49,Fade(ink,.85f));
                Text(padMode ? "右摇杆移动    X 试打    LB / RB 切栏    Y 复位" :
                    "WASD 移动    场内左 / 右键、空格出招    R 复位",16,rect.height-49,610,43,18,ivory,true);
                Text((s.Paused?"已暂停   ":"")+s.Elapsed+" / "+s.Duration+" 帧",662,rect.height-49,218,43,18,mint);
                Box(0,rect.height-6,rect.width,6,teal);
                if (s.Duration>0)
                {
                    float unit=rect.width/s.Duration;
                    Box(0,rect.height-6,unit*s.Elapsed,6,mint);
                    int elapsed=0;
                    foreach (var b in s.Plan)
                    {
                        Box(unit*(elapsed+b.Hit-b.From),rect.height-11,3,11,gold);
                        elapsed+=b.To-b.From+1;
                    }
                }
            }
            finally { GUI.EndGroup(); }
        }

        void DrawDojo()
        {
            var s=Practice;
            var deck=s.Deck;
            float x=ArenaX,y=ArenaY;
            Box(0,0,w,h,ink);
            Text("木 桩 演 武 场",x+25,y+6,240,54,31,ivory,true);
            Text("单手剑",x+263,y+10,99,48,21,gold,true);
            Button("剑迹",x+369,y+12,84,42,()=>s.Effects=!s.Effects,s.Effects,18);
            Button("循环",x+461,y+12,84,42,()=>s.Loop=!s.Loop,s.Loop,18);
            Button("复位",x+553,y+12,85,42,s.Reset,false,18);
            Button("试打    "+(padMode ? "X" : "Enter"),x+743,y+9,177,48,
                deck.Count==0 ? null : (Action)(()=>s.Start(deck.Bar,true)),true,22);
            Button(s.Speed==1?"原速 1×":s.Speed==.5f?"慢放 0.5×":"慢放 0.25×",x+939,y+12,115,42,
                ()=>s.Speed=s.Speed==1 ? .5f : s.Speed==.5f ? .25f : 1,false,18);
            Button(s.Paused?"继续":"暂停",x+1062,y+12,80,42,s.Playing ? (Action)(()=>s.Paused=!s.Paused):null,false,18);
            Button("逐帧",x+1150,y+12,78,42,deck.Count>0 ? (Action)s.SingleStep:null,false,18);
            Button(padMode?"返回加点   B":"返回加点   Esc",x+1240,y+12,176,42,exitDojo,false,18);
            DrawFloor();
            Panel(x+936,y+68,480,504,teal);
            Text(s.Examples?"连段示例":deck.AtEnd?"追加动作":"编辑第 "+(deck.Cursor+1)+" 格",
                x+957,y+77,243,46,24,ivory,true);
            Button(s.Examples?"返回动作库":"载入示例",x+1246,y+81,151,37,()=>s.Examples=!s.Examples,s.Examples,18);
            if (s.Examples) DrawExamples(x,y);
            else DrawMoves(x,y);
            DrawSlots(x,y);
        }
        void DrawExamples(float x,float y)
        {
            for (int i=0;i<SwordDeck.Examples.Length;i++)
            {
                int item=i;
                Button(SwordDeck.Examples[i],x+954+i%2*226,y+133+i/2*60,217,51,()=>{
                    Practice.Examples=false;
                    Practice.Deck.LoadExample(item);
                    Practice.Start(Practice.Deck.Bar,true);
                },false,21);
            }
            Text("只替换当前栏，载入后自动试打，可撤销。",x+954,y+497,444,52,18,muted);
        }

        static readonly string[] Minis={"H0","R0","U0","D0","P0","Fw0s","Fj0s","GD0s","DR0s"};
        void DrawMoves(float x,float y)
        {
            var deck=Practice.Deck;
            for (int i=0;i<9;i++)
            {
                var move=(SwordMove)i;
                var rect=PracticeMove(i);
                bool here=!deck.AtEnd && deck.Current.Move==move;
                Button("",rect.x,rect.y,rect.width,rect.height,()=>deck.Place(move),here);
                if (!layoutOnly)
                {
                    var clip=Practice.Atlas.Get(Minis[i]);
                    int t=clip.parts[0].hit;
                    if (i==2||i==3) t+=i==2 ? 3:-2;
                    var pose=clip.frames[t];
                    PaintLayer(pose,3,new Vector2(rect.x+33,rect.y+48+pose.j*.38f),1,.414f);
                }
                Text(SwordSequence.Name(move),rect.x+72,rect.y,68,60,19,here ? ink:ivory);
            }
            Box(x+952,y+343,445,2,teal);
            if (deck.AtEnd)
            {
                Text("选一个动作加入连段",x+960,y+358,420,49,23,mint);
                Text("点击同一动作可增加叠加份数。\n横斩或逆横斩勾选收刀，再接横斩或上挑，\n可以在后摇中拔刀。",x+952,y+405,447,130,18,muted);
                return;
            }
            var slot=deck.Current;
            int max=SwordSequence.Max(slot.Move),first=SwordSequence.First(slot.Move);
            var beat=Practice.Plan[deck.Cursor];
            Text(beat.Title,x+956,y+352,250,49,23,gold,true);
            Button("−",x+1194,y+356,45,42,slot.Count>1 ? (Action)(()=>deck.Stack(-1)):null,false,25);
            Text("×"+slot.Count+" / "+max,x+1241,y+355,105,44,21,ivory);
            Button("+",x+1349,y+356,45,42,slot.Count<max ? (Action)(()=>deck.Stack(1)):null,false,23);
            for (int j=0;j<3;j++)
            {
                int level=j==0?1:j==1?first:max;
                var variant=new SwordSlot(slot.Move,level);
                bool current=SwordSequence.Tier(slot)==j;
                float left=x+953+j*151;
                Button("",left,y+408,142,68,()=>deck.Stack(level-deck.Current.Count),current);
                Text("×"+level,left,y+410,142,29,17,current?ink:gold);
                Text(SwordSequence.Title(variant),left+1,y+438,140,31,17,current?ink:ivory);
            }
            if (SwordSequence.CanSheathe(slot.Move))
            {
                Button(slot.Sheathe?"后摇收刀  开":"后摇收刀  关",x+953,y+496,152,50,deck.Sheathe,slot.Sheathe,18);
                Text("下一格接横斩或上挑\n触发居合",x+1109,y+485,286,72,18,slot.Sheathe?mint:muted);
            }
            else
            {
                string hint = slot.Move==SwordMove.Charge ? "接横斩或上挑，蓄满后拔刀。" :
                    slot.Move==SwordMove.Jump ? "再接跳跃可二段跳，也可在空中接刀。" :
                    slot.Move==SwordMove.Guard ? "模拟来袭并自动格挡。接突刺或下劈反击。" :
                    slot.Move==SwordMove.Dodge ? "同格叠加改变步法，分格连续放可连闪。" :
                    slot.Move==SwordMove.Rise ? "叠到 6 份后接横斩或下劈，空中追击。" :
                    slot.Move==SwordMove.Down ? "落地后接上挑，借力反挑。" : "贯穿后接逆横斩，回身追击。";
                Text(hint,x+953,y+489,444,62,18,muted);
            }
        }

        static readonly string[] PracticeBindings={"左键","右键","空格"};
        void DrawSlots(float x,float y)
        {
            var s=Practice; var deck=s.Deck;
            Panel(x+24,y+586,1392,208,teal);
            for (int i=0;i<3;i++)
            {
                int index=i;
                Button(PracticeBindings[i],x+40+i*106,y+597,98,40,()=>{ deck.Switch(index); s.Examples=false; },deck.Bar==i);
            }
            Text("连段  "+deck.Count+" / "+SwordDeck.Limit,x+375,y+596,170,42,19,muted,true);
            Button("前移",x+733,y+597,86,40,!deck.AtEnd && deck.Cursor>0 ? (Action)(()=>deck.Reorder(deck.Cursor,deck.Cursor-1)):null,false,18);
            Button("后移",x+827,y+597,86,40,deck.Cursor+1<deck.Count ? (Action)(()=>deck.Reorder(deck.Cursor,deck.Cursor+1)):null,false,18);
            Button("拆下",x+921,y+597,100,40,deck.AtEnd?null:(Action)deck.Remove,false,18);
            Button("撤销",x+1029,y+597,100,40,deck.CanUndo?(Action)deck.Undo:null,false,18);
            Button("清空",x+1137,y+597,100,40,deck.Count>0?(Action)deck.Clear:null,false,18);
            Button("＋ 追加",x+1245,y+597,154,40,deck.Count<SwordDeck.Limit?(Action)(()=>{deck.Select(deck.Count);s.Examples=false;}):null,deck.AtEnd,18);
            for (int i=0;i<SwordDeck.Limit;i++)
            {
                int at=i;
                Rect r=PracticeSlot(i);
                bool here=deck.Cursor==i;
                bool playing=s.Active==i;
                bool over=r.Contains(pointer);
                Color edge=playing?gold:over&&DraggingPractice?gold:here||over?mint:teal;
                Box(r.x,r.y,r.width,r.height,edge);
                Box(r.x+2,r.y+2,r.width-4,r.height-4,here?teal:ink);
                if (i<=deck.Count) buttons.Add((r,()=>{deck.Select(at);s.Examples=false;}));
                if (i>=deck.Count)
                {
                    Text(i==deck.Count?"+":"·",r.x,r.y,r.width,r.height,28,i==deck.Count?mint:teal);
                    continue;
                }
                var slot=deck.Slots[i];
                Text((i+1).ToString("00"),r.x+8,r.y+3,40,28,16,playing?gold:muted,true);
                Text("×"+slot.Count,r.x+58,r.y+3,46,28,18,gold);
                Text(SwordSequence.Name(slot.Move),r.x,r.y+27,106,42,22,playing?gold:ivory);
                Text(slot.Sheathe?"收刀":i==0?"起手":s.Plan[i].Link,r.x+1,r.y+69,104,30,16,playing?gold:mint);
            }
            Text(padMode?"方向键选择    A 确定    X 试打    B 返回":"点击格子后选动作替换   /   拖动排序   /   滚轮叠加   /   Ctrl + Z 撤销   /   1 2 3 切栏",
                x+42,y+756,1010,36,17,muted,true);
            Text("仅保存在演武场",x+1170,y+756,220,36,17,muted);
            if (DraggingPractice && (pointer-dragStart).sqrMagnitude>=49)
            {
                string title=grabMove>=0?SwordSequence.Name((SwordMove)grabMove):practiceGrab<deck.Count?SwordSequence.Title(deck.Slots[practiceGrab]):"";
                Panel(pointer.x-77,pointer.y-54,154,46,gold);
                Text(title,pointer.x-77,pointer.y-54,154,46,18,ivory);
            }
        }
    }
}
