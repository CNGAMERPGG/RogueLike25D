using System;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        // Each row has five projected views. Left-facing poses mirror around
        // the actor's ground contact, never around the sprite's changing bounds.
        [Serializable]
        sealed class SwordPoses
        {
            public int pages, stride;
            public int[] cells;
            [NonSerialized] Texture2D[] textures;
            internal const int Views=5, Frames=13, Cell=11;
            internal static SwordPoses Load()
            {
                var source=Resources.Load<TextAsset>("SwordDojo/katana");
                if (!source) throw new InvalidOperationException("Missing SwordDojo/katana");
                var poses=JsonUtility.FromJson<SwordPoses>(source.text);
                Resources.UnloadAsset(source);
                if (poses.pages<1 || poses.stride!=Frames*Views || poses.cells.Length!=32*poses.stride*Cell)
                    throw new InvalidOperationException("Dojo pose layout is out of date");
                poses.textures=new Texture2D[poses.pages];
                return poses;
            }
            internal Texture2D Page(int page)
            {
                var tex=textures[page];
                if (!tex)
                {
                    tex=Resources.Load<Texture2D>("SwordDojo/katana"+page);
                    if (!tex || tex.width!=2048 || tex.filterMode!=FilterMode.Point)
                        throw new InvalidOperationException("Missing or downsampled dojo poses "+page);
                    textures[page]=tex;
                }
                return tex;
            }
            internal void Unload()
            {
                foreach (var tex in textures) if (tex) Resources.UnloadAsset(tex);
            }
        }

        SwordPoses swordPoses;
        internal void ReleaseSwordAvatar() { swordPoses?.Unload(); swordPoses=null; }
        internal void CheckSwordAvatar()
        {
            swordPoses ??= SwordPoses.Load();
            int[] c=swordPoses.cells;
            for (int k=0;k<c.Length;k+=SwordPoses.Cell)
            {
                var t=swordPoses.Page(c[k]);
                if (c[k+1]<0 || c[k+2]<0 || c[k+3]<=0 || c[k+4]<=0 ||
                    c[k+1]+c[k+3]>t.width || c[k+2]+c[k+4]>t.height)
                    throw new InvalidOperationException("Invalid sword frame "+k);
            }
        }

        static void SwordTrack(SwordPractice s,out int track,out int frame)
        {
            if (!s.Playing)
            {
                track=s.Moving?1:0;
                frame=s.Moving?(int)(s.Hero.Stride/4)%12:s.Ticks/7%12;
                return;
            }
            var beat=s.Beat;
            int age=s.Frame-beat.Hit;
            int tier=SwordSequence.Tier(s.Slot);
            track=s.DrawCut?(s.Posture==SwordMove.Rise?30:29):2+(int)s.Posture*3+tier;
            // Spend extra windup on loading the blade. The last three poses
            // before contact and the initial follow-through stay fast.
            if (s.Posture<=SwordMove.Thrust)
            {
                int offset=s.ContactDelta;
                int drive=Mathf.Min(6,s.WindupTicks);
                if (offset < -drive)
                {
                    float t=Mathf.InverseLerp(-s.WindupTicks,-drive,offset);
                    frame=Mathf.RoundToInt(Mathf.Lerp(s.FlowingIn?2:0,3,t));
                }
                else if (offset<0) frame=3+(offset+drive)*3/drive;
                else if (s.Slot.Sheathe && offset>=4)
                {
                    track=31;
                    frame=Mathf.RoundToInt(12*Mathf.InverseLerp(4,s.LinkTicks,offset));
                }
                else if (offset<=6) frame=6+offset/2;
                else frame=9+Mathf.RoundToInt(3*Mathf.InverseLerp(6,s.RecoveryTicks,offset));
                return;
            }
            if (age<=0)
            {
                float t=Mathf.InverseLerp(beat.From,beat.Hit,s.Frame);
                frame=age==0?6:Mathf.Min(5,(int)(t*6));
            }
            else
            {
                frame=age<=2?6+age:8+Mathf.RoundToInt(4*Mathf.InverseLerp(beat.Hit+2,beat.To,s.Frame));
            }
        }

        void DrawSwordAvatar(SwordPractice s)
        {
            swordPoses ??= SwordPoses.Load();
            var hero=s.Hero;
            var ground=ScreenPoint(hero.Pos);
            var point=ground+Vector2.up*(s.AirHeight*zoom);
            var v=s.Playing?s.Direction:s.Moving?hero.Facing:hero.Aim;
            var facing=new Vector2(v.X,v.Y).normalized;
            if (facing.sqrMagnitude<.001f) facing=Vector2.right;
            bool left=facing.x<0;
            int view=2+Mathf.RoundToInt(Mathf.Atan2(facing.y,Mathf.Abs(facing.x))*(4/Mathf.PI));
            SwordTrack(s,out var track,out var frame);
            int k=(track*swordPoses.stride+view*SwordPoses.Frames+frame)*SwordPoses.Cell;
            var c=swordPoses.cells;
            var tex=swordPoses.Page(c[k]);
            float unit=HeightAt(hero.Pos,39)/84;
            float sx=left?-unit:unit;
            var grip=point+new Vector2(c[k+7]*sx,c[k+8]*unit);
            var tip=point+new Vector2(c[k+9]*sx,c[k+10]*unit);
            var box=new Rect(point.x+(left?-c[k+5]-c[k+3]:c[k+5])*unit,point.y+c[k+6]*unit,c[k+3]*unit,c[k+4]*unit);
            var uv=new Rect((c[k+1]+(left?c[k+3]:0))/(float)tex.width,1-(c[k+2]+c[k+4])/(float)tex.height,
                (left?-c[k+3]:c[k+3])/(float)tex.width,c[k+4]/(float)tex.height);
            float shadow=Mathf.Lerp(12,8,Mathf.Clamp01(s.AirHeight/48))*zoom;
            Ring(ground,shadow*.73f,shadow*.56f,Fade(ink,.66f),.41f);
            Ring(ground,13*zoom,2,Fade(mint,.82f),.45f);
            var saved=GUI.color;
            if(s.Playing && s.Effects && (s.Posture==SwordMove.Dodge || s.DrawCut || s.Posture==SwordMove.Thrust)
                && frame>=3 && frame<=8)
            {
                for (int n=2;n>=1;n--)
                {
                    var echo=box;
                    echo.position-=facing*(n*zoom*(s.DrawCut?13:8));
                    GUI.color=Fade(mint,.42f/n);
                    GUI.DrawTextureWithTexCoords(echo,tex,uv);
                }
            }
            GUI.color=hero.HitFlash>0 ? Color.Lerp(Color.white,new Color(3.5f,.08f,.08f),Mathf.Clamp01(hero.HitFlash*6)) : Color.white;
            GUI.DrawTextureWithTexCoords(box,tex,uv);
            GUI.color=saved;
            if (s.Playing && s.Effects) SwordTrail(s,point,facing,grip,tip);
            // The small chevron always follows the live cursor or stick. The
            // current cast remains locked to its own heading until its link.
            Vector2 aim=new Vector2(s.AimPreview.X,s.AimPreview.Y).normalized;
            if (aim.sqrMagnitude<.01f) return;
            var side=new Vector2(-aim.y,aim.x);
            var end=ground+aim*zoom*(aim.y<-.55f?54:29);
            for (int j=-1;j<=1;j+=2)
                Line(end-aim*zoom*6+side*zoom*(j*4),end,3,gold);
        }

        void SwordTrail(SwordPractice s,Vector2 foot,Vector2 facing,Vector2 grip,Vector2 tip)
        {
            float age=s.ContactDelta*.5f;
            var move=s.Posture;
            int tier=SwordSequence.Tier(s.Slot);
            Color accent=s.DrawCut?gold:tier==2?new Color(.52f,.83f,1):mint;
            if(move==SwordMove.Guard)
            {
                if (!s.Armed) return;
                bool perfect=s.Hero.PerfectGuardTicks>0;
                Arc(foot+Vector2.up*(zoom*16),facing,zoom*(22+tier*2),.86f,perfect?7:4,
                    Fade(perfect?gold:mint,.86f),true);
                return;
            }
            if(move==SwordMove.Charge || move==SwordMove.Jump || move==SwordMove.Dodge)
            {
                if(move==SwordMove.Charge)
                {
                    Glint(grip,gold,zoom*(4+Mathf.Clamp01(s.Progress*2)*(4+tier*2)));
                    for(int i=0;i<4+tier*2;i++)
                    {
                        float p=Mathf.Repeat(s.Ticks*.035f+i*.28f,1);
                        var vec=Rotate(Vector2.right,i*2.4f);
                        Line(grip+vec*zoom*(21-18*p),grip+vec*zoom*(18-16*p),2,Fade(mint,Mathf.Sin(p*Mathf.PI)));
                    }
                }
                return;
            }
            if(age< -2 || age>5) return;
            float fade=age<0?(age+3)*.23f:1-age/6f;
            float length=s.Radius*zoom;
            var origin=foot+Vector2.up*(zoom*16);
            var side=new Vector2(-facing.y,facing.x);
            if(move==SwordMove.Thrust || s.DrawCut)
            {
                for(int i=-1;i<=1;i++)
                {
                    var offset=side*(i*zoom*4);
                    Line(origin+offset,origin+facing*length+offset*.32f,(i==0?4:1.4f)*zoom,Fade(accent,fade));
                }
                Line(grip,origin+facing*length,zoom*1.5f,Fade(ivory,fade));
            }
            if(move!=SwordMove.Thrust)
            {
                float sign=move==SwordMove.Reverse?-1:1;
                float half=Mathf.Max(.14f,s.HalfAngle);
                bool vertical=move==SwordMove.Rise || move==SwordMove.Down;
                float begin=Mathf.Clamp01(age/5f)*.85f;
                float complete=Mathf.Clamp01((age+3)*.25f);
                Vector2 previous=default;
                for(int i=0;i<=20;i++)
                {
                    float t=Mathf.Lerp(begin,complete,i/20f);
                    Vector2 p;
                    if(vertical)
                    {
                        float z=move==SwordMove.Rise?t:1-t;
                        p=foot+facing*(length*(.66f+.31f*Mathf.Sin(z*Mathf.PI)))+
                            side*(length*(t-.5f)*.52f)+Vector2.up*(zoom*(3+z*(43+tier*5)));
                    }
                    else p=origin+Rotate(facing,(2*t-1)*half*sign)*length;
                    if(i>0)
                    {
                        float width=(1+Mathf.Sin((i-.5f)*Mathf.PI/20)*(5+tier))*zoom;
                        Line(previous,p,width,Fade(accent,fade*.74f));
                        Line(previous,p,width*.31f,Fade(ivory,fade));
                    }
                    previous=p;
                }
            }
            if(age>=-1 && age<3) Glint(tip,Fade(ivory,fade),zoom*(6+tier*2));
        }
    }
}
