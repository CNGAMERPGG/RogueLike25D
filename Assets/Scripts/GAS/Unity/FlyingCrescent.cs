using System.Collections.Generic;
using UnityEngine;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(-66)]
    public sealed class FlyingCrescent:MonoBehaviour
    {
        private WarriorCombatController combat;private AbilitySystemComponent owner;private ArcSlashEffect visual;private Vector3 aim;private float reach,damage,age;
        private readonly Dictionary<AbilitySystemComponent,float> nextHit=new Dictionary<AbilitySystemComponent,float>();public float Age=>age;
        public static FlyingCrescent Spawn(WarriorCombatController combat,AbilitySystemComponent owner,Vector3 point,Vector3 aim,float reach,float damage)
        {
            var item=new GameObject("Flying blood crescent").AddComponent<FlyingCrescent>();item.transform.position=point;item.combat=combat;item.owner=owner;item.aim=aim;item.reach=reach;item.damage=damage;item.visual=ArcSlashEffect.Spawn(owner,aim,reach,140,2.4f,0,point);item.visual.PersistentFlight=true;item.visual.SetCharged(true,1);return item;
        }
        private void Update()
        {
            if(!owner||owner.Model==null||owner.Model.Tags.Has("State.Dead")||!visual){Destroy(gameObject);return;}if(PlayerProgression.ChoiceOpen||Time.deltaTime<=0)return;
            float step=6*Time.deltaTime;bool blocked=false;foreach(var hit in Physics.RaycastAll(transform.position+Vector3.up,aim,step+.15f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(hit.collider&&!hit.collider.GetComponentInParent<AbilitySystemComponent>()){blocked=true;step=Mathf.Min(step,Mathf.Max(0,hit.distance-.15f));}
            transform.position+=aim*step;visual.MoveOrigin(transform.position);combat.FlightHit(transform.position,aim,reach,damage,nextHit);age+=Time.deltaTime;if(blocked||age>=2.4f)Destroy(gameObject);
        }
        private void OnDestroy(){if(visual)Destroy(visual.gameObject);}
    }
}