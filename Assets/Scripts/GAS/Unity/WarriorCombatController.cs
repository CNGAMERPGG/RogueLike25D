using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(5)]
    [RequireComponent(typeof(AbilitySystemComponent),typeof(CharacterController))]
    public sealed partial class WarriorCombatController:MonoBehaviour
    {
        public int SelectedSkill{get;private set;}=1;
        public int BladeCombo{get;private set;}
        public int TornadoCount{get;private set;}
        public int UltimateWaves{get;private set;}
        public int LastHitCount{get;private set;}
        public bool IsCharging{get;private set;}
        public float ChargeFraction=>Mathf.Clamp01(chargeAge/Mathf.Max(.01f,chargeDuration));
        public Vector3 LastAim{get;private set;}=Vector3.back;
        public WarriorLoadout Book{get{if(!progression)progression=GetComponent<PlayerProgression>();return progression&&progression.Book!=null?progression.Book:fallback;}}
        private readonly WarriorLoadout fallback=new WarriorLoadout();
        private AbilitySystemComponent actor;private PlayerProgression progression;
        private float chargeAge,chargeDuration=1.4f;public float ChargeDuration=>chargeDuration;private Vector3 chargeAim;
        private EffectHandle chargeSlow;
        private void Awake(){actor=GetComponent<AbilitySystemComponent>();EnsureAttributes();}
        public void EnsureAttributes()
        {
            if(!actor)actor=GetComponent<AbilitySystemComponent>();if(actor.Model==null)return;
            Define("DamageTakenMultiplier",1,0,10);Define("AttackSpeed",1,0.1f,10);Define("Lifesteal",0,0,0.85f);Define("CritChance",0.05f,0,0.95f);
            Define("CritDamage",1.5f,1,10);Define("CooldownReduction",0,0,0.65f);Define("HealthRegen",0.5f,0,1000);
            if(!actor.Model.Attributes.Contains("Level"))Define("Level",1,1,100);
        }
        private void Define(string name,float value,float min,float max){if(!actor.Model.Attributes.Contains(name))actor.Model.Attributes.Define(name,value,min,max);}
        public float Attribute(string name)=>actor.Model.Attributes.Get(name);
        public float Cooldown(WarriorAction action)=>WarriorRules.Cooldown(action,Book,Attribute("CooldownReduction"),Attribute("AttackSpeed"))*(action==WarriorAction.Arc&&Book.Has(SpecialCard.ArcEvolution)?.75f:1);
        public double Remaining(WarriorAction action)=>actor.Model.CooldownRemaining(WarriorRules.Id(action));
        public void Configure(WarriorAction action,GameplayAbilityDefinition definition)
        {definition.CooldownSeconds=Cooldown(action);definition.CastSeconds=0;definition.ActivationTags=System.Array.Empty<string>();definition.BlockedTags=new[]{"State.Dead","State.Stunned"};}
        public bool CanPerform(WarriorAction action)
        {
            if(actor.Model.Tags.Has("State.Dead")||actor.Model.Tags.Has("State.Stunned")||PlayerProgression.ChoiceOpen||AerialActive)return false;
            if(action==WarriorAction.Ultimate)return !Book.Has(SpecialCard.BackToBasics)&&!AerialActive;
            int mode=(int)action/2+1;if(mode!=SelectedSkill)return false;
            if(action==WarriorAction.Rage&&Attribute("Health")<=1.01f)return false;
            if(action==WarriorAction.Invulnerability)return true;
            return !IsCharging&&!actor.Model.Tags.Has("State.Dashing");
        }
        public void SelectSkill(int skill){if(skill<1||skill>3)return;if(skill!=SelectedSkill){CancelCharge();PrimeForm();}SelectedSkill=skill;}
        public bool TryPrimary(Vector3 aim){if(SelectedSkill==3&&AerialReady)return TryAerial();return Cast((WarriorAction)((SelectedSkill-1)*2),aim);}
        public bool TrySpecial(Vector3 aim)=>Cast((WarriorAction)((SelectedSkill-1)*2+1),aim);
        public bool TryUltimate()=>Cast(WarriorAction.Ultimate,LastAim);
        private bool Cast(WarriorAction action,Vector3 aim)
        {
            aim.y=0;if(aim.sqrMagnitude<0.001f)aim=LastAim;aim.Normalize();
            return actor.TryActivate(WarriorRules.Id(action),null,new AbilityTargetData(transform.position+aim*8,aim)).Succeeded;
        }
        public void Execute(WarriorAction action,AbilityTargetData target)
        {
            Vector3 aim=target!=null?target.direction:LastAim;aim.y=0;if(aim.sqrMagnitude<0.001f)aim=Vector3.back;aim.Normalize();
            if(action!=WarriorAction.Ultimate)Face(aim);
            var animation=GetComponent<PlayerCombatAnimator>();if(animation)animation.OnActivated(action,aim,action==WarriorAction.Blade&&(Book.Has(SpecialCard.BladeEvolution)||(BladeCombo+1)%3==0));
            switch(action)
            {
                case WarriorAction.Blade:Blade(aim);break;
                case WarriorAction.Rage:Rage();break;
                case WarriorAction.Arc:Arc(aim,0,false);break;
                case WarriorAction.ChargedArc:
                    IsCharging=true;chargeAge=0;chargeDuration=WarriorRules.ChargeTime(Book,Attribute("AttackSpeed"));chargeAim=aim;
                    chargeSlow=actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Effect.Warrior.ChargeSlow",Duration=EffectDuration.Infinite,GrantedTags=new[]{"State.Charging"},
                        Modifiers=new[]{new GameplayModifier("MoveSpeed",ModifierOperation.Multiply,0.45f)}},actor.Model);break;
                case WarriorAction.Dash:StartCoroutine(Dash(aim,ConsumeForm()));break;
                case WarriorAction.Invulnerability:
                    UnitPhasing.Begin(actor);
                    actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Effect.Warrior.Invulnerability",Duration=EffectDuration.Timed,DurationSeconds=WarriorRules.InvulnerableDuration(Book),GrantedTags=new[]{"State.Invulnerable","Buff.Warrior.Invulnerability"}},actor.Model);WarriorRingEffect.Spawn(transform.position,.8f,InkCombatStyle.Bone);break;
                case WarriorAction.Ultimate:Ultimate();break;
            }
        }
        private void Face(Vector3 aim)
        {
            LastAim=aim;var animation=GetComponent<PlayerCombatAnimator>();if(animation)animation.UpdateAim(aim);var paper=GetComponentInChildren<SootPaperAnimator>();
            if(paper&&!paper.IsMoving){SootPaperAnimator.ResolveFacing(new Vector2(aim.x,aim.z),out int face,out bool mirror);paper.SetDirection(face,mirror);}
        }
        private float BladeDamage=>18+Attribute("Attack");
        public float ArcDamage=>(90+2*Attribute("Attack"))*(1+0.2f*WarriorRules.UpgradePower(Book,WarriorCard.ArcDamage));
        public float ArcReach=>WarriorRules.ArcReach(Book)*(Book.Has(SpecialCard.ArcEvolution)?1.25f:1);
        private void Blade(Vector3 aim)
        {
            GameAudio.Play(CombatSound.Iaido,transform.position);var victims=new HashSet<AbilitySystemComponent>();float power=ConsumeForm();int rays=BladeRays;float reach=WarriorRules.BladeReach(Book);bool whirlwind=Book.Has(SpecialCard.BladeEvolution)||(BladeCombo+1)%3==0;
            for(int i=0;i<rays;i++)
            {
                var direction=Quaternion.AngleAxis(360f*i/rays,Vector3.up)*aim;
                if(whirlwind){GameAudio.Play(CombatSound.Whirlwind,transform.position);WarriorTornado.Spawn(actor,direction,(30+Attribute("Attack")*0.8f)*power);TornadoCount++;}
                SwordSlashEffect.Spawn(actor,null,direction,reach,0.2f,1.05f,0.14f,Mathf.Min(0.14f,Cooldown(WarriorAction.Blade)*0.8f),0);
                foreach(var enemy in Targets(transform.position,direction,reach,0,true))
                    if(victims.Add(enemy))WarriorDamage.Deal(actor,enemy,BladeDamage*power);
            }
            LastHitCount=victims.Count;BladeCombo=(BladeCombo+1)%3;QueueEcho(0,aim,reach,BladeDamage*power,rays,whirlwind,(30+Attribute("Attack")*.8f)*power);

        }
        private void Rage()
        {
            actor.Model.Attributes.SetBase("Health",Mathf.Max(1,Attribute("Health")*0.5f));
            float rank=WarriorRules.UpgradePower(Book,WarriorCard.Rage);actor.Model.RemoveEffectsWithTag("Buff.Warrior.Rage");
            actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Effect.Warrior.Rage",Duration=EffectDuration.Timed,DurationSeconds=WarriorRules.RageDuration(Book),
                GrantedTags=new[]{"Buff.Warrior.Rage"},Modifiers=new[]{
                    new GameplayModifier("MoveSpeed",ModifierOperation.Multiply,1.7f+0.12f*rank),
                    new GameplayModifier("AttackSpeed",ModifierOperation.Multiply,2+0.2f*rank),
                    new GameplayModifier("Lifesteal",ModifierOperation.Add,0.3f+0.05f*rank)}},actor.Model);
            WarriorRingEffect.Spawn(transform.position,.9f,InkCombatStyle.Dust);
        }
        public void UpdateChargeAim(Vector3 aim){if(!IsCharging)return;aim.y=0;if(aim.sqrMagnitude>0.001f){chargeAim=aim.normalized;Face(chargeAim);}}
        public bool ReleaseCharge()
        {
            if(!IsCharging)return false;
            float fraction=ChargeFraction;Vector3 aim=chargeAim;
            CancelCharge();if(actor.Model.Tags.Has("State.Dead")||actor.Model.Tags.Has("State.Stunned"))return false;
            float cooldown=Cooldown(WarriorAction.ChargedArc);actor.Model.SetCooldownRemaining(WarriorRules.Id(WarriorAction.ChargedArc),cooldown);
            var animation=GetComponent<PlayerCombatAnimator>();if(animation)animation.ReleaseCharge(fraction,aim);
            if(fraction>=.999f){actor.Model.RemoveEffectsWithTag("Buff.Warrior.BloodEdge");actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Effect.Warrior.BloodEdge",Duration=EffectDuration.Timed,DurationSeconds=6,GrantedTags=new[]{"Buff.Warrior.BloodEdge"}},actor.Model);}Arc(aim,fraction,true);
            actor.Model.SetCooldownRemaining(WarriorRules.Id(WarriorAction.ChargedArc),Mathf.Max(0,cooldown-WarriorRules.Refund(cooldown,LastHitCount)));
            return true;
        }
        public void CancelCharge(){if(!IsCharging)return;IsCharging=false;if(actor.Model!=null)actor.Model.RemoveEffect(chargeSlow);var animation=GetComponent<PlayerCombatAnimator>();if(animation)animation.CancelChargePose();}
        private void Arc(Vector3 aim,float fraction,bool charged)
        {
            float reach=ArcReach*(charged?Mathf.Lerp(1,WarriorRules.ChargeRange(Book),fraction):1);
            float damage=ArcDamage*(charged?Mathf.Lerp(1,WarriorRules.ChargeDamage(Book),fraction):1)*ConsumeForm();
            GameAudio.Play(CombatSound.Arc,transform.position,charged?1:.8f);var visual=ArcSlashEffect.Spawn(actor,aim,reach,140,.28f,0);visual.SetCharged(charged,fraction);
            var targets=Targets(transform.position,aim,reach,140,false);LastHitCount=targets.Count;
            foreach(var enemy in targets)
            {
                WarriorDamage.Deal(actor,enemy,damage,SkillCrit);
                if((charged&&fraction>=0.999f)||Book.Has(SpecialCard.ArcEvolution))
                    WarriorBleed.Apply(actor,enemy,(6+Attribute("Attack")*0.3f)*(1+0.4f*WarriorRules.UpgradePower(Book,WarriorCard.ArcDamage)),3+WarriorRules.UpgradePower(Book,WarriorCard.ArcDamage));
            }
            EvolvedArc(aim,reach,damage,charged,fraction);
        }
        private void EvolvedArc(Vector3 aim,float reach,float damage,bool charged,float fraction)
        {
            if(charged&&fraction>=.999f&&Book.Has(SpecialCard.ArcEvolution))FlyingCrescent.Spawn(this,actor,transform.position,aim,reach,damage*.45f);
            QueueEcho(1,aim,reach,damage,1,charged,0,Book.Has(SpecialCard.ArcEvolution)||(charged&&fraction>=.999f),charged&&fraction>=.999f&&Book.Has(SpecialCard.ArcEvolution));
        }
        private IEnumerator Dash(Vector3 aim,float power)
        {
            UnitPhasing.Begin(actor);
            var handle=actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Effect.Warrior.Dash",Duration=EffectDuration.Timed,DurationSeconds=0.2f,GrantedTags=new[]{"State.Dashing"}},actor.Model);
            GameAudio.Play(CombatSound.Dash,transform.position);var controller=GetComponent<CharacterController>();float elapsed=0;
            while(elapsed<0.18f&&!actor.Model.Tags.Has("State.Dead")&&!actor.Model.Tags.Has("State.Stunned"))
            {float step=Mathf.Min(Time.deltaTime,0.18f-elapsed);controller.Move(aim*(3.5f/0.18f)*step);elapsed+=step;yield return null;}
            actor.Model.RemoveEffect(handle);if(elapsed<0.179f)yield break;
            var animation=GetComponent<PlayerCombatAnimator>();if(animation)animation.DashLanding();
            float rank=WarriorRules.UpgradePower(Book,WarriorCard.DashCooldown);float radius=WarriorRules.DashBlastRadius*(1+0.2f*rank),damage=WarriorRules.DashDamage(Book,Attribute("Attack"))*power;radius*=Book.Has(SpecialCard.DashEvolution)?1.3f:1;
            WarriorRingEffect.Spawn(transform.position,radius,InkCombatStyle.Bone);
            var targets=Targets(transform.position,Vector3.forward,radius,360,false);LastHitCount=targets.Count;
            foreach(var enemy in targets){WarriorDamage.Deal(actor,enemy,damage,SkillCrit);WarriorAirborne.Apply(enemy,Book.Has(SpecialCard.DashEvolution)?1.3f:.8f);}
            if(Book.Has(SpecialCard.DashEvolution)&&targets.Exists(t=>t&&!t.Model.Tags.Has("State.Dead")))aerialUntil=actor.Model.Time+1.15;QueueEcho(2,aim,radius,damage);if(Book.Rank(WarriorCard.DashCooldown)==3&&targets.Count>0)ApplyWindGuard(targets.Count);
        }
        private void Ultimate()
        {
            int rank=Book.Rank(WarriorCard.UltimateBuff);
            if(rank>0)
            {
                actor.Model.RemoveEffectsWithTag("Buff.Warrior.Ultimate");
                actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Effect.Warrior.UltimateBuff",Duration=EffectDuration.Timed,DurationSeconds=6+rank*0.8f,
                    GrantedTags=new[]{"Buff.Warrior.Ultimate"},Modifiers=new[]{
                        new GameplayModifier("MoveSpeed",ModifierOperation.Multiply,1+0.05f*rank),new GameplayModifier("Attack",ModifierOperation.Multiply,1+0.08f*rank),
                        new GameplayModifier("Armor",ModifierOperation.Add,5*rank),new GameplayModifier("MaxHealth",ModifierOperation.Add,20*rank),
                        new GameplayModifier("HealthRegen",ModifierOperation.Add,rank),new GameplayModifier("Lifesteal",ModifierOperation.Add,0.03f*rank),
                        new GameplayModifier("CritChance",ModifierOperation.Add,0.02f*rank),new GameplayModifier("CritDamage",ModifierOperation.Add,0.1f*rank),
                        new GameplayModifier("CooldownReduction",ModifierOperation.Add,0.025f*rank),new GameplayModifier("AttackSpeed",ModifierOperation.Multiply,1+0.08f*rank)}},actor.Model);
            }
            float power=ConsumeForm();UltimateHit(power);if(Book.Rank(WarriorCard.UltimateDamage)==5)StartCoroutine(SecondUltimate(power));
        }
        private void UltimateHit(float power)
        {
            var animation=GetComponent<PlayerCombatAnimator>();if(animation)animation.UltimatePulse();
            GameAudio.Play(CombatSound.Ultimate,transform.position);UltimateWaves++;float damage=(180+4*Attribute("Attack"))*(1+0.3f*Book.Rank(WarriorCard.UltimateDamage))*power;
            WarriorRingEffect.Spawn(transform.position,WarriorRules.UltimateRadius,InkCombatStyle.Bone,true);
            var targets=Targets(transform.position,Vector3.forward,WarriorRules.UltimateRadius,360,false);LastHitCount=targets.Count;
            foreach(var enemy in targets)WarriorDamage.Deal(actor,enemy,damage,SkillCrit);QueueEcho(3,LastAim,WarriorRules.UltimateRadius,damage);
        }
        private IEnumerator SecondUltimate(float power){yield return new WaitForSeconds(0.22f);if(actor.Model!=null&&!actor.Model.Tags.Has("State.Dead")&&!Book.Has(SpecialCard.BackToBasics))UltimateHit(power);}
        private List<AbilitySystemComponent> Targets(Vector3 origin,Vector3 aim,float reach,float angle,bool line)
        {
            var list=new List<AbilitySystemComponent>();Vector3 side=Vector3.Cross(Vector3.up,aim);
            foreach(var enemy in AbilitySystemComponent.Actors.ToArray())
            {
                if(!enemy||!enemy.gameObject.activeInHierarchy||enemy.isPlayer||enemy.Model==null||enemy.Model.Tags.Has("State.Dead"))continue;
                var delta=enemy.transform.position-origin;delta.y=0;
                var cc=enemy.GetComponent<CharacterController>();float radius=cc?cc.radius*Mathf.Max(enemy.transform.lossyScale.x,enemy.transform.lossyScale.z):0.3f;
                bool hit=line?SwordAttackGeometry.Intersects(Vector3.Dot(delta,aim),Vector3.Dot(delta,side),radius,reach,0.2f):
                    angle>=360?delta.magnitude<=reach+radius:ArcSlashRules.InSector(Vector3.Dot(delta,aim),Vector3.Dot(delta,side),radius,reach,angle);
                if(!hit)continue;bool blocked=false;
                foreach(var wall in Physics.RaycastAll(origin+Vector3.up*1.05f,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    if(wall.collider&&!wall.collider.GetComponentInParent<AbilitySystemComponent>()){blocked=true;break;}
                if(!blocked)list.Add(enemy);
            }
            return list;
        }
        private void Update()
        {
            if(actor.Model==null||PlayerProgression.ChoiceOpen)return;
            if(actor.Model.Tags.Has("State.Dead")||actor.Model.Tags.Has("State.Stunned")){CancelCharge();if(actor.Model.Tags.Has("State.Dead"))ClearWindGuard();return;}
            if(IsCharging)chargeAge+=Time.deltaTime;
            actor.Model.Attributes.SetBase("Health",actor.Model.Attributes.GetBase("Health")+Attribute("HealthRegen")*Time.deltaTime);
        }
        private void OnDisable(){CancelCharge();StopAllCoroutines();EndAerial();}
        private void OnDestroy(){StopAllCoroutines();CancelCharge();EndAerial();}
    }
}
