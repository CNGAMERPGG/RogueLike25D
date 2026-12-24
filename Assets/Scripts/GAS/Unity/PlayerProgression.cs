using System;
using UnityEngine;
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
        public static PlayerProgression ModalOwner{get;private set;}
        public static bool ChoiceOpen=>ModalOwner&&ModalOwner.State!=null&&ModalOwner.State.PendingChoices>0;
        private AbilitySystemComponent actor;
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
            Book=new WarriorLoadout();State=new ExperienceProgression(Mathf.Clamp(Mathf.RoundToInt(actor.Model.Attributes.Get("Level")),1,100));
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
            a.SetBase("CooldownReduction",0.06f*Book.Rank(WarriorCard.CooldownReduction));
        }
        private void Sync()
        {
            if(syncing||State==null||actor.Model==null)return;syncing=true;
            try
            {
                ApplyBuild();
                if(State.PendingChoices>0&&Book.Eligible().Count==0)State.ClearPending();
                if(State.PendingChoices>0&&isActiveAndEnabled)
                {
                    if(Offers.Length==0)Offers=Book.Offer(++offerSeed);
                    if(!ownsPause){previousScale=Time.timeScale;ownsPause=true;Time.timeScale=0;ModalOwner=this;}
                }
                else{Offers=Array.Empty<WarriorCard>();ReleasePause();}
            }
            finally{syncing=false;}
        }
        private void ReleasePause(){if(ownsPause){Time.timeScale=previousScale;ownsPause=false;}if(ModalOwner==this)ModalOwner=null;}
        private void OnDisable(){ReleasePause();}
        private void OnEnable(){if(State!=null)Sync();}
        private void OnDestroy(){if(State!=null)State.Changed-=Sync;ReleasePause();}
        public bool AddExperience(int value){EnsureState();if(State==null||actor.Model.Tags.Has("State.Dead"))return false;State.AddExperience(value);return true;}
        public bool ChooseCard(WarriorCard id)
        {
            if(State==null||State.PendingChoices==0||Array.IndexOf(Offers,id)<0||!Book.CanUpgrade(id))return false;
            float health=actor.Model.Attributes.GetBase("Health"),max=actor.Model.Attributes.Get("MaxHealth");
            if(!Book.Upgrade(id))return false;Offers=Array.Empty<WarriorCard>();State.SpendChoice();
            if(id==WarriorCard.MaxHealth)actor.Model.Attributes.SetBase("Health",health+Mathf.Max(0,actor.Model.Attributes.Get("MaxHealth")-max));
            return true;
        }
        public void SetDebugLevel(int level)
        {
            EnsureState();ReleasePause();State.Changed-=Sync;Book=new WarriorLoadout();Offers=Array.Empty<WarriorCard>();
            State=new ExperienceProgression(Mathf.Clamp(level,1,100));State.Changed+=Sync;Sync();
        }
        public bool DebugUpgrade(WarriorCard id){EnsureState();if(!Book.Upgrade(id))return false;ApplyBuild();return true;}
    }
}
