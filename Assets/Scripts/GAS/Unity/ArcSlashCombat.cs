using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [RequireComponent(typeof(AbilitySystemComponent))]
    public sealed class ArcSlashCombat:MonoBehaviour
    {
        public float baseReach=3.2f,baseCooldown=6,maximumReach=15,minimumCooldown=0.8f;
        public float angle=140,duration=0.28f;
        public int CastCount{get;private set;}
        public Vector3 LastDirection{get;private set;}
        public float LastDamage{get;private set;}
        private AbilitySystemComponent actor;
        private void Awake(){actor=GetComponent<AbilitySystemComponent>();}
        public ArcSlashStats Stats
        {
            get
            {
                if(!actor)actor=GetComponent<AbilitySystemComponent>();
                var attributes=actor.Model.Attributes;
                int level=attributes.Contains("Level")?Mathf.RoundToInt(attributes.Get("Level")):1;
                float range=attributes.Contains("AttackRangeMultiplier")?attributes.Get("AttackRangeMultiplier"):1;
                float rate=attributes.Contains("AttackRateMultiplier")?attributes.Get("AttackRateMultiplier"):1;
                return ArcSlashRules.Evaluate(level,range,rate,baseReach,baseCooldown,maximumReach,minimumCooldown);
            }
        }
        public void Configure(GameplayAbilityDefinition definition){definition.CooldownSeconds=Stats.Cooldown;}
        public Vector3 Facing
        {
            get
            {
                var paper=GetComponentInChildren<SootPaperAnimator>();
                if(!paper){var direction=actor.LastMoveDirection;direction.y=0;return direction.sqrMagnitude>0.001f?direction.normalized:Vector3.back;}
                Vector3 result=paper.FacingIndex==0?Vector3.back:paper.FacingIndex==1?new Vector3(1,0,-1):paper.FacingIndex==2?Vector3.right:paper.FacingIndex==3?new Vector3(1,0,1):Vector3.forward;
                if(paper.Mirrored)result.x=-result.x;return result.normalized;
            }
        }
        public void Release(GameplayAbilityAsset asset,float damage)
        {
            var stats=Stats;LastDirection=Facing;LastDamage=damage;CastCount++;
            ArcSlashEffect.Spawn(actor,LastDirection,stats.Reach,angle,duration,damage);
        }
        public float Damage
        {
            get
            {
                foreach(var asset in actor.abilities)if(asset&&asset.executionKind==AbilityExecutionKind.ArcSlash)
                    return (asset.power+actor.Model.Attributes.Get("Attack")*asset.attackCoefficient)*(actor.Model.Attributes.Contains("DamageMultiplier")?actor.Model.Attributes.Get("DamageMultiplier"):1);
                return 0;
            }
        }
    }
}
