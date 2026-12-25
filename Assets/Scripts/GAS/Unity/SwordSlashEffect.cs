using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    // A fixed, instantaneous iaido flash. Fading light never deals additional damage.
    public sealed class SwordSlashEffect : MonoBehaviour
    {
        private const int Segments=24,Bands=7;
        private AbilitySystemComponent owner;
        private GameplayAbilityAsset ability;
        private Vector3 aim,origin;
        private float reach,halfWidth,glowWidth,duration,damage,age;
        private Mesh mesh;
        private Material material;
        private EffectHandle state;
        private readonly Vector3[] vertices=new Vector3[(Segments+1)*Bands];
        private readonly Color[] colors=new Color[(Segments+1)*Bands];
        private readonly Vector2[] uv=new Vector2[(Segments+1)*Bands];
        private static readonly float[] Across={-1f,-0.55f,-0.12f,0,0.12f,0.55f,1f};
        public float Reach=>reach;
        public float NormalizedAge=>Mathf.Clamp01(age/duration);
        public static SwordSlashEffect Spawn(AbilitySystemComponent owner,GameplayAbilityAsset ability,Vector3 direction,
            float reach,float halfWidth,float height,float glowWidth,float duration,float damage,Vector3? originOverride=null)
        {
            var item=new GameObject("Iaido Straight Slash",typeof(MeshFilter),typeof(MeshRenderer));
            var slash=item.AddComponent<SwordSlashEffect>();
            slash.owner=owner;slash.ability=ability;slash.aim=direction;slash.origin=originOverride??owner.transform.position;
            slash.reach=reach;slash.halfWidth=halfWidth;slash.glowWidth=glowWidth;slash.duration=duration;slash.damage=damage;
            item.transform.position=slash.origin+Vector3.up*height;
            slash.reach=slash.UnblockedReach(item.transform.position,reach);
            slash.mesh=new Mesh{name="Iaido straight light streak"};slash.mesh.MarkDynamic();
            var triangles=new int[Segments*(Bands-1)*6];int k=0;
            for(int i=0;i<Segments;i++)for(int band=0;band<Bands-1;band++)
            {int a=i*Bands+band,b=(i+1)*Bands+band;triangles[k++]=a;triangles[k++]=b;triangles[k++]=a+1;triangles[k++]=a+1;triangles[k++]=b;triangles[k++]=b+1;}
            slash.mesh.vertices=slash.vertices;slash.mesh.triangles=triangles;item.GetComponent<MeshFilter>().sharedMesh=slash.mesh;
            var template=Resources.Load<Material>("Gameplay/InkDryBrush");
            var shader=template?template.shader:Shader.Find("RogueLike25D/InkDryBrush");
            if(!shader){Debug.LogError("SwordSlash shader missing.");Destroy(item);return slash;}
            slash.material=template?new Material(template):new Material(shader);item.GetComponent<MeshRenderer>().sharedMaterial=slash.material;
            item.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            item.GetComponent<MeshRenderer>().receiveShadows=false;
            if(!originOverride.HasValue)slash.state=owner.Model.ApplyEffect(new GameplayEffectDefinition{Id="Effect.SwordSwing",Duration=EffectDuration.Timed,
                DurationSeconds=duration,GrantedTags=new[]{"State.Attacking"}},owner.Model);
            slash.RenderShape(0);
            if(damage>0)slash.ResolveHits();
            return slash;
        }
        private float UnblockedReach(Vector3 from,float requested)
        {
            float clear=requested;
            foreach(var hit in Physics.RaycastAll(from,aim,requested,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                if(!hit.collider||!hit.collider.enabled||hit.collider.GetComponentInParent<AbilitySystemComponent>())continue;
                clear=Mathf.Min(clear,Mathf.Max(0,hit.distance-0.02f));
            }
            return clear;
        }
        private void ResolveHits()
        {
            foreach(var target in AbilitySystemComponent.Actors.ToArray())
            {
                if(!target||target==owner||target.isPlayer==owner.isPlayer||target.Model==null||target.Model.Tags.Has("State.Dead"))continue;
                Vector3 delta=target.transform.position-origin;delta.y=0;
                float forward=Vector3.Dot(delta,aim),side=Vector3.Dot(delta,Vector3.Cross(Vector3.up,aim));
                float radius=0.28f;
                var capsule=target.GetComponent<CharacterController>();if(capsule)radius=capsule.radius*Mathf.Max(target.transform.lossyScale.x,target.transform.lossyScale.z);
                if(!SwordAttackGeometry.Intersects(forward,side,radius,reach,halfWidth))continue;
                DamageExecution.Apply(owner.Model,target.Model,damage,"Damage.Physical.Sword");
                if(ability.targetEffects!=null)foreach(var effect in ability.targetEffects)if(effect)target.Model.ApplyEffect(effect.Build(),owner.Model);
            }
        }
        private void Update()
        {
            if(!owner||owner.Model==null||owner.Model.Tags.Has("State.Dead")||owner.Model.Tags.Has("State.Stunned")||owner.Model.Tags.Has("State.Dashing"))
            {Destroy(gameObject);return;}
            age+=Time.deltaTime;RenderShape(Mathf.Clamp01(age/duration));
            if(age>=duration)Destroy(gameObject);
        }
        private void RenderShape(float t)
        {
            Vector3 side=Vector3.Cross(Vector3.up,aim);
            float opacity=Mathf.Pow(Mathf.Max(0,1-t),1.35f);
            float start=Mathf.Min(0.18f,reach);
            for(int i=0;i<=Segments;i++)
            {
                float u=(float)i/Segments;
                float taper=Mathf.Pow(Mathf.Max(0,Mathf.Sin(u*Mathf.PI)),0.65f);
                Vector3 center=aim*Mathf.Lerp(start,reach,u);
                for(int band=0;band<Bands;band++)
                {
                    int index=i*Bands+band;
                    vertices[index]=center+side*(Across[band]*glowWidth*taper*(.92f+.08f*Mathf.Sin(u*19))*(1+.12f*t));
                    uv[index]=new Vector2(u,(Across[band]+1)*.5f);Color color=Color.white;
                    color.a=opacity;
                    colors[index]=color;
                }
            }
            mesh.vertices=vertices;mesh.colors=colors;mesh.uv=uv;mesh.RecalculateBounds();
        }
        private void OnDestroy()
        {if(owner&&owner.Model!=null)owner.Model.RemoveEffect(state);if(mesh)Destroy(mesh);if(material)Destroy(material);}
    }
}
