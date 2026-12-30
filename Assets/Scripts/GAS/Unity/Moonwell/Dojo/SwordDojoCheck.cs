using System;
using System.Collections;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        // Build the same clickable regions used in Play, even for a batch player
        // without a live IMGUI repaint. No OS input is injected.
        internal void CheckDojoLayout()
        {
            layoutOnly = true;
            try
            {
                buttons.Clear();
                MenuOverlay();
                foreach (var b in buttons)
                    if (b.area.xMin<0 || b.area.yMin<0 || b.area.xMax>w+.1f || b.area.yMax>h+.1f)
                        throw new InvalidOperationException("Dojo control out of bounds " + b.area);
            }
            finally { layoutOnly = false; }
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
            int points = view.FreePoints;
            view.Resize();
            view.CheckDojoLayout();
            var center=new Vector2(Screen.width,Screen.height)/view.scale*.5f;
            Require(view.Click(center+new Vector2(360,176),()=>{}), "missing menu entry");
            var s=view.Practice;
            Require(s!=null && State==null && solo==null && feed==null,"entered campaign");
            var deck=s.Deck;
            s.Atlas.Check();
            yield return null;
            void ClickAt(int x, int y)
            {
                view.CheckDojoLayout();
                Require(view.Click(center+new Vector2(x-720,y-405),()=>{}), "missing control "+x+" "+y);
            }
            ClickAt(820,32);
            Require(s.Playing, "attack button");
            for (int i=0;i<90;i++) s.Step();
            Require(!s.Playing && s.Hits==4 && s.Whiffs==0, "four hit opener "+s.Hits);
            ClickAt(1299,616); ClickAt(990,169);
            Require(deck.Count==5 && deck.Cursor==4,"append");
            ClickAt(1371,376);
            Require(deck.Current.Count==2 && SwordSequence.Tier(deck.Current)==1,"stack");
            deck.Reorder(4,1);
            Require(deck.Cursor==1 && deck.Current.Count==2, "reorder");
            deck.Undo();
            Require(deck.Slots[4].Count==2,"undo");
            ClickAt(90,616);
            deck.Switch(1);
            Require(s.Plan[1].Title.Contains("居合"), "charged draw");
            deck.Switch(0);
            deck.LoadExample(6);
            Require(s.Plan[1].Title.Contains("居合"),"recovery draw");
            deck.Sheathe();
            Require(s.Plan[1].Link=="同向复位","unarmed draw");
            deck.Undo();
            var copy=new SwordDeck(false);copy.Restore(deck.Serialize());
            Require(copy.Serialize()==deck.Serialize(),"save roundtrip");
            for (int i=0;i<SwordDeck.Examples.Length;i++)
            {
                deck.LoadExample(i);
                s.Start(0,true);
                int expected=0;
                foreach (var b in s.Plan)
                    if (b.Kind!="dash" && b.Kind!="guard" && b.Kind!="store" && b.Kind!="jump") expected++;
                int frames=s.Duration;
                for (int n=0;n<frames;n++) s.Step();
                Require(!s.Playing && s.Elapsed==frames && s.Hits==expected,
                    "example "+i+" hits "+s.Hits+"/"+expected+" frames "+s.Elapsed+"/"+frames);
            }
            deck.Clear();deck.Place(SwordMove.Slash);
            s.Walk(Vector2.left,1);
            s.Start(0,false);
            while (s.Playing) s.Step();
            Require(s.Whiffs==1 && s.Hits==0 && s.Damage==0,"miss outside reach");
            s.Walk(Vector2.right,2.5f);s.Start(0,false);
            Require(s.Facing<0,"mirror");
            s.Reset();s.SingleStep();int at=s.Elapsed;s.Tick(.15f);
            Require(s.Paused && s.Elapsed==at,"pause");
            s.SingleStep();
            Require(s.Elapsed==at+1,"single step");
            s.Reset();
            for (int i=1;i<SwordDeck.Limit;i++) {deck.Select(i);deck.Place((SwordMove)(i%9));}
            s.Start(0,true);
            for (int i=0;i<900 && s.Playing;i++) s.Step();
            Require(!s.Playing && s.Plan.Length==SwordDeck.Limit,"long chain");
            s.Examples=true;
            view.CheckDojoLayout();
            yield return null;
            ClickAt(1348,34);
            Require(view.Practice==null && view.FreePoints==points && State==null && !view.choosingWeapon,"return to stat allocation");
            Debug.Log("[DOJO] PASS independent trial, actions, transitions, draw, range, step, save and exit");
        }
    }
}
