using System;using System.Collections;using System.Collections.Generic;using UnityEngine;using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed partial class GunnerCombat:MonoBehaviour
    {
        public const string PrimaryId="Gunner.Primary",SpecialId="Gunner.Special",UltimateId="Gunner.Artillery";
        public int Mode{get;private set;}=1;public Vector3 Aim{get;private set;}=Vector3.back;public Vector3 TargetPoint{get;private set;}
        public GunMagazine Machine{get;private set;}=new GunMagazine(40);public GunMagazine Shotgun{get;private set;}=new GunMagazine(4);
        public int Charges{get;private set;}=3;public float ChargeProgress{get;private set;}public int Shots{get;private set;}public int Explosions{get;private set;}public int Shells{get;private set;}public int Fragments{get;private set;}
        public float SpreadRadius{get;private set;}=8;public float MaximumSpread=>Braced?24:52;public Vector2 LastSampleOffset{get;private set;}public float PoseLeft{get;private set;}public bool Braced{get;private set;}
        public float ArtilleryRemaining=>(float)actor.Model.CooldownRemaining(UltimateId);public float SpecialRemaining=>Mathf.Max(0,(float)(specialReady-actor.Model.Time));
        public float SpecialDuration=>GunnerRules.SpecialCooldown(Book,CDR);public bool RelayReady=>Mode<3&&Qualified(Mode)&&actor.Model.Time>=relayReady;public bool SuppressRight{get;private set;}
        public int FragmentHits=>fragmentHits;public bool ExtraCoreReady=>extraCore;public float CDR=>actor.Model.Attributes.Get("CooldownReduction");
        public WarriorLoadout Book=>GetComponent<PlayerProgression>().Book;public float Attack=>actor.Model.Attributes.Get("Attack");public AbilitySystemComponent Actor=>actor;
        private AbilitySystemComponent actor;private readonly double[] nextShot=new double[3],reloadAt={-1,-1};private float heat,lastShot=-100,recharge;private EffectHandle brace;
        private double actionReady,specialReady,relayReady,sprintReady,borrowWindow;private float borrowSpent;private int mgQualification,sgQualification,fragmentHits,lastGun=1;private bool extraCore,reloadFragment;private int toolGeneration;
        private readonly Dictionary<AbilitySystemComponent,double> exposed=new Dictionary<AbilitySystemComponent,double>();
        private void Awake()
        {
            if(!GetComponent<GunnerBarrelPreview>())gameObject.AddComponent<GunnerBarrelPreview>();actor=GetComponent<AbilitySystemComponent>();actor.ReplaceAbilities(Array.Empty<GameplayAbilityAsset>());
            actor.Model.Grant(new GameplayAbilityDefinition{Id=PrimaryId,BlockedTags=new[]{"State.Dead","State.Stunned"},ValidateTarget=c=>CanFire(false),Execute=c=>Fire(false)});
            actor.Model.Grant(new GameplayAbilityDefinition{Id=SpecialId,BlockedTags=new[]{"State.Dead","State.Stunned"},ValidateTarget=c=>CanFire(true),Execute=c=>Fire(true)});
            actor.Model.Grant(new GameplayAbilityDefinition{Id=UltimateId,BlockedTags=new[]{"State.Dead","State.Stunned"},CooldownSeconds=35,ValidateTarget=c=>!Blocked,Execute=c=>StartCoroutine(Barrage(TargetPoint))});
        }
        public bool Blocked=>Time.timeScale<=0||PlayerProgression.ChoiceOpen||CharacterSelection.IsOpen||VictoryScreen.IsOpen||actor.Model.Tags.Has("State.Dead")||actor.Model.Tags.Has("State.Stunned");
        private bool Qualified(int mode)=>mode==1?mgQualification>=8:sgQualification>=1;
        public void Select(int mode)=>SelectMode(mode,true);
        private void SelectMode(int mode,bool manual)
        {
            if(mode<1||mode>3||mode==Mode)return;int old=Mode;toolGeneration++;
            if(manual&&old<3&&mode<3)
            {
                var outgoing=old==1?Machine:Shotgun;if(outgoing.Ammo<outgoing.Capacity&&!outgoing.Reloading)reloadAt[old-1]=actor.Model.Time+.35;
                if(Qualified(old)&&actor.Model.Time>=relayReady){mgQualification=sgQualification=0;relayReady=actor.Model.Time+3;Buff("Relay",2);}
            }
            Mode=mode;SetBrace(false);if(mode<3){lastGun=mode;reloadAt[mode-1]=-1;if(manual)(mode==1?Machine:Shotgun).CancelReload();}
            GetComponent<WarriorCombatController>().SelectSkill(mode);
        }
        public void RightReleased(){SuppressRight=false;}
        public void SetAim(Vector3 aim,Vector3 point){aim.y=0;if(aim.sqrMagnitude>.001f)Aim=aim.normalized;TargetPoint=new Vector3(point.x,0,point.z);}
        public bool TryFire(bool special=false)=>!Blocked&&actor.Model.TryActivate(special?SpecialId:PrimaryId).Succeeded;
        public bool TryUltimate(){foreach(var a in actor.Model.Abilities)if(a.Definition.Id==UltimateId)a.Definition.CooldownSeconds=GunnerRules.Cooldown(35,CDR);return !Blocked&&actor.Model.TryActivate(UltimateId).Succeeded;}
        private bool CanFire(bool special)
        {
            if(Blocked||actor.Model.Time<actionReady)return false;
            if(Mode==3)return actor.Model.Time>=nextShot[2]&&Charges>0&&(special||TryBarrelPoint(false,out _));
            if(Mode==2&&special)return actor.Model.Time>=specialReady;
            if(actor.Model.Time<nextShot[Mode-1])return false;var mag=Mode==1?Machine:Shotgun;if(mag.Ammo==0&&!mag.Reloading)StartReload(Mode);return !mag.Reloading&&mag.Ammo>0;
        }
        public void Reload(){if(Mode<3&&!Blocked)StartReload(Mode);}
        private bool StartReload(int mode)
        {
            var mag=mode==1?Machine:Shotgun;bool ok=mag.BeginReload(Mathf.Max(.65f,GunnerRules.Cooldown(GunnerRules.Reload(Book,mode),CDR)));
            if(ok&&Book.Has(SpecialCard.EmptySprint)&&actor.Model.Time>=sprintReady){sprintReady=actor.Model.Time+4;BuffSpeed("EmptySprint",1.35f,1.5f);}return ok;
        }
        public void SetBrace(bool value)
        {
            value=value&&Mode==1&&!Machine.Reloading&&!Blocked;if(value==Braced)return;Braced=value;if(brace.IsValid)actor.Model.RemoveEffect(brace);brace=default;
            if(value)brace=actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Gunner.Brace",Duration=EffectDuration.Infinite,Modifiers=new[]{new GameplayModifier("MoveSpeed",ModifierOperation.Multiply,.85f)}},actor.Model);
        }
        private void Update()
        {
            if(Time.deltaTime<=0||PlayerProgression.ChoiceOpen||CharacterSelection.IsOpen||VictoryScreen.IsOpen)return;
            Machine.Resize(GunnerRules.Magazine(Book,1));Shotgun.Resize(GunnerRules.Magazine(Book,2));if(actor.Model.Tags.Has("State.Dead")){SetBrace(false);return;}
            for(int i=0;i<2;i++)if(reloadAt[i]>=0&&actor.Model.Time>=reloadAt[i]){reloadAt[i]=-1;if(Mode!=i+1)StartReload(i+1);}
            actor.Model.Attributes.SetBase("Health",actor.Model.Attributes.GetBase("Health")+actor.Model.Attributes.Get("HealthRegen")*Time.deltaTime);
            bool machineReload=Machine.Reloading;Machine.Tick(Time.deltaTime);Shotgun.Tick(Time.deltaTime);if(machineReload&&!Machine.Reloading&&Book.Rank(WarriorCard.MGMagazine)==3)reloadFragment=true;
            PoseLeft=Mathf.Max(0,PoseLeft-Time.deltaTime);if(Time.time-lastShot>.3f)heat=Mathf.Max(0,heat-Time.deltaTime*1.2f);SpreadRadius=Mathf.MoveTowards(SpreadRadius,Mathf.Lerp(8,MaximumSpread,heat),Time.deltaTime*80);
            int cap=GunnerRules.BarrelCapacity(Book);if(Charges<cap){recharge+=Time.deltaTime;float interval=GunnerRules.BarrelRecharge(Book,CDR);while(recharge>=interval&&Charges<cap){recharge-=interval;Charges++;}ChargeProgress=recharge/interval;}else{recharge=0;ChargeProgress=0;}
        }
        private void Fire(bool special)
        {
            PoseLeft=Mode==3?.4f:.16f;
            if(Mode==3){if(PlaceBarrel(special)){nextShot[2]=actor.Model.Time+.45;actionReady=actor.Model.Time+.2;int generation=++toolGeneration;StartCoroutine(ReturnGun(generation,special));}return;}
            int weapon=Mode;var mag=weapon==1?Machine:Shotgun;
            if(weapon==2&&special)
            {
                specialReady=actor.Model.Time+SpecialDuration;actionReady=actor.Model.Time+.18;
                bool loaded=!mag.Reloading&&mag.Ammo>0;
                if(!actor.Model.Tags.Has("State.Rooted")){var movement=GetComponent<PlayerController25D>();var direction=movement&&movement.InputDirection.sqrMagnitude>.01f?movement.InputDirection:-Aim;GunnerRecoil.Kick(this,direction,1.85f,.28f);UnitPhasing.Begin(actor,.3f);}
                if(Book.Rank(WarriorCard.SGRecoil)==3)extraCore=true;
                if(!loaded){if(mag.Ammo==0)StartReload(2);return;}
            }
            bool last=mag.Ammo==1;mag.Consume(1);Shots++;
            float roll=last&&Book.Has(SpecialCard.LastRound)?-1:UnityEngine.Random.value;float multiplier=last&&Book.Has(SpecialCard.LastRound)?2.5f:1;
            var cast=new GunnerShot(this,roll,weapon==2&&Book.Has(SpecialCard.GunSG),weapon,transform.position,multiplier);
            if(weapon==1)
            {
                heat=Mathf.Min(1,heat+.08f);lastShot=Time.time;float rate=(special?1.2f:1)*(Book.Has(SpecialCard.HotBarrel)?1+.25f*heat:1);
                nextShot[0]=actor.Model.Time+Mathf.Max(.04f,GunnerRules.Interval(Book,1)/rate);actionReady=actor.Model.Time+.025;
                GunnerBullet.Spawn(this,cast,SpreadDirection(),12,GunnerRules.MachineDamage*Attack*multiplier,1);
            }
            else
            {
                if(!special){nextShot[1]=actor.Model.Time+.9;actionReady=actor.Model.Time+.12;}
                float damage=GunnerRules.ShotgunDamage*Attack*multiplier;int pierce=Book.Rank(WarriorCard.SGPellets)==3?4:3;
                if(special)
                {
                    for(int i=0;i<8;i++)GunnerBullet.Spawn(this,cast,Quaternion.AngleAxis((i-3.5f)*5,Vector3.up)*Aim,7,damage,pierce);
                    Shockwave(cast,3*Attack*multiplier);
                }
                else
                {
                    int cores=(Book.Has(SpecialCard.GunSG)?3:2)+(extraCore?1:0);extraCore=false;
                    for(int i=0;i<cores;i++)GunnerBullet.Spawn(this,cast,Quaternion.AngleAxis((i-(cores-1)*.5f)*2.4f,Vector3.up)*Aim,7,damage*1.25f,pierce);
                    int n=4+Book.Rank(WarriorCard.SGPellets);for(int i=0;i<n;i++)GunnerBullet.Spawn(this,cast,Quaternion.AngleAxis((i-(n-1)*.5f)*5.5f,Vector3.up)*Aim,7,damage,pierce);
                    GunnerRecoil.Kick(this,-Aim,.65f,.18f);
                }
            }
            GunnerInkFX.Flash(transform.position+Vector3.up*1.05f+Aim*.65f,Aim,weapon==2?1.55f:1);GameAudio.Play(weapon==1?CombatSound.MachineGun:CombatSound.Shotgun,transform.position,weapon==1?.55f:.95f);
            if(mag.Ammo==0){StartReload(weapon);SetBrace(false);}
        }
        private IEnumerator ReturnGun(int generation,bool right){yield return new WaitForSeconds(.25f);if(this&&Mode==3&&generation==toolGeneration&&!actor.Model.Tags.Has("State.Dead")){SelectMode(lastGun,false);SuppressRight=right;}}
        private Vector3 SpreadDirection()
        {
            if(!Camera.main)return Aim;var world=new Vector3(TargetPoint.x,transform.position.y+1.05f,TargetPoint.z);var centre=Camera.main.WorldToScreenPoint(world);float scale=Mathf.Sqrt((float)Screen.width/1440*Screen.height/900);LastSampleOffset=UnityEngine.Random.insideUnitCircle*SpreadRadius;
            var ray=Camera.main.ScreenPointToRay(new Vector3(centre.x+LastSampleOffset.x*scale,centre.y+LastSampleOffset.y*scale,0));if(new Plane(Vector3.up,world).Raycast(ray,out float t)){var d=ray.GetPoint(t)-(transform.position+Vector3.up*1.05f);d.y=0;if(d.sqrMagnitude>.001f)return d.normalized;}return Aim;
        }
        internal void EffectiveHit(GunnerShot shot,AbilitySystemComponent victim,Vector3 point,Vector3 direction)
        {
            if(shot.Weapon==1)
            {
                mgQualification=Mathf.Min(8,mgQualification+1);fragmentHits++;bool proc=fragmentHits>=GunnerRules.FragmentThreshold(Book)||reloadFragment;
                if(proc){fragmentHits=0;reloadFragment=false;Fragment(shot,victim,point,direction);}
            }
            if(shot.Weapon==2&&shot.FirstTriggerHit)sgQualification=1;
            if(Book.Has(SpecialCard.BorrowShot)&&(shot.Weapon==1||shot.FirstTriggerHit))
            {
                if(actor.Model.Time-borrowWindow>=1){borrowWindow=actor.Model.Time;borrowSpent=0;}
                var other=shot.Weapon==1?Shotgun:Machine;float credit=Mathf.Min(.4f-borrowSpent,shot.Weapon==1?.04f:.3f);if(credit>0)borrowSpent+=other.Accelerate(credit);
            }
        }
        private void Buff(string id,float seconds){actor.Model.RemoveEffectsWithTag("Buff.Gunner."+id);actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Gunner."+id,Duration=EffectDuration.Timed,DurationSeconds=seconds,GrantedTags=new[]{"Buff.Gunner."+id}},actor.Model);}
        private void BuffSpeed(string id,float scale,float seconds){actor.Model.RemoveEffectsWithTag("Buff.Gunner."+id);actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Gunner."+id,Duration=EffectDuration.Timed,DurationSeconds=seconds,GrantedTags=new[]{"Buff.Gunner."+id},Modifiers=new[]{new GameplayModifier("MoveSpeed",ModifierOperation.Multiply,scale)}},actor.Model);}
        private void OnDisable(){if(actor&&actor.Model!=null)SetBrace(false);toolGeneration++;}
    }
    public sealed class GunnerShot
    {
        public readonly GunnerCombat Owner;public readonly float Roll;public readonly int Weapon;public readonly Vector3 Origin;public readonly int Id;public readonly float Power;
        private readonly Dictionary<AbilitySystemComponent,int> hits=new Dictionary<AbilitySystemComponent,int>();private readonly bool refund;private bool refunded,effective;private static int sequence;
        public bool FirstTriggerHit{get;private set;}
        public GunnerShot(GunnerCombat owner,float roll,bool refund,int weapon=0,Vector3? origin=null,float power=1){Power=power;Owner=owner;Roll=roll;this.refund=refund;Weapon=weapon;Origin=origin??owner.transform.position;Id=++sequence;}
        public float Scale(AbilitySystemComponent victim){hits.TryGetValue(victim,out int n);hits[victim]=n+1;return n==0?1:GunnerRules.ShotgunRepeatHit;}
        public void Hit(AbilitySystemComponent victim,Vector3 point,Vector3 direction){FirstTriggerHit=!effective;effective=true;Owner.EffectiveHit(this,victim,point,direction);}
        public void Killed(){if(refund&&!refunded){Owner.Shotgun.Refund();Owner.Shotgun.CancelReload();refunded=true;}}
    }
}
