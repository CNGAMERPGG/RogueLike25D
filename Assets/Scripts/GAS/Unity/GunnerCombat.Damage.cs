using System;using System.Collections;using System.Collections.Generic;using UnityEngine;using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    // One chain owns one critical roll and one distinct-victim recycling budget.
    public sealed class GunnerChain
    {
        public readonly float Roll;public readonly Vector3 Origin;public readonly HashSet<AbilitySystemComponent> Victims=new HashSet<AbilitySystemComponent>();public int Points;
        public GunnerChain(Vector3 origin){Origin=origin;Roll=UnityEngine.Random.value;}
    }
    public sealed partial class GunnerCombat
    {
        private int powderPoints;
        public bool IsExposed(AbilitySystemComponent target)=>target&&exposed.TryGetValue(target,out double until)&&until>actor.Model.Time;
        private static bool Elite(AbilitySystemComponent e){var marker=e.GetComponent<WaveEnemy>();return marker&&marker.elite||e.Model.Tags.Has("Enemy.Boss");}
        private void Expose(AbilitySystemComponent target)
        {
            if(!Elite(target)||target.Model.Tags.Has("State.Dead"))return;float seconds=Book.Rank(WarriorCard.BarrelPowder)==3?5:3;exposed[target]=actor.Model.Time+seconds;
            target.Model.RemoveEffectsWithTag("Debuff.GunnerExposure");target.Model.ApplyEffect(new GameplayEffectDefinition{Id="Gunner.Exposure",Duration=EffectDuration.Timed,DurationSeconds=seconds,GrantedTags=new[]{"Debuff.GunnerExposure"}},actor.Model);
        }
        public float Damage(AbilitySystemComponent enemy,float damage,bool skill=false,float? roll=null,bool barrel=false,int weapon=0,Vector3? origin=null,int castId=0)
        {
            if(!enemy||enemy.Model==null||enemy.Model.Tags.Has("State.Dead"))return 0;
            float distance=CombatHurtVolume.DistanceXZ(enemy,origin??transform.position);
            if(Book.Has(SpecialCard.DangerDistance)&&distance<=3)damage*=1.3f;
            if(actor.Model.Tags.Has("Buff.Gunner.Relay"))damage*=1.25f;
            if((weapon==1||weapon==2||weapon==4)&&IsExposed(enemy))damage*=Book.Rank(WarriorCard.BarrelPowder)==3?1.3f:1.2f;
            int old=GunnerDamageDisplay.CurrentCast;GunnerDamageDisplay.CurrentCast=castId;float dealt;
            try{dealt=WarriorDamage.Deal(actor,enemy,damage,true,roll,"Damage.Physical.Gunner");}finally{GunnerDamageDisplay.CurrentCast=old;}
            if(dealt>0&&Book.Has(SpecialCard.DangerDistance)&&distance>=7)actor.Model.Attributes.SetBase("Health",actor.Model.Attributes.GetBase("Health")+dealt*.08f);return dealt;
        }
        private float CriticalRadius(float radius,float roll)=>Book.Has(SpecialCard.JeweledGauntlet)&&roll<actor.Model.Attributes.Get("CritChance")?radius*1.15f:radius;
        private bool Live(AbilitySystemComponent e)=>e&&!e.isPlayer&&e.Model!=null&&!e.Model.Tags.Has("State.Dead");
        private void Fragment(GunnerShot shot,AbilitySystemComponent main,Vector3 point,Vector3 direction)
        {
            Fragments++;point.y=0;bool ring=Book.Has(SpecialCard.GunMG);float reach=CriticalRadius(3*(1+.1f*Book.Rank(WarriorCard.MGMechanism)),shot.Roll);
            float power=2*Attack*shot.Power*(Book.Has(SpecialCard.HotBarrel)&&heat>=.99f?1.5f:1);bool hit=false;GunnerInkFX.Cone(point,direction,reach,ring?360:60);
            foreach(var e in AbilitySystemComponent.Actors.ToArray())if(Live(e))
            {
                bool overlap=e==main|| (ring?CombatHurtVolume.Circle(e,point,reach):CombatHurtVolume.Sector(e,point+direction*.05f,direction,reach,60));
                if(overlap&&CombatHurtVolume.Visible(e,point))hit|=Damage(e,power,true,shot.Roll,false,4,shot.Origin)>0;
            }
            if(hit&&ring){Machine.Refund(3);Machine.CancelReload();}
        }
        private void Shockwave(GunnerShot shot,float power)
        {
            var point=transform.position;float degrees=Book.Has(SpecialCard.GunSG)?180:120;float reach=CriticalRadius(2.5f,shot.Roll);GunnerInkFX.Cone(point,Aim,reach,degrees);
            foreach(var e in AbilitySystemComponent.Actors.ToArray())if(Live(e)&&CombatHurtVolume.Sector(e,point,Aim,reach,degrees)&&CombatHurtVolume.Visible(e,point))
            {
                float dealt=Damage(e,power,true,shot.Roll,false,3,shot.Origin,shot.Id);if(dealt>0){shot.Hit(e,e.transform.position,Aim);if(e.Model.Tags.Has("State.Dead"))shot.Killed();else GunnerShockPush.Begin(e,Aim);}
            }
            foreach(var b in FindObjectsByType<GunnerBarrel>())if(b.Owner==this&&InSector(point,Aim,b.transform.position,reach+.6f,degrees))b.Ignite(0,false);
        }
        private static bool InSector(Vector3 p,Vector3 aim,Vector3 q,float reach,float degrees){var d=q-p;d.y=0;return d.magnitude<=reach&&(d.sqrMagnitude<.001f||Vector3.Angle(aim,d)<=degrees*.5f);}
        public void Explode(Vector3 point,float damage,float radius,int depth,bool terminal=false,GunnerChain chain=null)
        {
            chain=chain??new GunnerChain(transform.position);radius=CriticalRadius(radius,chain.Roll);Explosions++;GunnerInkFX.Blast(point,radius);
            foreach(var e in AbilitySystemComponent.Actors.ToArray())if(Live(e)&&CombatHurtVolume.Circle(e,point,radius)&&CombatHurtVolume.Visible(e,point))
            {
                bool elite=Elite(e);float dealt=Damage(e,damage,true,chain.Roll,true,0,chain.Origin);
                if(dealt>0){Expose(e);if(Book.Has(SpecialCard.PowderRecycle)&&chain.Victims.Add(e)&&chain.Points<4){int points=Mathf.Min(4-chain.Points,elite?3:1);chain.Points+=points;powderPoints+=points;if(powderPoints>=8){powderPoints-=8;RefundBarrel();}}}
            }
            foreach(var b in FindObjectsByType<GunnerBarrel>())if(b.Owner==this&&!b.Exploded&&!b.Ignited&&Vector3.Distance(b.transform.position,point)<=radius&&CombatHurtVolume.ClearTerrain(point,b.transform.position))b.Ignite(depth+1,true,chain);
        }
    }
    public sealed class GunnerShockPush:MonoBehaviour
    {
        private Vector3 direction;private float remaining;
        public static void Begin(AbilitySystemComponent target,Vector3 direction)
        {
            var marker=target.GetComponent<WaveEnemy>();if(target.Model.Tags.Has("State.KnockbackImmune")||target.Model.Tags.Has("Enemy.Boss")||marker&&(marker.elite||marker.encircler||marker.heavy))return;
            var push=target.GetComponent<GunnerShockPush>();if(!push)push=target.gameObject.AddComponent<GunnerShockPush>();push.direction=direction.normalized;push.remaining=.18f;
        }
        private void Update(){if(Time.deltaTime<=0)return;var a=GetComponent<AbilitySystemComponent>();if(!a||a.Model.Tags.Has("State.Dead")){Destroy(this);return;}float step=Mathf.Min(remaining,Time.deltaTime);remaining-=step;var cc=GetComponent<CharacterController>();if(cc&&cc.enabled)cc.Move(direction*(step/.18f));if(remaining<=0)Destroy(this);}
    }
}
