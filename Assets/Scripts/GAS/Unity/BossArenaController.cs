using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(900)]
    public sealed class BossArenaController:MonoBehaviour
    {
        public const float CameraSize=10.5f,WallThickness=.8f;
        public BossArenaBounds Bounds{get;private set;}public bool Released{get;private set;}public GameObject BoundaryRoot=>root;public int ClearedPropsCount=>cleared.Count;public float BoundaryGlow{get;private set;}
        public IReadOnlyList<BoxCollider> Walls=>walls;private BossEncounter boss;private AbilitySystemComponent player;private PlayerController25D movement;private Camera view;private GameObject root;private WoodlandEnvironment world;
        private float oldSize,oldHeight,oldPitch,lastAspect=-1,age;private readonly List<BoxCollider> walls=new List<BoxCollider>();private readonly List<GameObject> cleared=new List<GameObject>();private readonly LineRenderer[] dark=new LineRenderer[4],glow=new LineRenderer[4];
        public float PlayerInset{get{var body=player?player.GetComponent<CharacterController>():null;return (body?body.radius*Mathf.Max(Mathf.Abs(player.transform.lossyScale.x),Mathf.Abs(player.transform.lossyScale.z)):.4f)+WallThickness*.5f+.08f;}}
        public void Initialize(BossEncounter owner)
        {
            boss=owner;player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);if(!player){enabled=false;return;}movement=player.GetComponent<PlayerController25D>();view=Camera.main;world=WoodlandEnvironment.Current;oldSize=movement.cameraSize;oldHeight=movement.cameraHeight;oldPitch=movement.cameraPitch;
            movement.LockArenaCamera(owner.ArenaCenter,CameraSize,22,55);root=new GameObject("Boss arena thorn boundary");
            for(int i=0;i<4;i++){var go=new GameObject("Solid arena edge "+i,typeof(BoxCollider));go.transform.SetParent(root.transform,false);walls.Add(go.GetComponent<BoxCollider>());dark[i]=Line("Dry ink thorns "+i,.16f);glow[i]=Line("Boundary warning "+i,.035f);}
            RefreshBounds(true);ConstrainPlayer();
        }
        public void SetRestoreFraming(float size,float height,float pitch){oldSize=size;oldHeight=height;oldPitch=pitch;}
        private LineRenderer Line(string label,float width){var go=new GameObject(label,typeof(LineRenderer));go.transform.SetParent(root.transform,false);var line=go.GetComponent<LineRenderer>();line.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");line.widthMultiplier=width;line.positionCount=65;line.sortingOrder=-20000;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return line;}
        public void RefreshBounds(bool force=false)
        {
            if(Released||!view||!root)return;if(!force&&Mathf.Abs(lastAspect-view.aspect)<.00001f)return;lastAspect=view.aspect;Vector3 min=Vector3.one*float.PositiveInfinity,max=Vector3.one*float.NegativeInfinity;
            foreach(float x in new[]{.075f,.925f})foreach(float y in new[]{.11f,.89f}){var ray=view.ViewportPointToRay(new Vector3(x,y,0));float t;if(!new Plane(Vector3.up,Vector3.zero).Raycast(ray,out t))return;var p=ray.GetPoint(t);min=Vector3.Min(min,p);max=Vector3.Max(max,p);}
            Bounds=new BossArenaBounds(min.x,max.x,min.z,max.z);float width=max.x-min.x,depth=max.z-min.z;Vector3 center=(min+max)*.5f;
            walls[0].transform.position=new Vector3(min.x,6,center.z);walls[1].transform.position=new Vector3(max.x,6,center.z);walls[2].transform.position=new Vector3(center.x,6,min.z);walls[3].transform.position=new Vector3(center.x,6,max.z);
            walls[0].size=walls[1].size=new Vector3(WallThickness,12,depth+WallThickness);walls[2].size=walls[3].size=new Vector3(width+WallThickness,12,WallThickness);
            if(world)foreach(var prop in world.GetComponentsInChildren<WoodlandProp>(true)){if(!prop.gameObject.activeSelf)continue;var p=prop.transform.position;if(p.x>min.x-1&&p.x<max.x+1&&p.z>min.z-1&&p.z<max.z+1){cleared.Add(prop.gameObject);prop.gameObject.SetActive(false);}}
            Physics.SyncTransforms();
        }
        public void ConstrainPlayer()
        {
            if(Released||!player)return;var before=player.transform.position;var after=new Vector3(Bounds.ClampX(before.x,PlayerInset),before.y,Bounds.ClampZ(before.z,PlayerInset));if((after-before).sqrMagnitude<.000001f)return;var body=player.GetComponent<CharacterController>();bool on=body&&body.enabled;if(body)body.enabled=false;player.transform.position=after;if(body)body.enabled=on;
        }
        private void LateUpdate()
        {
            if(Released||!boss||!player)return;if(boss.Defeated){Release();return;}RefreshBounds();ConstrainPlayer();age+=Time.deltaTime;var p=player.transform.position;float distance=Mathf.Min(p.x-Bounds.MinX,Bounds.MaxX-p.x,p.z-Bounds.MinZ,Bounds.MaxZ-p.z);BoundaryGlow=Mathf.Lerp(.25f,.95f,1-Mathf.Clamp01((distance-PlayerInset)/2));
            Vector3[] corners={new Vector3(Bounds.MinX,0,Bounds.MinZ),new Vector3(Bounds.MinX,0,Bounds.MaxZ),new Vector3(Bounds.MaxX,0,Bounds.MaxZ),new Vector3(Bounds.MaxX,0,Bounds.MinZ)};
            for(int edge=0;edge<4;edge++){var a=corners[edge];var b=corners[(edge+1)%4];var inward=(boss.ArenaCenter-(a+b)*.5f).normalized;dark[edge].startColor=dark[edge].endColor=new Color(.13f,.11f,.09f,.96f);glow[edge].startColor=glow[edge].endColor=new Color(.78f,.37f,.19f,BoundaryGlow);for(int i=0;i<65;i++){float thorn=i%4==1?.34f:i%4==3?-.12f:0;var point=Vector3.Lerp(a,b,i/64f)+inward*(thorn+Mathf.Sin(i*2.3f+age*.8f)*.055f)+Vector3.up*(.08f+Mathf.Abs(Mathf.Sin(i*1.7f+age*.6f))*.16f);dark[edge].SetPosition(i,point);glow[edge].SetPosition(i,point+Vector3.up*.025f);}}
        }
        public void Release(){if(Released)return;Released=true;if(root){root.SetActive(false);Destroy(root);}foreach(var prop in cleared)if(prop)prop.SetActive(true);cleared.Clear();if(movement)movement.SetCameraFraming(oldSize,oldHeight,oldPitch);if(boss)boss.RestoreWorldStreaming();}
        private void OnDestroy(){Release();}
    }
}