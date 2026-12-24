using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed class GASProjectile:MonoBehaviour
    {
        private AbilitySystemComponent owner;
        private GameplayAbilityAsset definition;
        private AbilitySystem fallbackSource;
        private Vector3 direction;
        private float damage,remaining,attackSnapshot;
        private bool playerTeam;
        private Material material;
        public AbilitySystemComponent Owner=>owner;
        public string AbilityId=>definition?definition.abilityId:"";
        public Vector3 Direction=>direction;
        public float RemainingDistance=>remaining;
        public static GASProjectile Spawn(AbilitySystemComponent source,GameplayAbilityAsset ability,Vector3 direction,float damage)
        {
            direction.y=0;if(direction.sqrMagnitude<0.001f)direction=Vector3.forward;direction.Normalize();
            var item=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            item.name=source.isPlayer?"Ember Projectile":"Enemy Ember Bolt";
            item.transform.position=source.transform.position+Vector3.up*0.85f+direction*0.45f;
            item.transform.localScale=Vector3.one*0.26f;item.GetComponent<Collider>().enabled=false;
            var shot=item.AddComponent<GASProjectile>();shot.owner=source;shot.definition=ability;shot.direction=direction;
            shot.damage=damage;shot.remaining=ability.range;shot.playerTeam=source.isPlayer;
            shot.attackSnapshot=source.Model.Attributes.Get("Attack");
            shot.material=GASVisuals.Material(ability.cueColor);item.GetComponent<Renderer>().sharedMaterial=shot.material;
            var trail=item.AddComponent<TrailRenderer>();trail.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");
            trail.time=0.14f;trail.minVertexDistance=0.03f;trail.startWidth=0.13f;trail.endWidth=0.01f;
            trail.startColor=ability.cueColor;trail.endColor=new Color(ability.cueColor.r,ability.cueColor.g,ability.cueColor.b,0);
            trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return shot;
        }

        private bool Blocks(Collider collider)
        {
            if(!collider)return false;
            var target=collider.GetComponentInParent<AbilitySystemComponent>();
            if(!target)return true;
            return target!=owner&&target.isPlayer!=playerTeam&&target.Model!=null&&!target.Model.Tags.Has("State.Dead");
        }

        private AbilitySystem Source()
        {
            if(owner&&owner.Model!=null)return owner.Model;
            if(fallbackSource==null)
            {
                fallbackSource=new AbilitySystem("Lingering enemy projectile");
                fallbackSource.Attributes.Define("Attack",attackSnapshot);
            }
            return fallbackSource;
        }

        private void Update()
        {
            if(!definition){Destroy(gameObject);return;}
            if(PlayerProgression.ChoiceOpen||Time.deltaTime<=0)return;
            float distance=Mathf.Min(definition.projectileSpeed*Time.deltaTime,remaining);
            Collider closest=null;Vector3 point=transform.position;float nearest=float.PositiveInfinity;
            foreach(var collider in Physics.OverlapSphere(transform.position,0.12f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(Blocks(collider)){closest=collider;nearest=0;break;}
            foreach(var hit in Physics.SphereCastAll(transform.position,0.12f,direction,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(Blocks(hit.collider)&&hit.distance<nearest){closest=hit.collider;nearest=hit.distance;point=hit.point;}
            if(closest)
            {
                var target=closest.GetComponentInParent<AbilitySystemComponent>();
                if(target&&target.Model!=null)
                {
                    var source=Source();DamageExecution.Apply(source,target.Model,damage,"Damage.Fire");
                    if(definition.targetEffects!=null)foreach(var effect in definition.targetEffects)if(effect)target.Model.ApplyEffect(effect.Build(),source);
                }
                GASVisuals.Ring(point,definition.cueColor,0.45f);Destroy(gameObject);return;
            }
            transform.position+=direction*distance;remaining-=distance;
            if(remaining<=0)Destroy(gameObject);
        }
        private void OnDestroy(){if(material)Destroy(material);fallbackSource?.Dispose();}
    }
}
