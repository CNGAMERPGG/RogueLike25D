#if DEBUG || UNITY_EDITOR || MOONWELL_DOJO_STANDALONE
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoSmoke
    {
        IEnumerable VerifyPhone()
        {
            var touch=InputSystem.AddDevice<Touchscreen>();
            var panel=dojo.MobilePanel;
            var load=dojo.Loadout;
            original=new DojoLoadout { left=load.left,right=load.right,space=load.space,shift=load.shift };
            load.left=new(){new DojoSlot("slash"),new DojoSlot("reverse")};
            load.right=new(){new DojoSlot("charge"),new DojoSlot("reverse")};
            load.space=new(){new DojoSlot("jump")};
            load.shift=new(){new DojoSlot("dash")};
            void Send(int id,Phase phase,Vector2 p)
            {
                InputSystem.QueueStateEvent(touch,new TouchState {touchId=id,phase=phase,position=panel.ToPhone(p)});
            }
            IEnumerable Swipe(float x,float y,float endX=-1,float endY=-1)
            {
                var p=new Vector2(x,y);
                Send(11,Phase.Began,p);yield return null;
                if(endX>=0)
                {
                    p=new Vector2(endX,endY);
                    Send(11,Phase.Moved,p);yield return null;
                }
                Send(11,Phase.Ended,p);yield return null;yield return null;
            }
            try
            {
                Check(!dojo.OnCrag && MoonDojo.TouchMode && !dojo.Paused,"phone boots into moon court");
                var font=Resources.Load<Font>("DojoMobile/MoonwellSC");
                Check(font && font.HasCharacter('编') && font.HasCharacter('斩'),"offline Chinese typeface");
                foreach(var size in new[]{new Rect(22,16,1280,720),new Rect(74,6,2180,1050),new Rect(10,20,980,768)})
                {
                    panel.PhoneSize(size);
                    bool valid=true;
                    for(int i=0;i<4;i++)
                    {
                        var p=panel.ToPhone(panel.KeyPos(i));
                        valid&=size.Contains(p) && panel.TouchKey(panel.FromPhone(p))==i;
                    }
                    Check(valid && size.Contains(panel.ToPhone(panel.StickCenter)),"safe controls "+size);
                }
                panel.PhoneSize(Screen.safeArea);
                var pad=panel.StickCenter;
                var key=panel.KeyPos(0);
                var start=dojo.Position;
                Send(1,Phase.Began,pad+Vector2.up*81);
                float end=Time.time+.20f;
                while(Time.time<end)yield return null;
                Check(dojo.Position.z<start.z-.1f,"virtual stick moves south");
                Send(2,Phase.Began,key);yield return null;
                Check(dojo.Active=="slash1" && dojo.MobileFeedback=="横斩","1 shows actual move, not binding");
                Send(2,Phase.Moved,key+Vector2.right*60);yield return null;
                Check(dojo.MobileAim.x>.98f,"second finger aims independently");
                Send(1,Phase.Ended,pad);
                end=Time.time+2;
                while(dojo.Active!="reverse1" && Time.time<end)yield return null;
                Check(dojo.MobileFeedback=="逆横斩","continuous skill advances feedback");
                Send(2,Phase.Ended,key);yield return null;
                foreach(var t in Swipe(panel.GearRect.center.x,44))yield return t;
                Check(dojo.Paused && panel.ShowTraining,"training pauses combat");
                foreach(var t in Swipe(665,101))yield return t;
                Check(panel.Mage && dojo.Loadout.left[0].Clip=="bolt","training switches to wand");
                foreach(var t in Swipe(369,457))yield return t;
                foreach(var t in Swipe(key.x,key.y))yield return t;
                Check(dojo.Active=="bolt" && dojo.MobileFeedback=="推射","wand shows actual cast");
                foreach(var t in Swipe(panel.EditRect.center.x,44))yield return t;
                foreach(var t in Swipe(713,48))yield return t;
                foreach(var t in Swipe(900,615))yield return t;
                var lastSpell=dojo.Loadout.left;
                Check(lastSpell.Count==2 && lastSpell[1].Plan.WandCast.Pattern=="nova"
                    && lastSpell[1].Clip=="slam3" && lastSpell[1].Plan.Affixes.echo==1,
                    "touch picks charged nova preset");
                foreach(var t in Swipe(517,49))yield return t;
                Check(!panel.Mage && dojo.Editing && dojo.Loadout==load,"restore sword bars in editor");
                foreach(var t in Swipe(1100,42))yield return t;
                foreach(var t in Swipe(panel.GearRect.center.x,44))yield return t;
                foreach(var t in Swipe(940,221))yield return t;
                Check(dojo.Fighting,"sentinel selector");
                foreach(var t in Swipe(960,366))yield return t;
                Check(dojo.Count==2,"increase targets");
                foreach(var t in Swipe(358,231))yield return t;
                Check(!dojo.Fighting,"dummy selector");
                foreach(var t in Swipe(369,457))yield return t;
                Check(!dojo.Paused && dojo.Active=="idle","reset closes sheet");
                foreach(var t in Swipe(panel.EditRect.center.x,44))yield return t;
                Check(dojo.Editing,"open mobile editor");
                for(int i=3;i>=0;i--)
                {
                    foreach(var t in Swipe(172+i*308,122))yield return t;
                    Check(panel.Selected==i,"skill tab "+(i+1));
                }
                foreach(var t in Swipe(102,244))yield return t;
                foreach(var t in Swipe(1063,498))yield return t;
                foreach(var t in Swipe(145,613))yield return t;
                foreach(var t in Swipe(805,420))yield return t;
                Check(load.left[0].RowCount==2 && load.left[0].Row(1).id=="fire" && load.left[0].Row(1).rank==2,"tap and + stack");
                foreach(var t in Swipe(115,290,318,241))yield return t;
                Check(load.left[0].RowCount==1 && load.left[1].RowCount==2,"only selected row moved");
                foreach(var t in Swipe(391,192,123,268))yield return t;
                Check(load.left[0].id=="reverse" && load.left[0].RowCount==2,"grip swaps entire slot");
                foreach(var t in Swipe(104,290,965,413))yield return t;
                Check(load.left[0].RowCount==1 && load.left.Count==2,"drag row to remove");
                foreach(var t in Swipe(907,48))yield return t;
                Check(load.left[0].RowCount==2,"undo restores row");
                foreach(var t in Swipe(713,48))yield return t;
                foreach(var t in Swipe(300,412))yield return t;
                Check(load.left[0].Row(1).id=="fire","element art preset");
                foreach(var t in Swipe(1100,42))yield return t;
                Check(!dojo.Editing && !dojo.Paused && dojo.Active=="idle","save without attack");
                foreach(var t in Swipe(panel.GearRect.center.x,41))yield return t;
                foreach(var t in Swipe(750,452))yield return t;
                Check(!dojo.Paused && dojo.Incoming>0,"simulate incoming hit");
                foreach(var t in Swipe(panel.GearRect.center.x,41))yield return t;
                foreach(var t in Swipe(369,457))yield return t;
                var right=panel.KeyPos(1);
                Send(4,Phase.Began,right);
                end=Time.time+2;
                while(dojo.Active!="iaiWide1" && Time.time<end)yield return null;
                Check(dojo.Active=="iaiWide1" && dojo.MobileFeedback=="居合逆横斩","2 draws from sheath");
                Send(4,Phase.Ended,right);yield return null;
                for(int i=2;i<4;i++)
                {
                    foreach(var t in Swipe(panel.GearRect.center.x,41))yield return t;
                    foreach(var t in Swipe(369,457))yield return t;
                    var q=panel.KeyPos(i);
                    foreach(var t in Swipe(q.x,q.y))yield return t;
                    Check(dojo.Active==(i==2?"jump":"dash"),"skill "+(i+1)+" binding");
                }
            }
            finally{InputSystem.RemoveDevice(touch);}
        }
    }
}
#endif
