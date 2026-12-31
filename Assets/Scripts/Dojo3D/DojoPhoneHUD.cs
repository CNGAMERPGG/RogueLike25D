using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoPanel
    {
        internal enum PhoneCommand { None,Back,Weave,Training,Close,Mode,Reset,Simulate,More,Less,Exit }
        const float FH=720, MenuW=1280;
        static readonly Color Mint=C(0x77f6c6),Honey=C(0xffdc8e),Glass=C(0x091728,.86f);
        static readonly string[] MobileTabs={"技能1","技能2","技能3","技能4"};
        Rect safe;
        float phoneScale, phoneW, insetX;
        Texture2D disc;
        bool borrowedFont,adjust;
        internal bool ShowTraining;
        bool Modal=>Paused || Open;
        int layout;
        float buttonScale=1;
        internal string TouchFeedback {get;private set;}
        int feedbackKey;
        float feedbackUntil;

        internal void InitTouchLayout()
        {
            if(!Application.isBatchMode)
            {
                layout=Mathf.Clamp(PlayerPrefs.GetInt("Dojo.hand",0),0,1);
                buttonScale=Mathf.Clamp(PlayerPrefs.GetFloat("Dojo.buttons",1),.85f,1.15f);
            }
            PhoneSize(Screen.safeArea);
        }
        internal void PhoneSize(Rect pixels)
        {
            if(pixels.width<1 || pixels.height<1) pixels=new Rect(0,0,Screen.width,Screen.height);
            safe=pixels;
            phoneScale=Mathf.Min(safe.width/MenuW,safe.height/FH);
            phoneW=safe.width/phoneScale;
            insetX=(phoneW-MenuW)/2;
        }
        Vector2 TopLeft=>new Vector2(safe.x,Screen.height-safe.center.y-FH*phoneScale*.5f);
        internal Vector2 FromPhone(Vector2 pixel)
        {
            var p=(new Vector2(pixel.x,Screen.height-pixel.y)-TopLeft)/phoneScale;
            if(Modal)p.x-=insetX;
            return p;
        }
        internal Vector2 ToPhone(Vector2 p)
        {
            if(Modal)p.x+=insetX;
            var pos=p*phoneScale+TopLeft;
            return new Vector2(pos.x,Screen.height-pos.y);
        }
        internal Vector2 StickCenter=>new(layout==0?201:phoneW-201,526);
        internal float StickTravel=>88;
        internal bool OnStick(Vector2 p)=>(p-StickCenter).sqrMagnitude<=175*175;
        internal Vector2 KeyPos(int i)
        {
            var offset=i switch {0=>new Vector2(172,554),1=>new Vector2(172,358),
                2=>new Vector2(315,422),_=>new Vector2(382,584)};
            offset=new Vector2(172,554)+(offset-new Vector2(172,554))*buttonScale;
            if(layout==0) offset.x=phoneW-offset.x;
            return offset;
        }
        float Radius(int i)=>(i==0?85:58)*buttonScale;
        internal int TouchKey(Vector2 p)
        {
            for(int i=0;i<4;i++) if((KeyPos(i)-p).magnitude<=Radius(i)+10)return i;
            return -1;
        }
        internal Rect GearRect=>new(phoneW*.5f-113,12,226,70);
        internal Rect EditRect=>new(phoneW-306,12,194,70);
        Rect StopRect=>new(phoneW-96,12,76,70);
        internal bool HudMenu(Vector2 p)=>GearRect.Contains(p)||EditRect.Contains(p)||StopRect.Contains(p);
        internal void Playing(int key,DojoSlot slot,bool draw)
        {
            string attack=Mage && slot.HasStrike ? CastName(slot) :
                slot.IsPair?Name(slot.Plan.Pair.left)+"＋"+Name(slot.Plan.Pair.right):
                slot.Fused?Name(slot.Second):Name(slot.First);
            TouchFeedback=draw?(slot.id=="rise"?"居合上挑":"居合逆横斩"):
                slot.Fused?Name(slot.First)+"＋"+attack:attack;
            feedbackKey=key;
            feedbackUntil=Time.unscaledTime+.62f;
        }

        void Txt(Rect r,string value,int size,Color color) =>
            Text(r.x+5,r.y,r.width-10,r.height,value,size,color,true,TextAnchor.MiddleCenter);
        void Pad(Rect r,string value,bool selected=false,int size=28,bool enabled=true)
        {
            Frame(r,selected?Mint:enabled?Faint:Slate,selected?Mint:Panel);
            Txt(r,value,size,selected?Ink:enabled?Light:Faint);
        }
        void Circle(Vector2 center,float r,Color tint)
        {
            if(!disc)
            {
                disc=new Texture2D(192,192,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                var pixels=new Color32[192*192];
                for(int i=0;i<pixels.Length;i++)
                {
                    float x=i%192-95.5f,y=i/192-95.5f;
                    pixels[i]=new Color(1,1,1,Mathf.Clamp01(95.5f-Mathf.Sqrt(x*x+y*y)));
                }
                disc.SetPixels32(pixels);disc.Apply(false,true);
            }
            GUI.color=tint;GUI.DrawTexture(new Rect(center.x-r,center.y-r,r*2,r*2),disc);GUI.color=Color.white;
        }
        void RoundPad(Vector2 p,float radius,Color edge,bool active)
        {
            Circle(p,radius+3,C(0x071021,.45f));
            if(active) Circle(p,radius+6,C(0x88efc2,.36f));
            // A thin rim with a translucent middle, so incoming attacks stay visible.
            GUI.DrawTexture(new Rect(p.x-radius,p.y-radius,radius*2,radius*2),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,edge,active?6:3,radius);
            Circle(p,radius-4,active?C(0x197363,.8f):C(0x10263a,.53f));
        }
        void PhoneHud(Vector2 stick,int held,Vector2 steer,string status,int hits)
        {
            var center=StickCenter;
            RoundPad(center,118,C(0xb8e1d5,.76f),false);
            for(int i=-1;i<=1;i+=2)
            {
                Fill(center.x-2,center.y+109*i-8,4,16,Light);
                Fill(center.x+109*i-8,center.y-2,16,4,Light);
            }
            var thumb=center+stick*StickTravel;
            Circle(thumb,42,C(0xc3efea,.82f));Circle(thumb,39,C(0x367686,.87f));
            for(int i=0;i<4;i++)
            {
                var p=KeyPos(i);
                float r=Radius(i);
                bool active=i==held || (i==feedbackKey && Time.unscaledTime<feedbackUntil-.44f);
                RoundPad(p,r,active||i==0?Honey:C(0xc2e4d9),active);
                Txt(new Rect(p.x-r,p.y-r-2,r*2,r*2),(i+1).ToString(),(int)(r*1.2f),Light);
                if(i==held && steer!=Vector2.zero)Circle(p+steer.normalized*r,9,Mint);
            }
            if(Time.unscaledTime<feedbackUntil && !string.IsNullOrEmpty(TouchFeedback))
            {
                var p=KeyPos(feedbackKey);
                float width=Mathf.Max(111,TouchFeedback.Length*25+25);
                var tip=new Rect(Mathf.Clamp(p.x-width/2,6,phoneW-width-6),p.y-Radius(feedbackKey)-47,width,45);
                Frame(tip,Mint,Ink);Txt(tip,TouchFeedback,24,Light);
            }
            Frame(new Rect(20,12,284,80),Honey,Glass);
            Icon(Mage?"astral":"cat",new Rect(22,14,75,75));
            for(int i=0;i<5;i++)Icon((long)Health*5>i*SentinelRules.HeroMax?"heart":"lost",new Rect(101+38*i,24,34,31));
            Fill(102,66,185,9,Faint);
            Fill(102,66,185*Mathf.Clamp01(Health/(float)SentinelRules.HeroMax),9,Mint);
            Txt(new Rect(20,95,280,42),Fighting ? DuelHint : "命中  "+hits,22,Light);
            Frame(GearRect,Honey,Glass);Txt(GearRect,"月泉台  ·  设置",26,Honey);
            Frame(EditRect,Honey,Glass);Txt(EditRect,"编织",30,Honey);
            Frame(StopRect,Honey,Glass);
            Fill(StopRect.x+25,33,9,28,Honey);Fill(StopRect.x+42,33,9,28,Honey);
            if(!string.IsNullOrEmpty(status))
            {
                var box=new Rect(phoneW/2-177,95,354,48);Frame(box,Faint,Glass);Txt(box,status,24,Light);
            }
        }

        internal void PaintPhone(DojoLoadout data,int count,Vector2 stick,int held,Vector2 steer,string status,int hits)
        {
            if(Event.current.type!=EventType.Repaint || phoneScale<=0)return;
            if(label==null)
            {
                font=Resources.Load<Font>("DojoMobile/MoonwellSC");
                borrowedFont=font!=null;
                if(!font) font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Noto Sans CJK SC","sans-serif"},30);
                label=new GUIStyle{font=font,clipping=TextClipping.Clip,wordWrap=false,richText=false};
            }
            var old=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            try
            {
                GUI.depth=-100;GUI.color=Color.white;
                var origin=TopLeft;
                GUI.matrix=Matrix4x4.TRS(origin,Quaternion.identity,new Vector3(phoneScale,phoneScale,1));
                PhoneHud(stick,held,steer,status,hits);
                if(!Modal)return;
                GUI.matrix=old;
                Fill(0,0,Screen.width,Screen.height,C(0x020815,.71f));
                origin.x+=insetX*phoneScale;
                GUI.matrix=Matrix4x4.TRS(origin,Quaternion.identity,new Vector3(phoneScale,phoneScale,1));
                if(Open) PaintWeave(data);
                else PaintTraining(count);
            }
            finally{GUI.matrix=old;GUI.color=color;GUI.depth=depth;}
        }
    }
}
