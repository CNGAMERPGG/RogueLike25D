using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class GASProjectile:MonoBehaviour
    {
        public const int MaximumHostile=160;
        private static readonly List<GASProjectile> active=new List<GASProjectile>();
        private static int feedbackFrame,feedbackCount;
        public static IReadOnlyList<GASProjectile> Active=>active;
        public static int HostileCount{get{int n=0;foreach(var shot in active)if(shot&&!shot.playerTeam&&!shot.Disarmed)n++;return n;}}
        private AbilitySystemComponent owner;private AbilitySystem fallbackSource;private Vector3 direction;
        private float damage,remaining,attackSnapshot,speed;private bool playerTeam,initialized;private string abilityId;private Color color;private GameplayEffectAsset[] targetEffects;
        private Material material;
        public AbilitySystemComponent Owner=>owner;public string AbilityId=>abilityId;
        public Vector3 Direction=>direction;public float RemainingDistance=>remaining;public bool PlayerTeam=>playerTeam;public bool Disarmed{get;private set;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void ResetRegistry(){active.Clear();feedbackFrame=-1;feedbackCount=0;}
        private void OnEnable(){if(!active.Contains(this))active.Add(this);}
        private void OnDisable(){active.Remove(this);}
        public static GASProjectile Spawn(AbilitySystemComponent source,GameplayAbilityAsset ability,Vector3 direction,float damage)
        {
            if(!source||source.Model==null||!ability||(!source.isPlayer&&HostileCount>=MaximumHostile))return null;
            direction.y=0;if(direction.sqrMagnitude<.001f)direction=Vector3.forward;direction.Normalize();
            var item=GameObject.CreatePrimitive(PrimitiveType.Sphere);item.name=source.isPlayer?"Ember Projectile":"Enemy Ember Bolt";
            item.transform.position=source.transform.position+Vector3.up*.85f+direction*.45f;item.transform.localScale=Vector3.one*.26f;item.GetComponent<Collider>().enabled=false;
            var shot=item.AddComponent<GASProjectile>();shot.owner=source;shot.direction=direction;shot.damage=damage;shot.remaining=ability.range;shot.speed=ability.projectileSpeed;
            shot.abilityId=ability.abilityId;shot.color=ability.cueColor;shot.targetEffects=ability.targetEffects;shot.playerTeam=source.isPlayer;shot.attackSnapshot=source.Model.Attributes.Get("Attack");shot.initialized=true;
            shot.material=GASVisuals.Material(ability.cueColor);item.GetComponent<Renderer>().sharedMaterial=shot.material;
            var trail=item.AddComponent<TrailRenderer>();trail.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");trail.time=.14f;trail.minVertexDistance=.03f;trail.startWidth=.13f;trail.endWidth=.01f;
            trail.startColor=ability.cueColor;trail.endColor=new Color(ability.cueColor.r,ability.cueColor.g,ability.cueColor.b,0);trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return shot;
        }
        public static int CutInSector(AbilitySystemComponent source,Vector3 origin,Vector3 aim,float reach,float angle)
        {
            if(!source||source.Model==null||PlayerProgression.ChoiceOpen||Time.deltaTime<=0)return 0;
            if(feedbackFrame!=Time.frameCount){feedbackFrame=Time.frameCount;feedbackCount=0;}int count=0;var side=Vector3.Cross(Vector3.up,aim);
            for(int i=active.Count-1;i>=0;i--)
            {
                var shot=active[i];if(!shot||shot.Disarmed||shot.playerTeam==source.isPlayer)continue;var delta=shot.transform.position-origin;
                if(Mathf.Abs(delta.y)>3||!ArcSlashRules.InSector(Vector3.Dot(delta,aim),Vector3.Dot(delta,side),.13f,reach,angle))continue;
                Vector3 from=origin+Vector3.up*1.05f;bool blocked=false;
                foreach(var wall in Physics.RaycastAll(from,(shot.transform.position-from).normalized,Vector3.Distance(from,shot.transform.position),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(wall.collider&&!wall.collider.GetComponentInParent<AbilitySystemComponent>()){blocked=true;break;}
                if(blocked)continue;if(feedbackCount<8){ProjectileCutBurst.Spawn(shot.transform.position);feedbackCount++;}shot.Disarmed=true;shot.gameObject.SetActive(false);Destroy(shot.gameObject);count++;
            }
            return count;
        }
        private bool Blocks(Collider collider){if(!collider)return false;var target=collider.GetComponentInParent<AbilitySystemComponent>();if(!target)return true;return target!=owner&&target.isPlayer!=playerTeam&&target.Model!=null&&!target.Model.Tags.Has("State.Dead");}
        private AbilitySystem Source(){if(owner&&owner.Model!=null)return owner.Model;if(fallbackSource==null){fallbackSource=new AbilitySystem("Lingering enemy projectile");fallbackSource.Attributes.Define("Attack",attackSnapshot);}return fallbackSource;}
        private void Update()
        {
            if(!initialized||Disarmed){Destroy(gameObject);return;}if(PlayerProgression.ChoiceOpen||Time.deltaTime<=0)return;
            float distance=Mathf.Min(speed*Time.deltaTime,remaining);Collider closest=null;Vector3 point=transform.position;float nearest=float.PositiveInfinity;
            foreach(var collider in Physics.OverlapSphere(transform.position,.12f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(Blocks(collider)){closest=collider;nearest=0;break;}
            foreach(var hit in Physics.SphereCastAll(transform.position,.12f,direction,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(Blocks(hit.collider)&&hit.distance<nearest){closest=hit.collider;nearest=hit.distance;point=hit.point;}
            if(closest){var target=closest.GetComponentInParent<AbilitySystemComponent>();if(target&&target.Model!=null){var source=Source();DamageExecution.Apply(source,target.Model,damage,"Damage.Fire");if(targetEffects!=null)foreach(var effect in targetEffects)if(effect)target.Model.ApplyEffect(effect.Build(),source);}GASVisuals.Ring(point,color,.45f);Destroy(gameObject);return;}
            transform.position+=direction*distance;remaining-=distance;if(remaining<=0)Destroy(gameObject);
        }
        private void OnDestroy(){active.Remove(this);if(material)Destroy(material);fallbackSource?.Dispose();}
    }
}