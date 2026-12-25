using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(-65)]
    public sealed class ArcSlashEffect:MonoBehaviour
    {
        private const int Segments=56,Bands=9;
        private AbilitySystemComponent owner;
        private Vector3 direction,origin;
        private float reach,angle,duration,age;
        private Mesh mesh;
        private Material material;
        public void MoveDirection(Vector3 value){direction=value.normalized;Render(Mathf.Clamp01(age/duration));}public bool PersistentFlight;public void MoveOrigin(Vector3 point){origin=point;transform.position=point+Vector3.up*1.05f;}public bool Charged{get;private set;}private float charge;public int ProjectilesCut{get;private set;}
        public void SetCharged(bool charged,float fraction){Charged=charged;charge=fraction;if(Charged)ProjectilesCut+=GASProjectile.CutInSector(owner,origin,direction,reach,angle);Render(Mathf.Clamp01(age/duration));}
        private readonly Vector3[] vertices=new Vector3[(Segments+1)*Bands];
        private readonly Color[] colors=new Color[(Segments+1)*Bands];
        private readonly Vector2[] uv=new Vector2[(Segments+1)*Bands];
        private static readonly float[] Radial={0,.035f,.22f,.245f,.76f,.785f,.93f,.965f,1};
        public static ArcSlashEffect Spawn(AbilitySystemComponent owner,Vector3 direction,float reach,float angle,float duration,float damage,Vector3? originOverride=null)
        {
            var item=new GameObject("Crescent Slash",typeof(MeshFilter),typeof(MeshRenderer));
            var slash=item.AddComponent<ArcSlashEffect>();slash.owner=owner;slash.direction=direction;slash.reach=reach;slash.angle=angle;slash.duration=duration;slash.origin=originOverride??owner.transform.position;
            item.transform.position=slash.origin+Vector3.up*1.05f;
            slash.mesh=new Mesh{name="High damage crescent"};slash.mesh.MarkDynamic();
            var indices=new int[Segments*(Bands-1)*6];int k=0;
            for(int i=0;i<Segments;i++)for(int b=0;b<Bands-1;b++){int a=i*Bands+b,c=(i+1)*Bands+b;indices[k++]=a;indices[k++]=c;indices[k++]=a+1;indices[k++]=a+1;indices[k++]=c;indices[k++]=c+1;}
            slash.mesh.vertices=slash.vertices;slash.mesh.triangles=indices;item.GetComponent<MeshFilter>().sharedMesh=slash.mesh;
            slash.material=new Material(Resources.Load<Material>("Gameplay/InkDryBrush"));item.GetComponent<MeshRenderer>().sharedMaterial=slash.material;
            item.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;item.GetComponent<MeshRenderer>().receiveShadows=false;
            slash.Render(0);if(damage>0)slash.Hit(damage);return slash;
        }
        private void Hit(float damage)
        {
            Vector3 side=Vector3.Cross(Vector3.up,direction);
            foreach(var victim in AbilitySystemComponent.Actors.ToArray())
            {
                if(!victim||victim==owner||victim.isPlayer==owner.isPlayer||victim.Model==null||victim.Model.Tags.Has("State.Dead"))continue;
                var delta=victim.transform.position-origin;delta.y=0;
                var controller=victim.GetComponent<CharacterController>();float radius=controller?controller.radius*Mathf.Max(victim.transform.lossyScale.x,victim.transform.lossyScale.z):0.28f;
                if(!ArcSlashRules.InSector(Vector3.Dot(delta,direction),Vector3.Dot(delta,side),radius,reach,angle))continue;
                bool blocked=false;
                foreach(var hit in Physics.RaycastAll(origin+Vector3.up*1.05f,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    if(hit.collider&&!hit.collider.GetComponentInParent<AbilitySystemComponent>()){blocked=true;break;}
                if(!blocked)DamageExecution.Apply(owner.Model,victim.Model,damage,"Damage.Physical.ArcSlash");
            }
        }
        private void Update()
        {
            if(!owner||owner.Model==null||owner.Model.Tags.Has("State.Dead")||(!PersistentFlight&&owner.Model.Tags.Has("State.Stunned"))){Destroy(gameObject);return;}
            if(PlayerProgression.ChoiceOpen||Time.deltaTime<=0)return;if(Charged&&(PersistentFlight||age<duration*.85f))ProjectilesCut+=GASProjectile.CutInSector(owner,origin,direction,reach,angle);
            age+=Time.deltaTime;Render(Mathf.Clamp01(age/duration));if(age>=duration)Destroy(gameObject);
        }
        private void Render(float t)
        {
            float opacity=Mathf.Pow(Mathf.Max(0,1-t),1.25f);
            float scale=0.88f+0.12f*Mathf.Clamp01(t/0.18f);
            for(int i=0;i<=Segments;i++)
            {
                float u=(float)i/Segments;
                Vector3 radial=Quaternion.AngleAxis((u-0.5f)*angle,Vector3.up)*direction;
                float taper=Mathf.Pow(Mathf.Max(0,Mathf.Sin(u*Mathf.PI)),0.6f);
                float width=reach*(Charged?.25f:.19f)*taper*(.94f+.06f*Mathf.Sin(u*23));
                for(int b=0;b<Bands;b++)
                {
                    int index=i*Bands+b;vertices[index]=radial*(reach-width+width*Radial[b])*scale;
                    uv[index]=new Vector2(u,Radial[b]);Color color=Color.white;
                    color.a=opacity*taper;colors[index]=color;
                }
            }
            mesh.vertices=vertices;mesh.colors=colors;mesh.uv=uv;mesh.RecalculateBounds();
        }
        private void OnDestroy(){if(mesh)Destroy(mesh);if(material)Destroy(material);}
    }
}
