using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed partial class EnemyWaveDirector
    {
        public bool trackingRecycling=true,encirclementsEnabled=true;
        public int RecycledCount{get;private set;}public int EncirclementsSpawned{get;private set;}
        public int RingAlive{get{int n=0;foreach(var e in enemies)if(e&&e.encircler&&e.actor&&e.gameObject.activeInHierarchy&&!e.actor.Model.Tags.Has("State.Dead"))n++;return n;}}
        public bool RingPending=>ringWarningLeft>0;public Vector3 PendingRingCenter=>ringCenter;
        private readonly List<EncirclementWave> rings=new List<EncirclementWave>();private float nextRing,ringWarningLeft;private Vector3 ringCenter;private GameObject ringWarning;
        private void ResetEncirclements(){CancelRingWarning();nextRing=EncirclementRules.FirstRing;RecycledCount=EncirclementsSpawned=0;}
        private bool GroundViewBounds(out Vector3 min,out Vector3 max)
        {
            if(!view)view=Camera.main;min=Vector3.one*float.PositiveInfinity;max=Vector3.one*float.NegativeInfinity;if(!view)return false;
            for(int x=0;x<2;x++)for(int y=0;y<2;y++){var ray=view.ViewportPointToRay(new Vector3(x,y,0));float t;if(!new Plane(Vector3.up,Vector3.zero).Raycast(ray,out t))return false;var p=ray.GetPoint(t);min=Vector3.Min(min,p);max=Vector3.Max(max,p);}return true;
        }
        private bool SpawnClear(Vector3 point,float scale)
        {
            return !Physics.CheckCapsule(point+Vector3.up*(.33f*scale+.08f),point+Vector3.up*(1.3f*scale),.33f*scale,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }
        public bool TryFindRecyclePoint(WaveEnemy enemy,out Vector3 point)
        {
            point=Vector3.zero;if(!enemy||!player||!view)return false;var direction=player.transform.position-enemy.transform.position;direction.y=0;if(direction.sqrMagnitude<.01f)direction=player.LastMoveDirection;direction.y=0;direction.Normalize();
            float radius=CorridorRadius(player.transform.position)+3,scale=enemy.transform.localScale.x/.65f;var planes=GeometryUtility.CalculateFrustumPlanes(view);
            for(int i=0;i<24;i++)
            {
                float angle=i==0?0:((i%2==0)?1:-1)*((i+1)/2)*3;var forward=Quaternion.AngleAxis(angle,Vector3.up)*direction;
                var candidate=player.transform.position+forward*(radius+(i/8)*2);candidate.y=0;
                if(GeometryUtility.TestPlanesAABB(planes,new Bounds(candidate+Vector3.up*scale,new Vector3(2,3,2)*scale))||!SpawnClear(candidate,scale))continue;point=candidate;return true;
            }return false;
        }
        private void UpdateTracking(float seconds)
        {
            if(!trackingRecycling)return;Vector3 min,max;if(!GroundViewBounds(out min,out max))return;var planes=GeometryUtility.CalculateFrustumPlanes(view);
            foreach(var enemy in enemies.ToArray())
            {
                if(!enemy||!enemy.IsTracking||!enemy.actor||enemy.actor.Model==null||!enemy.gameObject.activeInHierarchy||enemy.actor.Model.Tags.Has("State.Dead"))continue;
                var p=enemy.transform.position;float m=EncirclementRules.TrackingMargin;bool far=p.x<min.x-m||p.x>max.x+m||p.z<min.z-m||p.z>max.z+m;
                float scale=enemy.transform.localScale.x/.65f;if(!far||GeometryUtility.TestPlanesAABB(planes,new Bounds(p+Vector3.up*.3f,new Vector3(2,3,2)*scale))){enemy.offscreenAge=0;continue;}
                enemy.offscreenAge+=seconds;var model=enemy.actor.Model;
                if(enemy.offscreenAge<EncirclementRules.TrackingDelay||Elapsed<enemy.nextRecycle||model.Tags.Has("State.Casting")||model.Tags.Has("State.Airborne")||model.Tags.Has("State.Stunned")||model.Tags.Has("State.Rooted")||model.Tags.Has("State.HitReact"))continue;
                Vector3 point;if(!TryFindRecyclePoint(enemy,out point)){enemy.nextRecycle=Elapsed+1;continue;}
                var body=enemy.GetComponent<CharacterController>();bool enabled=body&&body.enabled;if(body)body.enabled=false;enemy.transform.position=point+Vector3.up*enemy.transform.localScale.y;if(body)body.enabled=enabled;
                var paper=enemy.GetComponent<EnemyPaperAnimator>();if(paper)paper.ResetMotionOrigin();var eliteArt=enemy.GetComponent<ElitePaperAnimator>();if(eliteArt)eliteArt.ResetMotionOrigin();WardenUnitPassage.NotifySpawned(enemy.actor);UnitPhasing.NotifySpawned(enemy.actor);enemy.offscreenAge=0;enemy.nextRecycle=Elapsed+EncirclementRules.RecycleCooldown;enemy.Recycles++;RecycledCount++;
            }
        }
        private void TickEncirclements(float seconds)
        {
            if(!encirclementsEnabled)return;rings.RemoveAll(w=>!w);
            if(ringWarningLeft>0){ringWarningLeft-=seconds;if(ringWarningLeft<=0){SpawnEncirclement(ringCenter);CancelRingWarning();}}
            if(ringWarningLeft<=0&&Elapsed>=nextRing)
            {
                if(RingAlive>0){nextRing=Elapsed+5;return;}ringCenter=player.transform.position;ringCenter.y=0;ringWarningLeft=EncirclementRules.Warning;nextRing=Elapsed+EncirclementRules.Interval(Elapsed);ShowRingWarning();
            }
        }
        public int SpawnEncirclement(Vector3 center)
        {
            if(!player||!catalog)return 0;center.y=0;Vector3 min,max;if(!GroundViewBounds(out min,out max))return 0;var shift=center-(min+max)*.5f;min+=shift;max+=shift;var bounds=new BossArenaBounds(min.x,max.x,min.z,max.z);float phase=UnityEngine.Random.value;float depthScale=1/Mathf.Max(.25f,Mathf.Abs(view.transform.forward.y));var layout=new ScreenCircleLayout(bounds,phase,depthScale);int requested=layout.Count;if(maximumAlive-AliveCount<requested){nextRing=Elapsed+5;return 0;}
            var wave=new GameObject("Circular encirclement").AddComponent<EncirclementWave>();wave.Initialize(center,1);wave.ConfigureScreen(bounds,phase,depthScale);rings.Add(wave);int made=0;var planes=GeometryUtility.CalculateFrustumPlanes(view);
            for(int i=0;i<requested;i++)
            {
                Vector3 point=Vector3.zero,outward=Vector3.forward;bool clear=false;
                for(int attempt=0;attempt<32;attempt++){var slot=layout.Slot(i,requested,4+attempt*.85f);point=new Vector3(slot.X,0,slot.Z);outward=new Vector3(slot.OutX,0,slot.OutZ);if(SpawnClear(point,1.12f)&&!GeometryUtility.TestPlanesAABB(planes,new Bounds(point+Vector3.up*2.1f,new Vector3(5,5,5)))){clear=true;break;}}
                if(!clear)continue;var marker=CreateEnemy(point,Difficulty,false,1.12f,true);marker.name="Hollowbark Warden #"+TotalSpawned;var a=marker.actor.Model.Attributes;a.SetBase("MaxHealth",EncirclementRules.Health(Elapsed));a.SetBase("Health",a.Get("MaxHealth"));a.SetBase("MoveSpeed",EncirclementRules.Speed);marker.actor.experienceReward=20;marker.gameObject.AddComponent<EncirclementAgent>().Initialize(wave,outward,i,requested);wave.Register(marker);made++;
            }
            if(made!=requested){wave.Retire();rings.Remove(wave);nextRing=Elapsed+5;return 0;}EncirclementsSpawned++;return made;
        }
        private void ShowRingWarning()
        {
            if(ringWarning)Destroy(ringWarning);ringWarning=new GameObject("Hollowbark encirclement warning");
            for(int i=0;i<12;i++){var go=new GameObject("Inward bark mark",typeof(LineRenderer));go.transform.SetParent(ringWarning.transform,false);var line=go.GetComponent<LineRenderer>();line.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");line.positionCount=3;line.widthMultiplier=.07f;line.startColor=line.endColor=new Color(.48f,.43f,.22f,.8f);var radial=Quaternion.AngleAxis(i*30,Vector3.up)*Vector3.forward;var side=Vector3.Cross(Vector3.up,radial);var p=ringCenter+radial*3.8f+Vector3.up*.065f;line.SetPosition(0,p+radial*.5f+side*.3f);line.SetPosition(1,p);line.SetPosition(2,p+radial*.5f-side*.3f);}
        }
        private void CancelRingWarning(){ringWarningLeft=0;if(ringWarning)Destroy(ringWarning);ringWarning=null;}
        private void ClearRings(){CancelRingWarning();foreach(var ring in rings)if(ring)ring.Retire();rings.Clear();}
    }
}