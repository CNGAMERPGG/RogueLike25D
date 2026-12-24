using System;
using UnityEngine;
using RogueLike25D.GAS.Core;

namespace RogueLike25D.GAS
{
    [RequireComponent(typeof(AbilitySystemComponent))]
    public sealed class SwordCombat : MonoBehaviour
    {
        [Header("Sword progression")]
        [Min(0.1f)] public float baseReach=2.1f;
        [Min(0)] public float reachPerLevel=0.16f;
        [Min(0.05f)] public float baseInterval=0.55f;
        [Min(0)] public float speedPerLevel=0.1f;
        [Min(0.05f)] public float minimumInterval=0.12f;
        [Min(0.1f)] public float maximumReach=8f;
        [Min(8)] public float maximumUpgradedReach=12f;
        [Header("Iaido straight cut")]
        [Min(0.02f)] public float strikeHalfWidth=0.2f;
        [Min(0.02f)] public float glowHalfWidth=0.14f;
        [Min(0)] public float slashHeight=1.05f;
        [Range(0.05f,0.5f)] public float maximumVisualDuration=0.14f;
        public int SwingCount {get; private set;}
        public Vector3 LastAim {get; private set;}=Vector3.forward;
        public float LastStartedAt {get; private set;}
        public event Action<SwordAttackStats,Vector3> SwingStarted;
        private AbilitySystemComponent actor;
        private void Awake(){actor=GetComponent<AbilitySystemComponent>();}
        private void EnsureLevel()
        {
            if(!actor)actor=GetComponent<AbilitySystemComponent>();
            if(actor.Model!=null&&!actor.Model.Attributes.Contains("Level")) actor.Model.Attributes.Define("Level",1,1,100);
        }
        public int Level {get {EnsureLevel();return actor.Model==null?1:Mathf.Clamp(Mathf.RoundToInt(actor.Model.Attributes.Get("Level")),1,100);}}
        public SwordAttackStats Stats
        {
            get
            {
                var stats=SwordAttackScaling.Evaluate(Level,baseReach,reachPerLevel,baseInterval,speedPerLevel,minimumInterval,maximumReach);
                if(actor.Model!=null)
                {
                    if(actor.Model.Attributes.Contains("AttackRangeMultiplier"))stats.Reach=Mathf.Min(maximumUpgradedReach,stats.Reach*actor.Model.Attributes.Get("AttackRangeMultiplier"));
                    if(actor.Model.Attributes.Contains("AttackRateMultiplier"))stats.Interval=Mathf.Max(minimumInterval,stats.Interval/actor.Model.Attributes.Get("AttackRateMultiplier"));
                }
                return stats;
            }
        }
        public void SetLevel(int level){EnsureLevel();var progression=GetComponent<PlayerProgression>();if(progression)progression.SetDebugLevel(level);else if(actor.Model!=null)actor.Model.Attributes.SetBase("Level",Mathf.Clamp(level,1,100));}
        public void Configure(GameplayAbilityDefinition definition)
        {
            definition.CooldownSeconds=Stats.Interval;
            definition.CastSeconds=0;
            definition.ActivationTags=Array.Empty<string>();
        }
        public void Swing(GameplayAbilityAsset ability,AbilityTargetData aim,float damage)
        {
            Vector3 direction=aim!=null?aim.direction:actor.LastMoveDirection;
            direction.y=0;if(direction.sqrMagnitude<0.0001f)direction=Vector3.forward;
            LastAim=direction.normalized;LastStartedAt=Time.time;
            var stats=Stats;
            float duration=Mathf.Min(maximumVisualDuration,stats.Interval*0.8f);
            SwordSlashEffect.Spawn(actor,ability,LastAim,stats.Reach,strikeHalfWidth,slashHeight,glowHalfWidth,duration,damage);
            SwingCount++;
            var animator=GetComponentInChildren<SootPaperAnimator>();
            if(animator&&!animator.IsMoving){SootPaperAnimator.ResolveFacing(new Vector2(LastAim.x,LastAim.z),out int facing,out bool mirror);animator.SetDirection(facing,mirror);}
            SwingStarted?.Invoke(stats,LastAim);
        }
        private void OnValidate()
        {baseReach=Mathf.Max(0.1f,baseReach);maximumReach=Mathf.Max(baseReach,maximumReach);baseInterval=Mathf.Max(0.05f,baseInterval);minimumInterval=Mathf.Clamp(minimumInterval,0.05f,baseInterval);}
    }
}
