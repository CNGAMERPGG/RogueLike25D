using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [RequireComponent(typeof(AbilitySystemComponent))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class PlayerProgression:MonoBehaviour
    {
        public ExperienceProgression State{get;private set;}
        public static PlayerProgression ModalOwner{get;private set;}
        public static bool ChoiceOpen=>ModalOwner&&ModalOwner.State!=null&&ModalOwner.State.PendingChoices>0;
        private AbilitySystemComponent actor;
        private bool ownsPause;
        private float priorTimeScale=1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetModal(){if(ModalOwner)ModalOwner.ReleasePause();ModalOwner=null;}
        private void Awake(){actor=GetComponent<AbilitySystemComponent>();EnsureState();}
        public void EnsureState()
        {
            if(!actor)actor=GetComponent<AbilitySystemComponent>();
            if(State!=null||actor.Model==null)return;
            var attributes=actor.Model.Attributes;
            if(!attributes.Contains("Level"))attributes.Define("Level",1,1,100);
            if(!attributes.Contains("DamageMultiplier"))attributes.Define("DamageMultiplier",1,1,100);
            if(!attributes.Contains("AttackRangeMultiplier"))attributes.Define("AttackRangeMultiplier",1,1,100);
            if(!attributes.Contains("AttackRateMultiplier"))attributes.Define("AttackRateMultiplier",1,1,100);
            State=new ExperienceProgression(Mathf.Clamp(Mathf.RoundToInt(attributes.Get("Level")),1,100));
            State.Changed+=Sync;Sync();
        }
        private void Sync()
        {
            if(actor.Model==null||State==null)return;
            var attributes=actor.Model.Attributes;
            attributes.SetBase("Level",State.Level);
            attributes.SetBase("DamageMultiplier",State.DamageMultiplier);
            attributes.SetBase("AttackRangeMultiplier",State.RangeMultiplier);
            attributes.SetBase("AttackRateMultiplier",State.RateMultiplier);
            if(State.PendingChoices>0&&isActiveAndEnabled)
            {
                if(!ownsPause){priorTimeScale=Time.timeScale;ownsPause=true;Time.timeScale=0;ModalOwner=this;}
            }
            else ReleasePause();
        }
        private void ReleasePause()
        {if(ownsPause){Time.timeScale=priorTimeScale;ownsPause=false;}if(ModalOwner==this)ModalOwner=null;}
        private void OnDisable(){ReleasePause();}
        private void OnEnable(){if(State!=null)Sync();}
        private void OnDestroy(){if(State!=null)State.Changed-=Sync;ReleasePause();}
        public bool AddExperience(int value)
        {
            EnsureState();
            if(State==null||actor.Model.Tags.Has("State.Dead"))return false;
            State.AddExperience(value);return true;
        }
        public bool CanChoose(UpgradeKind kind)
        {
            EnsureState();if(State==null||State.PendingChoices==0)return false;
            if(kind==UpgradeKind.Damage)return true;
            var sword=GetComponent<SwordCombat>();var arc=GetComponent<ArcSlashCombat>();
            if(kind==UpgradeKind.Range)return (sword&&sword.Stats.Reach<sword.maximumUpgradedReach-0.001f)||(arc&&arc.Stats.Reach<arc.maximumReach-0.001f);
            if(kind==UpgradeKind.AttackSpeed)return (sword&&sword.Stats.Interval>sword.minimumInterval+0.0001f)||(arc&&arc.Stats.Cooldown>arc.minimumCooldown+0.0001f);
            return false;
        }
        public bool Choose(UpgradeKind kind){if(!CanChoose(kind))return false;return State.Choose(kind);}
        public void SetDebugLevel(int level)
        {
            EnsureState();ReleasePause();if(State!=null)State.Changed-=Sync;
            State=new ExperienceProgression(Mathf.Clamp(level,1,100));State.Changed+=Sync;Sync();
        }
        public float SwordDamage
        {
            get{var basic=actor.abilities[0];return (basic.power+actor.Model.Attributes.Get("Attack")*basic.attackCoefficient)*actor.Model.Attributes.Get("DamageMultiplier");}
        }
        public float NextArcValue(UpgradeKind kind)
        {
            var arc=GetComponent<ArcSlashCombat>();if(!arc)return 0;
            if(kind==UpgradeKind.Damage)return arc.Damage*(State.DamageMultiplier+0.2f)/State.DamageMultiplier;
            if(kind==UpgradeKind.Range)return Mathf.Min(arc.maximumReach,arc.Stats.Reach*(State.RangeMultiplier+0.15f)/State.RangeMultiplier);
            return Mathf.Max(arc.minimumCooldown,arc.Stats.Cooldown*State.RateMultiplier/(State.RateMultiplier+0.15f));
        }
        public float NextValue(UpgradeKind kind)
        {
            var sword=GetComponent<SwordCombat>();
            if(kind==UpgradeKind.Damage)return SwordDamage*(State.DamageMultiplier+0.2f)/State.DamageMultiplier;
            var stats=sword.Stats;
            if(kind==UpgradeKind.Range)return Mathf.Min(sword.maximumUpgradedReach,stats.Reach*(State.RangeMultiplier+0.15f)/State.RangeMultiplier);
            return Mathf.Max(sword.minimumInterval,stats.Interval*State.RateMultiplier/(State.RateMultiplier+0.15f));
        }
    }
}
