using System.Collections;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed partial class WarriorCombatController
    {
        public const string AerialId="Warrior.AerialFinish";
        public bool SkillCrit=>Book.Has(SpecialCard.JeweledGauntlet);
        public int BladeRays=>Book.Has(SpecialCard.BladeEvolution)?12:WarriorRules.DirectionsAtRank(Book.Rank(WarriorCard.BladeDirections));
        public bool AerialActive{get;private set;}public int AerialCombos{get;private set;}public int EchoesReleased{get;private set;}
        public bool AerialReady=>Book.Has(SpecialCard.DashEvolution)&&actor.Model.Time<aerialUntil&&!AerialActive&&actor.Model.CooldownRemaining(AerialId)<=0;
        private double aerialUntil=-1,formReadyAt;private bool formPrimed;private GameplayAbilityDefinition aerialDefinition;private int aerialGrant;private EffectHandle aerialEffect;private float groundY;
        public void RefreshSpecialAbilities()
        {
            if(!actor||actor.Model==null)return;if(Book.Rank(WarriorCard.DashCooldown)<3)ClearWindGuard();
            if(Book.Has(SpecialCard.DashEvolution))
            {
                if(aerialDefinition==null){aerialDefinition=new GameplayAbilityDefinition{Id=AerialId,BlockedTags=new[]{"State.Dead","State.Stunned","State.Dashing","State.Charging"},ValidateTarget=context=>AerialReady&&SelectedSkill==3&&!PlayerProgression.ChoiceOpen,Execute=context=>StartCoroutine(Aerial(ConsumeForm()))};aerialGrant=actor.Model.Grant(aerialDefinition).Handle;}
                aerialDefinition.CooldownSeconds=4*(1-Attribute("CooldownReduction"));
            }
            else{if(aerialDefinition!=null)actor.Model.Revoke(aerialGrant);aerialDefinition=null;aerialUntil=-1;EndAerial();}
            if(!Book.Has(SpecialCard.ThreeForms)){formPrimed=false;formReadyAt=0;}
        }
        private void PrimeForm(){if(Book.Has(SpecialCard.ThreeForms)&&actor.Model.Time>=formReadyAt){formPrimed=true;formReadyAt=actor.Model.Time+2;}}
        private float ConsumeForm(){if(!formPrimed||!Book.Has(SpecialCard.ThreeForms))return 1;formPrimed=false;return 1.4f;}
        private bool TryAerial(){RefreshSpecialAbilities();return actor.Model.TryActivate(AerialId).Succeeded;}
        private IEnumerator Aerial(float power)
        {
            aerialUntil=-1;AerialActive=true;AerialCombos++;groundY=transform.position.y;UnitPhasing.Begin(actor,1.2f);
            aerialEffect=actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Effect.Warrior.AerialCombo",Duration=EffectDuration.Infinite,GrantedTags=new[]{"State.Invulnerable","State.Dashing","Buff.Warrior.Aerial"}},actor.Model);
            float time=0;bool first=false,second=false;float radius=WarriorRules.DashBlastRadius*(1+.2f*WarriorRules.UpgradePower(Book,WarriorCard.DashCooldown))*1.3f;float damage=WarriorRules.DashDamage(Book,Attribute("Attack"))*power;
            while(time<.9f&&actor&&actor.Model!=null&&Book.Has(SpecialCard.DashEvolution)&&!actor.Model.Tags.Has("State.Dead")&&!actor.Model.Tags.Has("State.Stunned"))
            {
                if(Time.deltaTime<=0||PlayerProgression.ChoiceOpen){yield return null;continue;}
                time+=Time.deltaTime;var pos=transform.position;pos.y=groundY+Mathf.Sin(Mathf.Clamp01(time/.9f)*Mathf.PI)*2.1f;transform.position=pos;
                if(time>=.23f&&!first){first=true;AerialHit(radius,damage*.45f);}
                if(time>=.52f&&!second){second=true;AerialHit(radius,damage*.45f);}
                yield return null;
            }
            bool slam=time>=.9f&&actor&&actor.Model!=null&&!actor.Model.Tags.Has("State.Dead")&&Book.Has(SpecialCard.DashEvolution);
            if(slam){AerialHit(radius,damage*1.3f,true);var pose=GetComponent<PlayerCombatAnimator>();if(pose)pose.DashLanding();QueueEcho(2,LastAim,radius,damage*1.3f);}EndAerial();
        }
        private void AerialHit(float radius,float damage,bool slam=false){var pose=GetComponent<PlayerCombatAnimator>();if(pose){pose.UltimatePulse();if(!slam)pose.AerialSlash(LastAim);}WarriorRingEffect.Spawn(transform.position,radius,InkCombatStyle.Bone);foreach(var enemy in Targets(transform.position,Vector3.forward,radius,360,false)){WarriorDamage.Deal(actor,enemy,damage,SkillCrit);if(slam){var lift=enemy.GetComponent<WarriorAirborne>();if(lift)Destroy(lift);}}}
        private void EndAerial(){if(!AerialActive)return;AerialActive=false;var pos=transform.position;pos.y=groundY;transform.position=pos;if(actor&&actor.Model!=null)actor.Model.RemoveEffect(aerialEffect);aerialEffect=default;}
        public void ApplyBleed(AbilitySystemComponent enemy,float scale=1){WarriorBleed.Apply(actor,enemy,(6+Attribute("Attack")*.3f)*(1+.4f*WarriorRules.UpgradePower(Book,WarriorCard.ArcDamage))*scale,3+WarriorRules.UpgradePower(Book,WarriorCard.ArcDamage));}
        public void FlightHit(Vector3 point,Vector3 aim,float reach,float damage,System.Collections.Generic.Dictionary<AbilitySystemComponent,float> nextHit)
        {
            foreach(var enemy in Targets(point,aim,reach,140,false)){var delta=enemy.transform.position-point;delta.y=0;if(delta.magnitude<reach*.55f)continue;if(nextHit.TryGetValue(enemy,out float until)&&Time.time<until)continue;nextHit[enemy]=Time.time+.35f;WarriorDamage.Deal(actor,enemy,damage,SkillCrit);ApplyBleed(enemy);}
        }
        private void QueueEcho(int kind,Vector3 aim,float reach,float damage,int rays=1,bool windOrCharged=false,float windDamage=0,bool bleed=false,bool flight=false)
        {
            if(!Book.Has(SpecialCard.Echo))return;aim.y=0;aim=aim.sqrMagnitude>.0001f?aim.normalized:Vector3.forward;Vector3 start=transform.position,origin=start;float length=2.4f;
            foreach(var hit in Physics.RaycastAll(origin+Vector3.up,aim,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(hit.collider&&!hit.collider.GetComponentInParent<AbilitySystemComponent>())length=Mathf.Min(length,Mathf.Max(0,hit.distance-.5f));origin+=aim*length;
            foreach(var arena in FindObjectsByType<BossArenaController>())if(!arena.Released){origin.x=arena.Bounds.ClampX(origin.x,.8f);origin.z=arena.Bounds.ClampZ(origin.z,.8f);}
            StartCoroutine(Echo(kind,start,origin,aim,reach,damage*.5f,rays,windOrCharged,windDamage*.5f,bleed,flight));
        }
        private bool EchoAllowed(int kind)=>actor&&actor.gameObject.activeInHierarchy&&actor.Model!=null&&!actor.Model.Tags.Has("State.Dead")&&Book.Has(SpecialCard.Echo)&&!(kind==3&&Book.Has(SpecialCard.BackToBasics));
        private IEnumerator Echo(int kind,Vector3 start,Vector3 point,Vector3 aim,float reach,float damage,int rays,bool wind,float windDamage,bool bleed,bool flight)
        {
            yield return new WaitForEndOfFrame();
            if(!EchoAllowed(kind))yield break;
            var ghost=CombatEchoVisual.Spawn(actor,start);ghost.MoveTo(point);
            while(ghost&&!ghost.Arrived){if(!EchoAllowed(kind)){Destroy(ghost.gameObject);yield break;}yield return null;}
            float windup=0;
            while(ghost&&windup<CombatEchoVisual.WindupSeconds){if(!EchoAllowed(kind)){Destroy(ghost.gameObject);yield break;}if(!PlayerProgression.ChoiceOpen)windup+=Time.deltaTime;yield return null;}
            if(!ghost)yield break;
            if(!EchoAllowed(kind)){Destroy(ghost.gameObject);yield break;}
            EchoesReleased++;if(ghost)ghost.Release();
            if(kind==0){var victims=new System.Collections.Generic.HashSet<AbilitySystemComponent>();for(int i=0;i<rays;i++){var d=Quaternion.AngleAxis(360f*i/rays,Vector3.up)*aim;SwordSlashEffect.Spawn(actor,null,d,reach,.2f,1.05f,.14f,.14f,0,point);if(wind)WarriorTornado.Spawn(actor,d,windDamage,point);foreach(var e in Targets(point,d,reach,0,true))if(victims.Add(e))WarriorDamage.Deal(actor,e,damage);}}
            else{if(kind==1){var visual=ArcSlashEffect.Spawn(actor,aim,reach,140,.28f,0,point);visual.SetCharged(wind,wind?1:0);if(flight)FlyingCrescent.Spawn(this,actor,point,aim,reach,damage*.45f);}else WarriorRingEffect.Spawn(point,reach,InkCombatStyle.Bone,kind==3);foreach(var e in Targets(point,aim,reach,kind==1?140:360,false)){WarriorDamage.Deal(actor,e,damage,SkillCrit);if(bleed)ApplyBleed(e,.5f);if(kind==2)WarriorAirborne.Apply(e,.8f);}}
        }
    }
}