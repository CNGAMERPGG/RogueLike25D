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
        Vector2Int? target;
        readonly List<MeshRenderer> icons=new(),pools=new();
        readonly HashSet<string> triggered=new(),locked=new();
        EclipseAtlas gates,props;
        Texture2D melee;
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
            target=null;
            aim=Vector2.right;
            if(bolt) bolt.enabled=false;
            for(int i=0;i<icons.Count;i++)
            {
                bool on=plan!=null && i<plan.标记.Length;
                icons[i].enabled=pools[i].enabled=on;
                if(!on) continue;
                var m=plan.标记[i];
                if(m.类型=="门" && m.封门) locked.Add(m.名称);
                DrawMarker(i);
            }
        }

        void DrawMarker(int i)
        {
            var m=plan.标记[i];
            bool door=m.类型=="门",enemy=m.类型=="追兵",closed=locked.Contains(m.名称);
            var p=plan.Center(m.Cell);
            if(door) p=EclipseBorder.DoorCenter(plan,m);
            var icon=icons[i];
            icon.transform.localPosition=pools[i].transform.localPosition=World(p);
            pools[i].transform.localScale=Vector3.one;
            pools[i].sharedMaterial.color=closed || enemy ? new Color(1,.14f,.13f,.85f) :
                triggered.Contains(m.名称) ? new Color(.16f,1,.53f,.9f) : new Color(.58f,.39f,1,.88f);
            var mat=icon.sharedMaterial;
            if(enemy)
            {
                // Moonwell melee idle, original 442 x 439 frame and foot pivot.
                melee??=Resources.Load<Texture2D>("Moonwell/melee");
                mat.mainTexture=melee;
                mat.mainTextureScale=new Vector2(442f/melee.width,439f/melee.height);
                mat.mainTextureOffset=new Vector2(0,1-mat.mainTextureScale.y);
                icon.transform.localScale=new Vector3(177,176,1);
                icon.transform.localPosition+=Vector3.down*38;
                return;
            }
            var atlas=door ? (gates??=EclipseAtlas.Load("Architecture",16)) : (props??=EclipseAtlas.Load("Chambers",16));
            var cut=atlas.切片[door ? (closed ? 0 : 2) : m.类型=="开关" ? 7 : 9];
            var uv=cut.UV(atlas.图宽,atlas.图高);
            mat.mainTexture=atlas.Texture;
            mat.mainTextureScale=uv.size;
            mat.mainTextureOffset=uv.min;
            float h=door ? 180 : 82;
            float width=door ? Mathf.Clamp(m.门宽*45+22,72,238) : h*cut.宽/cut.高;
            icon.transform.localScale=new Vector3(door && m.Normal.x!=0 ? -width : width,h,1);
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
                if(plan.标记[i].类型!="追兵" || !icons[i].enabled) continue;
                if(seconds<=0) break;
                if(target!=plan.Cell(feet)) { target=plan.Cell(feet); walk.Flood(feet); }
                var p=MarkerPosition(i);
                var q=Vector2.MoveTowards(p,walk.Next(p,feet),112*seconds);
                if(Vector2.Distance(q,feet)<42 || !walk.Clear(p,q)) continue;
                pools[i].transform.localPosition=World(q);
                icons[i].transform.localPosition=World(q)+Vector3.down*38;
                icons[i].sortingOrder=q.y>feet.y ? 8 : -15;
            }
            if(!Shooting) return;
            int steps=Mathf.Max(1,Mathf.CeilToInt(seconds*760/8));
            for(int s=0;s<steps;s++)
            {
                var next=shot+velocity*(seconds/steps);
                if(!walk.Clear(shot,next,true)) { bolt.enabled=false; return; }
                shot=next;
                for(int i=0;i<plan.标记.Length;i++)
                    if(plan.标记[i].类型=="追兵" && icons[i].enabled && Vector2.Distance(shot,MarkerPosition(i))<28)
                    {
                        icons[i].enabled=pools[i].enabled=bolt.enabled=false;
                        return;
                    }
            }
            bolt.transform.localPosition=World(shot)+Vector3.up*36;
        }
    }
}
