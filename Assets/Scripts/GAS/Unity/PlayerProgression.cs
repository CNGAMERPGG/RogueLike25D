using System;
using UnityEngine;using System.Collections.Generic;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [RequireComponent(typeof(AbilitySystemComponent))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class PlayerProgression:MonoBehaviour
    {
        public ExperienceProgression State{get;private set;}
        public WarriorLoadout Book{get;private set;}
        public WarriorCard[] Offers{get;private set;}=Array.Empty<WarriorCard>();
        public SpecialCard[] SpecialOffers{get;private set;}=Array.Empty<SpecialCard>();public bool EliteSelection=>elitePending>0;public int EliteRewardsGranted{get;private set;}public int ChoiceRevision{get;private set;}private int elitePending;private Vector3 originalScale;
        private readonly Dictionary<SpecialCard,EffectHandle> specialEffects=new Dictionary<SpecialCard,EffectHandle>();
        public bool HasPending=>State!=null&&(State.PendingChoices>0||elitePending>0);
        public static PlayerProgression ModalOwner{get;private set;}
        public static bool ChoiceOpen=>ModalOwner&&ModalOwner.HasPending;
        private AbilitySystemComponent actor;private EnemyWaveDirector lootClock;public ExperiencePacing LootPacing{get;}=new ExperiencePacing();private double LootTime{get{if(!lootClock)lootClock=FindAnyObjectByType<EnemyWaveDirector>();return lootClock?lootClock.Elapsed:0;}}
        private bool ownsPause,syncing;
        private float previousScale=1;
        private int offerSeed=Environment.TickCount;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetModal(){if(ModalOwner)ModalOwner.ReleasePause();ModalOwner=null;}
        private void Awake(){actor=GetComponent<AbilitySystemComponent>();EnsureState();}
        public void EnsureState()
        {
            if(!actor)actor=GetComponent<AbilitySystemComponent>();
            if(State!=null||actor.Model==null)return;
            var combat=GetComponent<WarriorCombatController>();if(combat)combat.EnsureAttributes();
            if(!actor.Model.Attributes.Contains("Level"))actor.Model.Attributes.Define("Level",1,1,100);
            originalScale=actor.transform.localScale;Book=new WarriorLoadout(CharacterSession.IsGunner);State=new ExperienceProgression(Mathf.Clamp(Mathf.RoundToInt(actor.Model.Attributes.Get("Level")),1,100));
            State.Changed+=Sync;Sync();
        }
        public void ApplyBuild()
        {
            if(actor.Model==null||Book==null)return;var a=actor.Model.Attributes;
            a.SetBase("Level",State.Level);
            a.SetBase("MoveSpeed",4*(1+0.08f*Book.Rank(WarriorCard.MoveSpeed)));
            a.SetBase("MaxHealth",120+25*Book.Rank(WarriorCard.MaxHealth));
            a.SetBase("Armor",8+6*Book.Rank(WarriorCard.Armor));
            a.SetBase("Attack",12+8*Book.Rank(WarriorCard.Attack));
            a.SetBase("HealthRegen",0.5f+1.5f*Book.Rank(WarriorCard.Regeneration));
            a.SetBase("Lifesteal",0.03f*Book.Rank(WarriorCard.Lifesteal));
            a.SetBase("CritChance",0.05f+0.07f*Book.Rank(WarriorCard.CritChance));
            a.SetBase("CritDamage",1.5f+0.25f*Book.Rank(WarriorCard.CritDamage));
            a.SetBase("CooldownReduction",0.06f*Book.Rank(WarriorCard.CooldownReduction));SyncSpecials();
        }
        private void Sync()
        {
            if(syncing||State==null||actor.Model==null)return;syncing=true;
            try
            {
                ApplyBuild();
                if(State.PendingChoices>0&&Book.Eligible().Count==0)State.ClearPending();
                if(HasPending&&isActiveAndEnabled)
                {
                    if(elitePending>0&&SpecialOffers.Length==0){SpecialOffers=Book.OfferSpecial(++offerSeed);ChoiceRevision++;if(SpecialOffers.Length==0)elitePending=0;}
                    if(elitePending==0&&Offers.Length==0&&State.PendingChoices>0){Offers=Book.Offer(++offerSeed);ChoiceRevision++;}
                    if(!HasPending){ReleasePause();return;}
                    if(!ownsPause){previousScale=Time.timeScale;ownsPause=true;Time.timeScale=0;ModalOwner=this;}
                }
                else{Offers=Array.Empty<WarriorCard>();SpecialOffers=Array.Empty<SpecialCard>();ReleasePause();}
            }
            finally{syncing=false;}
        }
        private void SyncSpecials()
        {
            foreach(var pair in new List<KeyValuePair<SpecialCard,EffectHandle>>(specialEffects))if(!Book.Has(pair.Key)){actor.Model.RemoveEffect(pair.Value);specialEffects.Remove(pair.Key);}
            foreach(var id in Book.Specials)if(!specialEffects.ContainsKey(id))specialEffects[id]=actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Special."+id,Duration=EffectDuration.Infinite,GrantedTags=new[]{"Special.Permanent."+id},Modifiers=SpecialCards.Modifiers(id)},actor.Model);
            actor.transform.localScale=originalScale*(Book.Has(SpecialCard.Goliath)?1.5f:1);var combat=actor.GetComponent<WarriorCombatController>();if(combat)combat.RefreshSpecialAbilities();if(!actor.GetComponent<SpecialCombatPassives>())actor.gameObject.AddComponent<SpecialCombatPassives>();actor.GetComponent<SpecialCombatPassives>().Refresh();
        }
        public bool GrantEliteReward()
        {
            EnsureState();if(State==null||actor.Model.Tags.Has("State.Dead"))return false;elitePending++;EliteRewardsGranted++;SpecialOffers=Array.Empty<SpecialCard>();Offers=Array.Empty<WarriorCard>();var combat=actor.GetComponent<WarriorCombatController>();if(combat)combat.CancelCharge();State.GrantLevel();Sync();actor.ResetVitals();foreach(var ability in actor.Model.Abilities)actor.Model.SetCooldownRemaining(ability.Definition.Id,0);return true;
        }
        public bool ChooseSpecial(SpecialCard id)
        {
            if(!EliteSelection||Array.IndexOf(SpecialOffers,id)<0||!Book.TakeSpecial(id))return false;elitePending--;SpecialOffers=Array.Empty<SpecialCard>();Offers=Array.Empty<WarriorCard>();if(id==SpecialCard.BackToBasics)actor.Model.RemoveEffectsWithTag("Buff.Warrior.Ultimate");Sync();actor.ResetVitals();return true;
        }
        private void ReleasePause(){if(ownsPause){Time.timeScale=previousScale;ownsPause=false;}if(ModalOwner==this)ModalOwner=null;}
        private void OnDisable(){ReleasePause();}
        private void OnEnable(){if(State!=null)Sync();}
        private void OnDestroy(){if(State!=null)State.Changed-=Sync;ReleasePause();}
        // Direct grants are for the existing debug panel and controlled fixtures. Gameplay loot uses the paced path.
        public bool TryAddLootExperience(int rawValue,out int granted)
        {
            granted=0;EnsureState();if(rawValue<0)throw new ArgumentOutOfRangeException(nameof(rawValue));
            if(State==null||PlayerProgression.ChoiceOpen||actor.Model.Tags.Has("State.Dead"))return false;
            granted=LootPacing.Claim(rawValue,LootTime);if(granted>0)State.AddExperience(granted);return true;
        }
        public bool AddExperience(int value){EnsureState();if(State==null||actor.Model.Tags.Has("State.Dead"))return false;State.AddExperience(value);return true;}
        public bool ChooseCard(WarriorCard id)
        {
            if(EliteSelection||State==null||State.PendingChoices==0||Array.IndexOf(Offers,id)<0||!Book.CanUpgrade(id))return false;
            float health=actor.Model.Attributes.GetBase("Health"),max=actor.Model.Attributes.Get("MaxHealth");
            if(!Book.Upgrade(id))return false;Offers=Array.Empty<WarriorCard>();State.SpendChoice();
            if(id==WarriorCard.MaxHealth)actor.Model.Attributes.SetBase("Health",health+Mathf.Max(0,actor.Model.Attributes.Get("MaxHealth")-max));
            return true;
        }
        public void SetDebugLevel(int level)
        {
            EnsureState();ReleasePause();elitePending=0;SpecialOffers=Array.Empty<SpecialCard>();ChoiceRevision++;State.Changed-=Sync;Book=new WarriorLoadout(CharacterSession.IsGunner);Offers=Array.Empty<WarriorCard>();
            State=new ExperienceProgression(Mathf.Clamp(level,1,100));LootPacing.Reset(LootTime);State.Changed+=Sync;Sync();
        }
        public bool DebugUpgrade(WarriorCard id){EnsureState();if(!Book.Upgrade(id))return false;ApplyBuild();return true;}
    }
}
