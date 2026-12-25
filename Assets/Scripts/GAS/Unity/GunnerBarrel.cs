using UnityEngine;using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed class GunnerBarrel:MonoBehaviour
    {
        public GunnerCombat Owner{get;private set;}public bool Exploded{get;private set;}public bool Ignited{get;private set;}public float Born{get;private set;}
        private float life,armed,delay,artScale=1;private int depth;private Vector3 landing,start;private float flight;private Transform art;private Mesh mesh;private Material material;
        public static GunnerBarrel Spawn(GunnerCombat owner,Vector3 point,bool thrown)
        {
            var root=new GameObject("Friendly gunpowder barrel");root.transform.position=thrown?owner.transform.position:point;var b=root.AddComponent<GunnerBarrel>();b.Owner=owner;b.Born=Time.time;b.landing=point;b.start=root.transform.position;b.flight=thrown?.5f:0;b.armed=b.flight+.35f;
            var col=root.AddComponent<SphereCollider>();col.isTrigger=true;col.radius=.52f;col.center=Vector3.up*.6f;
            b.art=new GameObject("Paper barrel",typeof(MeshFilter),typeof(MeshRenderer)).transform;b.art.SetParent(root.transform,false);b.art.localPosition=Vector3.up*.48f;
            b.mesh=new Mesh();b.mesh.vertices=new[]{new Vector3(-.29f,-.42f,0),new Vector3(.29f,-.42f,0),new Vector3(.4f,0,0),new Vector3(.29f,.42f,0),new Vector3(-.29f,.42f,0),new Vector3(-.4f,0,0)};b.mesh.triangles=new[]{0,1,2,0,2,3,0,3,4,0,4,5};b.mesh.RecalculateBounds();b.art.GetComponent<MeshFilter>().sharedMesh=b.mesh;b.material=new Material(Resources.Load<Material>("Gameplay/SwordSlash"));b.material.color=new Color(.42f,.28f,.17f);b.art.GetComponent<MeshRenderer>().sharedMaterial=b.material;
            for(int j=0;j<3;j++){var line=InkCombatStyle.Line(b.art,"Iron hoop",InkCombatStyle.Ink,.08f,j==2?7:2);line.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");line.useWorldSpace=false;if(j<2){float y=j==0?-.24f:.24f;line.SetPosition(0,new Vector3(-.35f,y,-.02f));line.SetPosition(1,new Vector3(.35f,y,-.02f));}else for(int i=0;i<7;i++)line.SetPosition(i,b.mesh.vertices[i%6]+Vector3.back*.025f);}
            var library=Resources.Load<GunnerArtLibrary>("Characters/Gunner/MG/ArtLibrary");if(library&&library.icons!=null&&library.icons.Length==4){var old=b.art;old.gameObject.SetActive(false);b.art=new GameObject("Ink powder barrel",typeof(SpriteRenderer)).transform;b.art.SetParent(root.transform,false);b.art.localPosition=Vector3.up*.5f;var renderer=b.art.GetComponent<SpriteRenderer>();renderer.sprite=library.icons[2];Destroy(b.material);b.material=new Material(library.material);b.material.SetTexture("_BaseMap",renderer.sprite.texture);renderer.sharedMaterial=b.material;b.artScale=1/renderer.sprite.bounds.size.y;b.art.localScale=Vector3.one*b.artScale;}
            return b;
        }
        public void Ignite(int depth,bool chain)
        {
            if(Exploded||Ignited||armed>0)return;Ignited=true;this.depth=depth;delay=chain?(Owner.Book.Has(SpecialCard.GunBarrel)?.06f:.12f):Owner.Book.Has(SpecialCard.DelayedFuse)?.6f:.03f;
        }
        private void Update()
        {
            if(Time.deltaTime<=0||PlayerProgression.ChoiceOpen)return;if(!Owner||Owner.Actor.Model.Tags.Has("State.Dead")){Destroy(gameObject);return;}life+=Time.deltaTime;armed-=Time.deltaTime;
            if(flight>0&&life<flight){transform.position=Vector3.Lerp(start,landing,life/flight)+Vector3.up*Mathf.Sin(life/flight*Mathf.PI)*1.8f;}else transform.position=landing;
            if(Camera.main)art.rotation=Camera.main.transform.rotation;
            if(Ignited){delay-=Time.deltaTime;art.localScale=Vector3.one*artScale*(1+.06f*Mathf.Sin(Time.time*40));if(delay<=0){Exploded=true;float rank=Owner.Book.Rank(WarriorCard.BarrelPowder);float power=4*Owner.Attack*(1+.2f*rank)*(Owner.Book.Has(SpecialCard.DelayedFuse)?1.8f:1)*(Owner.Book.Has(SpecialCard.GunBarrel)?1+Mathf.Min(.6f,.15f*depth):1);Owner.Explode(landing,power,2.8f*(1+.1f*rank),depth);Destroy(gameObject);}}
            if(life>=20&&!Ignited)Destroy(gameObject);
        }
        private void OnDestroy(){if(mesh)Destroy(mesh);if(material)Destroy(material);}
    }
}
