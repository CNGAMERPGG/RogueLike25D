using System;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        float ArenaX => (w-1440)*.5f;
        float ArenaY => (h-810)*.5f;
        Rect PracticeMove(int i) => new Rect(ArenaX+953+(i%3)*151,ArenaY+133+(i/3)*68,142,61);
        Rect PracticeSlot(int i) => new Rect(ArenaX+40+i*114,ArenaY+649,106,106);
        Vector2 PracticeDefault => new Vector2(ArenaX+1313,ArenaY+34);

        void ActionIcon(SwordMove move,Rect cell)
        {
            swordPoses ??= SwordPoses.Load();
            int pose=2+(int)move*3;
            int k=(pose*swordPoses.stride+2*SwordPoses.Frames+6)*SwordPoses.Cell;
            int[] c=swordPoses.cells;
            var tex=swordPoses.Page(c[k]);
            int width=c[k+3],height=c[k+4];
            float ratio=Mathf.Min(66f/width,51f/height);
            var box=new Rect(cell.x+38-width*ratio*.5f,cell.center.y-height*ratio*.5f,width*ratio,height*ratio);
            var uv=new Rect((float)c[k+1]/tex.width,1-(float)(c[k+2]+height)/tex.height,
                (float)width/tex.width,(float)height/tex.height);
            GUI.DrawTextureWithTexCoords(box,tex,uv);
        }

        Vector2 focusBeforePractice;
        bool wideBeforePractice;
        internal void EnterSwordField()
        {
            focusBeforePractice=focus;
            wideBeforePractice=wide;
            wide=false;
            Resize();
            FollowSword(1);
        }
        internal void LeaveSwordField()
        {
            wide=wideBeforePractice;
            focus=focusBeforePractice;
            Resize();
        }
        internal void FollowSword(float blend) => FollowPoint(Practice.Hero.Pos,blend);

        void DrawPost(Enemy e,bool shooter)
        {
            var s=Practice;
            var p=ScreenPoint(e.Pos);
            float height=HeightAt(e.Pos,45);
            float lift=Mathf.Sin(e.Air/.42f*Mathf.PI)*zoom*24;
            Ring(p,zoom*e.Radius*.8f,zoom*6,Fade(ink,.62f),.42f);
            if(shooter && s.Counter) Ring(p,zoom*(e.Radius+5),3,red,.54f);
            var tex=s.Atlas.Dummy;
            float px=height/70;
            var away=(e.Pos-s.Hero.Pos).Unit;
            float recoil=Mathf.Clamp01(e.Flash*9.6f);
            var top=p+new Vector2(away.X,away.Y)*recoil*zoom*4;
            top.y-=lift;
            Rect box=new Rect(top.x-24*px,top.y-70*px,tex.width*px,tex.height*px);
            GUI.DrawTexture(box,tex);
            if (recoil>0)
            {
                GUI.color=Fade(Color.white,recoil);
                GUI.DrawTexture(box,s.Atlas.Flash);
                GUI.color=Color.white;
                if (s.Effects)
                {
                    var spark=top-Vector2.up*height*.5f;
                    for(int i=0;i<8;i++)
                    {
                        var d=Rotate(Vector2.right,i*.785f);
                        Line(spark+d*zoom*8*(1-recoil),spark+d*zoom*(10+(i%3)*3),3,Fade(i%2==0?gold:ivory,recoil));
                    }
                }
            }
        }
        void DrawField()
        {
            if(layoutOnly) return;
            var s=Practice;
            var top=ScreenPoint(default);
            GUI.DrawTexture(new Rect(top.x,top.y,Court.Width*zoom,Court.Height*zoom),FloorLayer());
            Pillars();
            if(s.Counter && s.Threat<=30)
            {
                var origin=s.BoltFrom;
                var dest=Court.Move(origin,s.BoltDir*600,3,false);
                var start=ScreenPoint(origin);
                var end=ScreenPoint(dest);
                Line(start,end,11,Fade(red,.28f));
                Line(start,end,3,Fade(red,1-s.Threat/55f));
                Ring(start,zoom*(9+s.Threat*.6f),3,gold);
            }
            // Post positions are fixed. Draw from the back edge towards the camera.
            for (int i=0;i<2;i++)
            {
                bool Behind(int n) => (s.Posts[n].Pos.Y<=s.Hero.Pos.Y)==(i==0);
                if(Behind(1)) DrawPost(s.Posts[1],false);
                if(Behind(0)) DrawPost(s.Posts[0],true);
                if(Behind(2)) DrawPost(s.Posts[2],false);
                if(i==0) DrawSwordAvatar(s);
            }
            if (s.Flying)
            {
                var p=ScreenPoint(s.BoltPos);
                Line(ScreenPoint(s.BoltPos-s.BoltDir*21),p,10,red);
                Ring(p,8,6,gold);
                Box(p.x-4,p.y-4,8,8,ivory);
            }
            if (s.Hero.HitFlash>0)
            {
                Ring(ScreenPoint(s.Hero.Pos),zoom*(27-45*s.Hero.HitFlash),6,Fade(red,s.Hero.HitFlash*5));
                Box(0,0,w,h,Fade(red,s.Hero.HitFlash*.52f));
            }
            foreach(var evt in s.Events)
            {
                var p=ScreenPoint(evt.From);
                float t=(s.Ticks-evt.Tick)/36f;
                if(evt.Kind=="parry") ParryFlash(p,(ScreenPoint(evt.To)-p).normalized,t,evt.Value>0);
                else if(evt.Kind=="evade") FloatText("闪避",p.x,p.y-92-t*50,Fade(mint,1-t),21);
                else DamageNumber(evt,p,t);
            }
        }
        string Binding(int bar) => padMode ? bar==0?"RT":bar==1?"LT":"LB" : PracticeBindings[bar];
        void PracticeHud()
        {
            var s=Practice;
            Panel(18,16,357,66,teal);
            Text("木桩演武场",33,20,135,33,22,ivory,true);
            Text("单手剑",173,20,86,33,17,mint,true);
            Text("命中 "+s.Hits+"    伤害 "+s.Damage+"    空挥 "+s.Whiffs,33,49,327,28,17,gold,true);
            Text(s.Paused?"暂停":s.Speed.ToString("0.##")+"×",269,21,90,31,18,muted);
            if (s.Counter)
            {
                Panel(18,87,357,44,teal);
                Text("弹反 "+s.Parries+"    受击 "+s.Received+"    生命 "+s.Hero.Hp.ToString("0.#")+" / "+s.Hero.HpMax,34,88,328,40,18,ivory,true);
            }
            if (!padMode)
            {
                Button(s.Counter?"F  停止反击":"F  木桩反击",w-515,17,146,46,s.ToggleCounter,s.Counter,18);
                Button("R  复位",w-361,17,92,46,resetDojo,false,18);
                Button("B  编排连段",w-261,17,144,46,toggleDojo,true,19);
                Button("Esc 返回",w-109,17,92,46,exitDojo,false,17);
            }
            else Text("Y  编排    A  反击    X  复位    B  返回",w-478,16,456,45,20,ivory);
            if (s.Charging || (s.Playing && s.Posture==SwordMove.Charge))
            {
                var p=ScreenPoint(s.Hero.Pos);
                Bar(p.x-51,p.y+18,102,9,s.Charging?1:s.Progress,s.Charging?gold:mint);
            }
            float start=w*.5f-341;
            for(int bar=0;bar<3;bar++)
            {
                float left=start+bar*230;
                bool current=s.Deck.Bar==bar;
                var row=s.Deck.Row(bar);
                int at=current?(s.Playing?s.Active:s.Next):0;
                string name=row.Count==0?"未编排":current && s.Playing?s.Beat.Title:SwordSequence.Title(row[at]);
                Panel(left,h-100,222,62,current?mint:teal);
                Text(Binding(bar),left+11,h-96,56,33,17,current?mint:muted,true);
                Text(name,left+61,h-96,154,33,18,ivory);
                for(int j=0;j<row.Count;j++)
                {
                    float width=198f/row.Count;
                    Box(left+12+j*width,h-55,width-3,5,at==j?(current && s.Playing?gold:mint):teal);
                }
            }
            if(s.Playing || s.ChainTicks>0 || s.Paused)
            {
                string status=s.Paused?"暂停   ·   句点键逐帧":s.Note;
                FloatText(status,w*.5f,h-128,s.Note=="空挥"?gold:ivory,20);
            }
            Box(w*.5f-367,h-33,734,30,Fade(ink,.85f));
            Text(padMode?"左摇杆移动   右摇杆瞄准   长按续招   Menu 暂停   View 变速":
                "WASD 移动    鼠标瞄准    点按单招 / 长按续招    V 变速    P 暂停    . 逐帧",w*.5f-362,h-33,724,29,16,ivory);
        }
        void DrawDojo()
        {
            var s=Practice;
            var deck=s.Deck;
            DrawField();
            if(!s.Editing) { PracticeHud(); return; }
            float x=ArenaX,y=ArenaY;
            Box(0,0,w,h,Fade(ink,.86f));
            Text("演武场   /   连段编排",x+25,y+6,425,54,28,ivory,true);
            Button("剑迹",x+933,y+12,91,42,()=>s.Effects=!s.Effects,s.Effects,18);
            Button("复位",x+1034,y+12,94,42,resetDojo,false,18);
            Button(padMode?"X   返回试招":"返回试招    B",x+1138,y+9,278,48,toggleDojo,true,22);
            Panel(x+24,y+68,896,504,teal);
            Text("按键连段",x+48,y+80,230,43,23,ivory,true);
            Text("点按出一招，长按继续。不同方向可以分次瞄准。",x+305,y+81,584,40,18,muted);
            for(int bar=0;bar<3;bar++)
            {
                int b=bar;
                float top=y+137+bar*111;
                var row=deck.Row(bar);
                Button(Binding(bar),x+51,top,110,86,()=>{deck.Switch(b);s.Examples=false;},bar==deck.Bar);
                for(int j=0;j<row.Count;j++)
                {
                    var slot=row[j];
                    float xx=x+181+j%6*119,yy=top+(j/6)*43;
                    Text(SwordSequence.Name(slot.Move)+" ×"+slot.Count,xx,yy,106,41,17,bar==deck.Bar?ivory:muted);
                    if (j+1<row.Count && j%6!=5) Text("›",xx+103,yy,16,41,23,mint);
                }
                if(row.Count==0) Text("选择下方空格，添加第一招",x+188,top+20,527,46,19,muted,true);
                Box(x+51,top+98,838,2,teal);
            }
            Text("同格叠加可进化，分格排列可连招。蓄力后接横斩或上挑可打出居合。",x+52,y+477,810,39,18,mint,true);
            Text("按 B 返回原地，移动和攻击由你控制。开启木桩反击后，可练习面向格挡。",x+52,y+516,838,37,17,ivory,true);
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
                },false,21);
            }
            Text("只替换当前栏。返回场内按对应键出招。",x+954,y+497,444,52,18,muted);
        }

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
                    ActionIcon(move,rect);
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
                string hint = slot.Move==SwordMove.Charge ? "按住蓄力，松开接横斩或上挑拔刀。" :
                    slot.Move==SwordMove.Jump ? "再接跳跃可二段跳，也可在空中接刀。" :
                    slot.Move==SwordMove.Guard ? "开启木桩反击，迎着红线格挡。成功可反击。" :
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
            Text(padMode?"方向键选择    A 确定    LB / RB 切栏    X 返回场内":"点击格子后选动作替换   /   拖动排序   /   滚轮叠加   /   Ctrl + Z 撤销   /   1 2 3 切栏",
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
