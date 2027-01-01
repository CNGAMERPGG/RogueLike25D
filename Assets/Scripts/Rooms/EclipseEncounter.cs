using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    public sealed partial class EclipseRoom
    {
        Mesh edges;
        MeshRenderer edgeRenderer,bolt;
        EclipsePlan plan;
        EclipseWalk walk;
        Vector2 aim=Vector2.right,shot,velocity;
        readonly List<MeshRenderer> arrows=new();
        readonly List<MeshRenderer> icons=new(),pools=new();
        readonly HashSet<string> triggered=new(),locked=new();
        public string ExitId { get; private set; }
        public event System.Action<string> ExitRequested,EventTriggered;
        public bool Shooting=>bolt && bolt.enabled;

        void ConfigureEncounter(EclipseLayout data)
        {
            plan=data.Custom ? JsonUtility.FromJson<EclipsePlan>(JsonUtility.ToJson(data.plan)) : null;
            walk=plan==null ? null : new EclipseWalk(plan,posts);
            if(plan!=null)
            {
                if(!walk.Clear(feet,feet)) feet=spawn;
                while(icons.Count<plan.标记.Length)
                {
                    arrows.Add(Piece("Exit direction",Box(-40,-20,80,40),Texture2D.whiteTexture,-70));
                    icons.Add(Piece("Room marker",Box(-.5f,-1,1,1),Texture2D.whiteTexture,-15));
                    pools.Add(Shade(default,106,42,Color.white,-90));
                }
            }
            RestartEncounter();
        }

        void RestartEncounter()
        {
            ExitId=null;
            locked.Clear();
            triggered.Clear();
            aim=Vector2.right;
            if(bolt) bolt.enabled=false;
            for(int i=0;i<icons.Count;i++)
            {
                bool on=plan!=null && i<plan.标记.Length;
                arrows[i].enabled=false;
                on=on && plan.标记[i].类型!="追兵";
                icons[i].enabled=pools[i].enabled=on;
                if(!on) continue;
                var m=plan.标记[i];
                if(m.类型=="门" && m.封门 && !HasKey) locked.Add(m.名称);
                if(HasKey && m.名称=="月钥") { icons[i].enabled=pools[i].enabled=false; continue; }
                DrawMarker(i);
            }
        }

        void DrawMarker(int i)
        {
            var m=plan.标记[i];
            bool door=m.类型=="门",closed=locked.Contains(m.名称);
            var p=door ? EclipseBorder.DoorCenter(plan,m) : plan.Center(m.Cell);
            var icon=icons[i];
            icon.transform.localPosition=pools[i].transform.localPosition=World(p);
            pools[i].transform.localScale=Vector3.one;
            pools[i].sharedMaterial.color=closed ? new Color(1,.14f,.13f,.85f) :
                triggered.Contains(m.名称) ? new Color(.16f,1,.53f,.9f) : new Color(.58f,.39f,1,.88f);
            var mesh=icon.GetComponent<MeshFilter>().sharedMesh;
            Vector2 half,up;
            if(door)
            {
                bool front=m.Normal.x+m.Normal.y>0;
                half=new Vector2(EclipseGrid.Dx,m.Normal.x!=0 ? -EclipseGrid.Dy : EclipseGrid.Dy)*(m.门宽*.5f);
                up=new Vector2(0,front ? 47 : 210);
                PixelMaterial(icon,pixels.Door(m.门宽,closed,front));
                var direction=plan.Center(m.Cell+m.Normal)-plan.Center(m.Cell);
                arrows[i].transform.localPosition=World(p-direction*1.4f);
                PixelMaterial(arrows[i],pixels.Arrow(m.Normal));
                arrows[i].enabled=!closed;
                icon.sortingOrder=front ? -14 : -165;
            }
            else
            {
                bool seal=m.类型=="开关";
                half=new Vector2(seal ? 48 : 40,0);
                up=new Vector2(0,seal ? 48 : 104);
                if(seal) icon.transform.localPosition+=Vector3.down*24;
                PixelMaterial(icon,seal ? pixels.Seal : pixels.Star);
                icon.sortingOrder=-15;
            }
            mesh.vertices=new[]{World(-half-up),World(half-up),World(half),World(-half)};
            mesh.RecalculateBounds();
        }

        public bool SetDoor(string id,bool sealedDoor)
        {
            if(plan==null) return false;
            for(int i=0;i<plan.标记.Length;i++)
            {
                var m=plan.标记[i];
                if(m.类型!="门" || m.名称!=id) continue;
                if(sealedDoor) locked.Add(id); else locked.Remove(id);
                DrawMarker(i);
                return true;
            }
            return false;
        }

        public bool TryExit()
        {
            if(plan==null || ExitId!=null) return false;
            for(int i=0;i<plan.标记.Length;i++)
            {
                var m=plan.标记[i];
                if(m.类型!="门" || locked.Contains(m.名称)) continue;
                for(int k=0;k<m.门宽;k++)
                    if(m.Part(k)==plan.Cell(feet))
                    {
                        if(Journey!=null)
                        {
                            if(!Travel(m.名称)) return false;
                            ExitRequested?.Invoke(m.名称);
                            return true;
                        }
                        ExitId=m.名称;
                        pools[i].sharedMaterial.color=new Color(.13f,1,.63f,1);
                        pools[i].transform.localScale=new Vector3(2,2,1);
                        if(bolt) bolt.enabled=false;
                        ExitRequested?.Invoke(ExitId);
                        return true;
                    }
            }
            return false;
        }

        void Touch()
        {
            for(int i=0;i<plan.标记.Length;i++)
            {
                var m=plan.标记[i];
                if((m.类型!="事件" && m.类型!="开关") || plan.Cell(feet)!=m.Cell || !triggered.Add(m.名称)) continue;
                foreach(var d in plan.标记)
                    if(d.类型=="门" && d.开关==m.名称) SetDoor(d.名称,false);
                DrawMarker(i);
                if(Journey!=null && m.名称=="月钥")
                {
                    CollectKey();
                    icons[i].enabled=pools[i].enabled=false;
                }
                EventTriggered?.Invoke(m.名称);
                return;
            }
        }

        Vector2 Slide(Vector2 a,Vector2 b)
        {
            if(walk.Clear(a,b)) return b;
            Vector2 best=a;
            float distance=(a-b).sqrMagnitude;
            foreach(var axis in Axes)
            {
                var q=a+axis*Vector2.Dot(b-a,axis);
                if((q-b).sqrMagnitude>=distance || !walk.Clear(a,q)) continue;
                best=q;
                distance=(q-b).sqrMagnitude;
            }
            return best;
        }
        static readonly Vector2[] Axes={new Vector2(45,18.75f).normalized,new Vector2(-45,18.75f).normalized,Vector2.right,Vector2.up};

        public bool Fire(Vector2 direction)
        {
            if(plan==null || Shooting || direction==Vector2.zero || ExitId!=null) return false;
            if(!bolt) bolt=Shade(default,38,38,new Color(.6f,.87f,1,1),50);
            shot=feet;
            velocity=direction.normalized*760;
            bolt.enabled=true;
            bolt.transform.localPosition=World(shot)+Vector3.up*36;
            return true;
        }

        public Vector2 MarkerPosition(int i)
        {
            Vector3 p=pools[i].transform.localPosition;
            return new Vector2(p.x,-p.y);
        }

        void TickEncounter(float seconds)
        {
            if(plan==null || ExitId!=null) return;
            for(int i=0;i<plan.标记.Length;i++)
            {
                if(!arrows[i].enabled) continue;
                float glow=.76f+.24f*Mathf.Sin(3.2f*Time.time+i);
                arrows[i].sharedMaterial.color=new Color(1,1,1,glow);
                pools[i].transform.localScale=new Vector3(2.1f,1.2f+glow*.4f,1);
            }
            if(!Shooting) return;
            int steps=Mathf.Max(1,Mathf.CeilToInt(seconds*760/8));
            for(int s=0;s<steps;s++)
            {
                var next=shot+velocity*(seconds/steps);
                if(!walk.Clear(shot,next,true)) { bolt.enabled=false; return; }
                shot=next;
            }
            bolt.transform.localPosition=World(shot)+Vector3.up*36;
        }
    }
}
