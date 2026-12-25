using UnityEngine;using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed class GunnerBarrel:MonoBehaviour
    {
        public GunnerCombat Owner{get;private set;}public bool Exploded{get;private set;}public bool Ignited{get;private set;}public float Born{get;private set;}public CapsuleCollider Body{get;private set;}public bool Landed{get;private set;}public Transform Visual=>art;public float ExplosionRadius=>Owner.BlastRadius*radiusScale;
        private float powerScale=1,radiusScale=1;private GunnerChain chain;private Vector3 origin;
        public void Configure(float power,float radius){powerScale=power;radiusScale=radius;}
        private float life,armed,delay,artScale=1;private int depth;private Vector3 landing,start;private float flight;private Transform art;private Material material;private MeshRenderer footprint;private Mesh shadowMesh;
        private static bool Clear(Vector3 point,Collider ignore=null)
        {
            var a=point+Vector3.up*(GunnerRules.BarrelBodyRadius+.04f);var b=point+Vector3.up*(GunnerRules.BarrelBodyHeight-GunnerRules.BarrelBodyRadius+.04f);
            foreach(var body in Physics.OverlapCapsule(a,b,GunnerRules.BarrelBodyRadius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(body!=ignore)return false;return true;
        }
        public static bool FindClearPoint(GunnerCombat owner,Vector3 desired,Vector3 origin,float reach,out Vector3 result)
        {
            for(int ring=0;ring<4;ring++)for(int i=0;i<(ring==0?1:8);i++)
            {
                var offset=Quaternion.AngleAxis(i*45,Vector3.up)*owner.Aim*(ring*.4f);var point=desired+offset;point.y=.035f;
                foreach(var arena in FindObjectsByType<BossArenaController>())if(!arena.Released){point.x=arena.Bounds.ClampX(point.x,.65f);point.z=arena.Bounds.ClampZ(point.z,.65f);}
                var delta=point-origin;delta.y=0;if(delta.magnitude>reach+.01f||!Clear(point)||!CombatHurtVolume.ClearTerrain(origin,point))continue;result=point;return true;
            }
            result=desired;return false;
        }
        public static GunnerBarrel Spawn(GunnerCombat owner,Vector3 point,bool thrown)
        {
            point.y=.035f;if(!owner||!Clear(point))return null;var root=new GameObject("Friendly solid gunpowder barrel");root.transform.position=thrown?owner.transform.position:point;
            var b=root.AddComponent<GunnerBarrel>();b.Owner=owner;b.origin=owner.transform.position;b.Born=Time.time;b.landing=point;b.start=root.transform.position;b.flight=thrown?.5f:0;b.armed=b.flight+.15f;b.Landed=!thrown;
            b.Body=root.AddComponent<CapsuleCollider>();b.Body.radius=GunnerRules.BarrelBodyRadius;b.Body.height=GunnerRules.BarrelBodyHeight;b.Body.center=Vector3.up*(GunnerRules.BarrelBodyHeight*.5f);b.Body.isTrigger=false;b.Body.enabled=!thrown;
            b.art=new GameObject("Large ink powder barrel",typeof(SpriteRenderer)).transform;b.art.SetParent(root.transform,false);var renderer=b.art.GetComponent<SpriteRenderer>();var lib=Resources.Load<GunnerArtLibrary>("Characters/Gunner/MG/ArtLibrary");
            if(lib&&lib.icons!=null&&lib.icons.Length==4){renderer.sprite=lib.icons[2];b.material=new Material(lib.material);b.material.SetTexture("_BaseMap",renderer.sprite.texture);renderer.sharedMaterial=b.material;b.artScale=GunnerRules.BarrelHeight/renderer.sprite.bounds.size.y;b.art.localScale=Vector3.one*b.artScale;}
            var shadow=new GameObject("Barrel soft ink contact",typeof(MeshFilter),typeof(MeshRenderer));shadow.transform.SetParent(root.transform,false);shadow.transform.localPosition=Vector3.up*.018f;shadow.transform.localScale=new Vector3(1.4f,1,.75f);b.shadowMesh=new Mesh();b.shadowMesh.vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(.5f,0,-.5f),new Vector3(.5f,0,.5f),new Vector3(-.5f,0,.5f)};b.shadowMesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};b.shadowMesh.triangles=new[]{0,2,1,0,3,2};b.shadowMesh.RecalculateBounds();shadow.GetComponent<MeshFilter>().sharedMesh=b.shadowMesh;b.footprint=shadow.GetComponent<MeshRenderer>();b.footprint.sharedMaterial=Resources.Load<Material>("Gameplay/PaperGroundShadow");b.footprint.sortingOrder=-30000;var properties=new MaterialPropertyBlock();properties.SetFloat("_Opacity",.58f);properties.SetFloat("_ContactStrength",1);b.footprint.SetPropertyBlock(properties);b.footprint.gameObject.SetActive(!thrown);b.PositionArt();return b;
        }
        public void Ignite(int depth,bool linked,GunnerChain context=null)
        {
            if(Exploded||Ignited||!Landed||armed>0)return;Ignited=true;this.depth=depth;this.chain=context??new GunnerChain(origin);delay=linked?(Owner.Book.Has(SpecialCard.GunBarrel)?.06f:.12f):.03f;
        }
        private void PositionArt(){if(!art)return;var rotation=Camera.main?Camera.main.transform.rotation:Quaternion.identity;art.rotation=rotation;art.position=transform.position+rotation*Vector3.up*(GunnerRules.BarrelHeight*.5f)+Vector3.up*.018f;}
        private void Update()
        {
            if(Time.deltaTime<=0||PlayerProgression.ChoiceOpen)return;if(!Owner||Owner.Actor.Model.Tags.Has("State.Dead")){Destroy(gameObject);return;}life+=Time.deltaTime;armed-=Time.deltaTime;
            if(!Landed)
            {
                if(life<flight)transform.position=Vector3.Lerp(start,landing,life/flight)+Vector3.up*Mathf.Sin(life/flight*Mathf.PI)*1.8f;
                else{if(!FindClearPoint(Owner,landing,start,8,out landing)){Owner.RefundBarrel();Destroy(gameObject);return;}transform.position=landing;Landed=true;Body.enabled=true;footprint.gameObject.SetActive(true);}
            }
            PositionArt();
            if(Ignited){delay-=Time.deltaTime;art.localScale=Vector3.one*artScale*(1+.045f*Mathf.Sin(Time.time*32));if(delay<=0){Exploded=true;Body.enabled=false;float rank=Owner.Book.Rank(WarriorCard.BarrelPowder);float power=GunnerRules.BarrelDamage*Owner.Attack*(1+.2f*rank)*(Owner.Book.Has(SpecialCard.DelayedFuse)?1+Mathf.Min(.45f,life*.15f):1)*powerScale;Owner.Explode(landing,power,GunnerRules.BarrelRadius*(1+.1f*rank)*radiusScale,depth,false,chain);Destroy(gameObject);}}
            if(life>=20&&!Ignited)Destroy(gameObject);
        }
        private void OnDestroy(){if(material)Destroy(material);if(shadowMesh)Destroy(shadowMesh);}
    }
}
