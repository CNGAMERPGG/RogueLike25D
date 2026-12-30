using System;
using System.Collections;
using UnityEngine;
using RogueLike25D.Moonwell;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        internal void CheckDojoLayout()
        {
            layoutOnly=true;
            try
            {
                buttons.Clear();
                MenuOverlay();
                foreach (var b in buttons)
                    if (b.area.xMin<0 || b.area.yMin<0 || b.area.xMax>w+.1f || b.area.yMax>h+.1f)
                        throw new InvalidOperationException("Dojo control out of bounds " + b.area);
            }
            finally { layoutOnly=false; }
        }
    }

    public sealed partial class MoonwellGame
    {
        IEnumerator CheckDojo()
        {
            void Require(bool condition, string reason)
            {
                if (!condition) throw new InvalidOperationException("[DOJO] " + reason);
            }
            int points=view.FreePoints;
            view.Resize();
            var center=new Vector2(Screen.width,Screen.height)/view.scale*.5f;
            void ClickAt(int x, int y)
            {
                view.CheckDojoLayout();
                Require(view.Click(center+new Vector2(x-720,y-405),()=>{}),"missing control "+x+" "+y);
            }
            ClickAt(1080,581);
            var s=view.Practice;
            Require(s!=null && !s.Editing && State==null && solo==null && feed==null,"entered campaign");
            view.CheckSwordAvatar();
            var deck=s.Deck;
            var right=new V(1,0);
            var up=new V(0,-1);
            void Step(Press press=0, V aim=default, V move=default, Press held=0) =>
                s.Advance(new Command { Aim=aim.Length>0?aim:right, Move=move, Buttons=press },held);
            void Wait(int ticks) { for(int n=0;n<ticks;n++) Step(); }
            yield return null;
            Step(Press.Attack);
            yield return null;
            Wait(32);
            Require(!s.Playing && s.Next==1 && s.Hits==1 && s.Damage>0,"one tap must not autoplay");
            Step(Press.Attack,up);
            Wait(37);
            Require(s.Hits==1 && s.Whiffs==1,"second swing ignored aim");
            s.Reset();
            Step(Press.Attack,new V(-1,0));
            Wait(60);
            Require(s.Whiffs==1 && s.Hits==0 && s.Damage==0,"auto-turned toward post");
            s.Reset();
            Step(Press.Attack);
            for(int i=0;i<110 && s.Hits<4;i++) Step(0,right,default,Press.Attack);
            Require(s.Hits==4 && s.Whiffs==0,"held chain "+s.Hits);
            s.Reset();
            for(int n=0;n<8;n++) Step(Press.Attack,right,default,Press.Attack);
            Wait(24);
            Require(s.Hits==1 && !s.Playing,"release queued an unwanted attack");
            s.Reset();
            Step(Press.Weapon,right);
            for(int i=0;i<45;i++) Step(0,right,default,Press.Weapon);
            Require(s.Charging && s.Hits==0,"draw should wait for release");
            Step(0,up);
            Require(s.DrawCut && s.Direction.Y<-.9f,"charge release direction");
            s.Reset();
            Step(Press.Attack);
            Step(Press.Dodge,right,up);
            Require(s.Posture==SwordMove.Dodge && s.Direction.Y<-.9f,"dodge cancel");
            Wait(33);
            Require(s.Hero.Pos.Y<Court.Shrine.Y-60 && !s.Playing,"dodge travel");
            for(int n=0;n<6;n++) Step(Press.Attack,right,default,Press.Attack);
            Wait(26);
            Require(!s.Playing && s.Next==1,"bar change created a phantom second attack");
            for (int i=0;i<175;i++) Step(0,right,up);
            Require(Court.Open(s.Hero.Pos) && s.Hero.Pos.Y>0,"court boundary");
            s.Reset();
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                var d=new V(Mathf.Cos(a),Mathf.Sin(a));
                s.Posts[0].Pos=s.Hero.Pos+d*56;
                Step(Press.Attack,d);
                Wait(55);
                Require(s.Hits==1 && s.Whiffs==0,"8-way hit "+i);
                s.Reset();
            }
            Step(0,up,up);
            var pos=s.Hero.Pos;
            ToggleDojo();
            Require(s.Editing,"opening editor");
            Step(Press.Attack,right,right);
            Require(!s.Playing && (s.Hero.Pos-pos).Length==0,"editor leaks into gameplay");
            ClickAt(1299,616); ClickAt(990,169); ClickAt(1371,376);
            Require(deck.Count==5 && deck.Current.Count==2,"append and stack");
            deck.Reorder(4,1); deck.Undo();
            Require(deck.Slots[4].Count==2,"undo");
            deck.LoadExample(6);
            Require(s.Plan[1].Title.Contains("居合"),"recovery draw");
            deck.Sheathe();
            Require(s.Plan[1].Link=="同向复位","remove sheathe");
            deck.Undo();
            var copy=new SwordDeck(false); copy.Restore(deck.Serialize());
            Require(copy.Serialize()==deck.Serialize(),"save roundtrip");
            s.Examples=true;
            view.CheckDojoLayout();
            yield return null;
            ClickAt(1040,156);
            Require(s.Editing && !s.Playing,"examples must not autoplay");
            ClickAt(1250,36);
            Require(!s.Editing && (s.Hero.Pos-pos).Length==0,"editor teleported player");
            deck.LoadExample(6);
            s.Reset();
            Step(Press.Attack); Wait(23);
            Step(Press.Attack);
            Require(!s.DrawCut && s.Active==0,"idle draw after missing the window");
            s.Reset();
            Step(Press.Attack);
            for(int n=0;n<12;n++) Step(0,right,default,Press.Attack);
            Step(Press.Attack);
            for(int n=0;n<10 && !s.DrawCut;n++) Step();
            Require(s.DrawCut,"missed a buffered draw");
            for (int i=0;i<SwordDeck.Examples.Length;i++)
            {
                deck.LoadExample(i); s.Reset();
                Step(Press.Attack);
                int high=0;
                for(int k=0;k<400 && s.Playing;k++)
                {
                    high=Math.Max(high,s.Active);
                    Step(0,right,default,Press.Attack);
                }
                Require(!s.Playing && high==s.Plan.Length-1,"stuck on example "+i);
            }
            deck.Clear(); deck.Place(SwordMove.Guard);
            s.Reset(); s.ToggleCounter();
            Wait(94);
            Step(Press.Attack,new V(1,0));
            Wait(24);
            Require(s.Parries==1 && s.Received==0,"front guard");
            s.Reset();
            Wait(94);
            Step(Press.Attack,new V(-1,0)); Wait(24);
            Require(s.Received==1 && s.Parries==0,"back guard");
            s.ToggleCounter();
            s.Reset();
            view.CheckDojoLayout();
            CloseDojo();
            Require(view.Practice==null && view.FreePoints==points && State==null && !view.choosingWeapon,"exit isolation");
            Debug.Log("[DOJO] PASS 8 directions, Court collision, tap, hold, release draw, dodge break, 12 chains, counter, edit and exit");
        }
    }
}
