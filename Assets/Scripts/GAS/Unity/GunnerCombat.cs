using System;using System.Collections;using System.Collections.Generic;using UnityEngine;using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed class GunnerCombat:MonoBehaviour
    {
        public const string PrimaryId="Gunner.Primary",SpecialId="Gunner.Special",UltimateId="Gunner.Artillery";
        public int Mode{get;private set;}=1;public Vector3 Aim{get;private set;}=Vector3.back;public Vector3 TargetPoint{get;private set;}
        public GunMagazine Machine{get;private set;}=new GunMagazine(40);public GunMagazine Shotgun{get;private set;}=new GunMagazine(4);
        public int Charges{get;private set;}=3;public float ChargeProgress{get;private set;}public int Shots{get;private set;}public int Explosions{get;private set;}public int Shells{get;private set;}
        public float SpreadRadius{get;private set;}=8;public float MaximumSpread=>Braced?24:52;public Vector2 LastSampleOffset{get;private set;}public float PoseLeft{get;private set;}public bool Braced{get;private set;}public float ArtilleryRemaining=> (float)actor.Model.CooldownRemaining(UltimateId);
        public WarriorLoadout Book=>GetComponent<PlayerProgression>().Book;public float Attack=>actor.Model.Attributes.Get("Attack");public AbilitySystemComponent Actor=>actor;
        private AbilitySystemComponent actor;private readonly double[] nextShot=new double[3];private float heat,lastShot=-100,recharge;private int rounds,barrelKills;private bool boostMG,boostSG;private EffectHandle brace;
        private void Awake()
        {
            actor=GetComponent<AbilitySystemComponent>();actor.ReplaceAbilities(Array.Empty<GameplayAbilityAsset>());
            actor.Model.Grant(new GameplayAbilityDefinition{Id=PrimaryId,BlockedTags=new[]{"State.Dead","State.Stunned"},ValidateTarget=c=>CanFire(false),Execute=c=>Fire(false)});
            actor.Model.Grant(new GameplayAbilityDefinition{Id=SpecialId,BlockedTags=new[]{"State.Dead","State.Stunned"},ValidateTarget=c=>CanFire(true),Execute=c=>Fire(true)});
            actor.Model.Grant(new GameplayAbilityDefinition{Id=UltimateId,BlockedTags=new[]{"State.Dead","State.Stunned"},CooldownSeconds=35,ValidateTarget=c=>!Blocked,Execute=c=>StartCoroutine(Barrage(TargetPoint))});
        }
        public bool Blocked=>Time.timeScale<=0||PlayerProgression.ChoiceOpen||CharacterSelection.IsOpen||VictoryScreen.IsOpen||actor.Model.Tags.Has("State.Dead")||actor.Model.Tags.Has("State.Stunned");
        public void Select(int mode){if(mode<1||mode>3)return;Mode=mode;SetBrace(false);GetComponent<WarriorCombatController>().SelectSkill(mode);}
        public void SetAim(Vector3 aim,Vector3 point){aim.y=0;if(aim.sqrMagnitude>.001f)Aim=aim.normalized;TargetPoint=point;TargetPoint=new Vector3(TargetPoint.x,0,TargetPoint.z);}
        public bool TryFire(bool special=false)=>!Blocked&&actor.Model.TryActivate(special?SpecialId:PrimaryId).Succeeded;
        public bool TryUltimate(){foreach(var a in actor.Model.Abilities)if(a.Definition.Id==UltimateId)a.Definition.CooldownSeconds=35*(1-actor.Model.Attributes.Get("CooldownReduction"));return !Blocked&&actor.Model.TryActivate(UltimateId).Succeeded;}
        private bool CanFire(bool special)
        {
            if(Blocked||actor.Model.Time<nextShot[Mode-1])return false;if(Mode==3)return Charges>0&&TryBarrelPoint(special,out _);var mag=Mode==1?Machine:Shotgun;
            int cost=special?2:1;if(mag.Ammo<cost&&!mag.Reloading)Reload();return !mag.Reloading&&mag.Ammo>=cost;
        }
        public void Reload()
        {
            if(Mode==3||Blocked)return;var mag=Mode==1?Machine:Shotgun;if(mag.BeginReload(GunnerRules.Reload(Book,Mode))&&Book.Has(SpecialCard.EmptySprint))BuffSpeed("EmptySprint",1.35f,1.5f);
        }
        public void SetBrace(bool value)
        {
            value=value&&Mode==1&&!Machine.Reloading&&!Blocked;if(value==Braced)return;Braced=value;
            if(brace.IsValid)actor.Model.RemoveEffect(brace);brace=default;
            if(value)brace=actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Gunner.Brace",Duration=EffectDuration.Infinite,Modifiers=new[]{new GameplayModifier("MoveSpeed",ModifierOperation.Multiply,.6f)}},actor.Model);
        }
        private void Update()
        {
            if(Time.deltaTime<=0||PlayerProgression.ChoiceOpen||CharacterSelection.IsOpen)return;
            Machine.Resize(GunnerRules.Magazine(Book,1));Shotgun.Resize(GunnerRules.Magazine(Book,2));
            if(actor.Model.Tags.Has("State.Dead")){SetBrace(false);return;}
            actor.Model.Attributes.SetBase("Health",actor.Model.Attributes.GetBase("Health")+actor.Model.Attributes.Get("HealthRegen")*Time.deltaTime);Machine.Tick(Time.deltaTime);Shotgun.Tick(Time.deltaTime);PoseLeft=Mathf.Max(0,PoseLeft-Time.deltaTime);
            if(Time.time-lastShot>.3f)heat=Mathf.Max(0,heat-Time.deltaTime*1.2f);
            SpreadRadius=Mathf.MoveTowards(SpreadRadius,Mathf.Lerp(8,MaximumSpread,heat),Time.deltaTime*80);
            int cap=GunnerRules.BarrelCapacity(Book);if(Charges<cap){recharge+=Time.deltaTime;float interval=GunnerRules.BarrelRecharge(Book,actor.Model.Attributes.Get("CooldownReduction"));while(recharge>=interval&&Charges<cap){recharge-=interval;Charges++;}ChargeProgress=recharge/interval;}else{recharge=0;ChargeProgress=0;}
        }
        private void Fire(bool special)
        {
            PoseLeft=Mode==3?.4f:.16f;
            if(Mode==3){PlaceBarrel(special);nextShot[2]=actor.Model.Time+.45;return;}
            var mag=Mode==1?Machine:Shotgun;int cost=special?2:1;bool last=mag.Ammo==cost;mag.Consume(cost);Shots++;if(Mode==1)rounds++;if(Mode==1){heat=Mathf.Min(1,heat+.08f);lastShot=Time.time;}
            float rate=Mode==1?(special?1.35f:1)*(Book.Has(SpecialCard.HotBarrel)?1+.25f*heat:1):1;
            nextShot[Mode-1]=actor.Model.Time+Mathf.Max(.04f,GunnerRules.Interval(Book,Mode)/rate);
            float roll=last&&Book.Has(SpecialCard.LastRound)?0:UnityEngine.Random.value;float multiplier=last&&Book.Has(SpecialCard.LastRound)?2.5f:1;
            var cast=new GunnerShot(this,roll,Mode==2&&Book.Has(SpecialCard.GunSG));
            if(Mode==1)
            {
                float damage=GunnerRules.MachineDamage*Attack*(1+.08f*Book.Rank(WarriorCard.MGMechanism))*multiplier;
                if(boostMG){damage*=1.2f;}if(Book.Has(SpecialCard.GunMG)&&rounds%10==0)damage*=3;
                var d=SpreadDirection();
                GunnerBullet.Spawn(this,cast,d,12,damage,1);if(boostMG&&rounds%5==0)boostMG=false;
            }
            else
            {
                int n=(special?10:6)+Book.Rank(WarriorCard.SGPellets);float damage=GunnerRules.ShotgunDamage*Attack*(1+.15f*Book.Rank(WarriorCard.SGRecoil))*multiplier*(boostSG?1.3f:1);boostSG=false;
                int layers=Book.Has(SpecialCard.GunSG)?2:1;for(int layer=0;layer<layers;layer++)for(int i=0;i<n;i++){float angle=(i-(n-1)*.5f)*(special?5:4)*(layer==1?1.25f:1);GunnerBullet.Spawn(this,cast,Quaternion.AngleAxis(angle,Vector3.up)*Aim,GunnerRules.ShotgunReach,damage/(layers==2?1.5f:1),3+(Book.Rank(WarriorCard.SGPellets)==3?1:0));}
                GunnerRecoil.Kick(this,-Aim,special?1.85f:1.15f,special?.28f:.22f);
                if(Book.Rank(WarriorCard.SGRecoil)==3)BuffSpeed("RecoilStride",1.2f,.8f);
            }
            GunnerInkFX.Flash(transform.position+Vector3.up*1.05f+Aim*.65f,Aim,Mode==2?1.55f:1);GameAudio.Play(Mode==1?CombatSound.MachineGun:CombatSound.Shotgun,transform.position,Mode==1?.55f:.95f);
            if(mag.Ammo==0){mag.BeginReload(GunnerRules.Reload(Book,Mode));if(Book.Has(SpecialCard.EmptySprint))BuffSpeed("EmptySprint",1.35f,1.5f);SetBrace(false);}
        }
        private Vector3 SpreadDirection()
        {
            if(!Camera.main)return Aim;var world=new Vector3(TargetPoint.x,transform.position.y+1.05f,TargetPoint.z);var centre=Camera.main.WorldToScreenPoint(world);float scale=Mathf.Sqrt((float)Screen.width/1440*Screen.height/900);LastSampleOffset=UnityEngine.Random.insideUnitCircle*SpreadRadius;
            var ray=Camera.main.ScreenPointToRay(new Vector3(centre.x+LastSampleOffset.x*scale,centre.y+LastSampleOffset.y*scale,0));float t;if(new Plane(Vector3.up,world).Raycast(ray,out t)){var d=ray.GetPoint(t)-(transform.position+Vector3.up*1.05f);d.y=0;if(d.sqrMagnitude>.001f)return d.normalized;}return Aim;
        }
        private bool TryBarrelPoint(bool thrown,out Vector3 point)
        {
            Vector3 delta=TargetPoint-transform.position;delta.y=0;float distance=Mathf.Clamp(delta.magnitude,1.2f,thrown?8:3.5f);var direction=delta.sqrMagnitude>.01f?delta.normalized:Aim;
            foreach(var wall in Physics.RaycastAll(transform.position+Vector3.up*.7f,direction,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(!wall.collider.GetComponentInParent<AbilitySystemComponent>()&&!(thrown&&wall.collider.GetComponentInParent<GunnerBarrel>()))distance=Mathf.Min(distance,Mathf.Max(0,wall.distance-.7f));
            point=transform.position+direction*distance;point.y=0;
            return GunnerBarrel.FindClearPoint(this,point,transform.position,thrown?8:3.5f,out point);
        }
        private void PlaceBarrel(bool thrown)
        {
            if(!TryBarrelPoint(thrown,out var point))return;var created=GunnerBarrel.Spawn(this,point,thrown);if(!created)return;Charges--;
            var list=new List<GunnerBarrel>();foreach(var b in FindObjectsByType<GunnerBarrel>())if(b.Owner==this&&!b.Exploded&&b!=created)list.Add(b);
            int max=6+new[]{0,1,2,4}[Book.Rank(WarriorCard.BarrelStock)];if(list.Count>=max){list.Sort((a,b)=>a.Born.CompareTo(b.Born));Destroy(list[0].gameObject);}
            GameAudio.Play(CombatSound.Dash,point,.2f);
        }
        public void RefundBarrel(){Charges=Mathf.Min(GunnerRules.BarrelCapacity(Book),Charges+1);}
        public float Damage(AbilitySystemComponent enemy,float damage,bool skill=false,float? roll=null,bool barrel=false,int weapon=0)
        {
            if(!enemy||enemy.Model==null||enemy.Model.Tags.Has("State.Dead"))return 0;
            bool alive=true;float distance=Vector3.Distance(transform.position,enemy.transform.position);
            if(Book.Has(SpecialCard.DangerDistance)&&distance<=3)damage*=1.3f;
            if(weapon==1&&Book.Rank(WarriorCard.MGMechanism)==3){if(chainTarget==enemy)chainHits=Mathf.Min(10,chainHits+1);else{chainTarget=enemy;chainHits=1;}damage*=1+.02f*chainHits;}
            float dealt=WarriorDamage.Deal(actor,enemy,damage,!skill||Book.Has(SpecialCard.JeweledGauntlet),roll,"Damage.Physical.Gunner");
            if(dealt>0&&Book.Has(SpecialCard.DangerDistance)&&distance>=7)actor.Model.Attributes.SetBase("Health",actor.Model.Attributes.GetBase("Health")+dealt*.08f);
            if(alive&&enemy.Model.Tags.Has("State.Dead")){if(Book.Has(SpecialCard.BorrowShot)){if(weapon==1)boostSG=true;if(weapon==2)boostMG=true;}if(barrel)lastExplosionKills++;}
            return dealt;
        }
        private AbilitySystemComponent chainTarget;private int chainHits,lastExplosionKills;
        public void Explode(Vector3 point,float damage,float radius,int depth,bool terminal=false)
        {
            Explosions++;lastExplosionKills=0;GunnerInkFX.Blast(point,radius);float roll=UnityEngine.Random.value;
            foreach(var e in AbilitySystemComponent.Actors.ToArray())if(e&&!e.isPlayer&&e.Model!=null&&!e.Model.Tags.Has("State.Dead")){var d=e.transform.position-point;d.y=0;if(CombatHurtVolume.Circle(e,point,radius)&&CombatHurtVolume.Visible(e,point))Damage(e,damage,true,roll,true);}
            if(Book.Has(SpecialCard.PowderRecycle)){barrelKills+=Mathf.Min(4,lastExplosionKills);if(barrelKills>=8){barrelKills-=8;Charges=Mathf.Min(GunnerRules.BarrelCapacity(Book),Charges+1);}}
            bool linked=false;foreach(var b in FindObjectsByType<GunnerBarrel>())if(b.Owner==this&&!b.Exploded&&!b.Ignited&&Vector3.Distance(b.transform.position,point)<=radius){b.Ignite(depth+1,true);linked=true;}
            if(!linked&&Book.Has(SpecialCard.GunBarrel)&&!terminal)StartCoroutine(Finale(point,radius,damage));
        }
        private IEnumerator Finale(Vector3 point,float radius,float damage){yield return new WaitForSeconds(.16f);if(this&&!actor.Model.Tags.Has("State.Dead"))Explode(point,damage*.5f,radius*1.25f,0,true);}
        private IEnumerator Barrage(Vector3 point)
        {
            Vector3 delta=point-transform.position;delta.y=0;if(delta.magnitude>10)point=transform.position+delta.normalized*10;point.y=0;int rank=Book.Rank(WarriorCard.ArtilleryDuration);float duration=5+rank,calibration=0;
            GunnerInkFX.Zone(point,4.5f,duration);
            for(int i=0;i<(5+rank)*3;i++)
            {
                if(!this||actor.Model.Tags.Has("State.Dead"))yield break;
                var offset=UnityEngine.Random.insideUnitCircle*4.1f;Vector3 hit=point+new Vector3(offset.x,0,offset.y);
                if(i%3==0||Book.Has(SpecialCard.ArtilleryCalibration))
                {
                    AbilitySystemComponent best=null;float score=-1;foreach(var e in AbilitySystemComponent.Actors)if(e&&!e.isPlayer&&e.Model!=null&&!e.Model.Tags.Has("State.Dead")&&Vector3.Distance(e.transform.position,point)<4.5f){float hp=e.Model.Attributes.Get("Health");if(hp>score){score=hp;best=e;}}if(best){hit=best.transform.position;hit.y=0;}
                }
                float power=GunnerRules.ShellDamage*Attack*(1+.2f*Book.Rank(WarriorCard.ArtilleryPower))*(1+calibration);StartCoroutine(Shell(hit,power,Book.Rank(WarriorCard.ArtilleryPower)==3?1.875f:1.5f,.25f+.05f*rank));
                if(Book.Has(SpecialCard.ArtilleryCalibration))calibration=Mathf.Min(.3f,calibration+.02f);yield return new WaitForSeconds(1f/3);
            }
        }
        private IEnumerator Shell(Vector3 point,float damage,float radius,float slow)
        {
            GunnerInkFX.Zone(point,radius,.4f);GunnerInkFX.FallingShell(point);yield return new WaitForSeconds(.4f);if(!this||actor.Model.Tags.Has("State.Dead"))yield break;Shells++;GunnerInkFX.Blast(point,radius);
            float roll=UnityEngine.Random.value;foreach(var e in AbilitySystemComponent.Actors.ToArray())if(e&&!e.isPlayer&&e.Model!=null&&!e.Model.Tags.Has("State.Dead")){var d=e.transform.position-point;d.y=0;if(CombatHurtVolume.Circle(e,point,radius)&&CombatHurtVolume.Visible(e,point)){Damage(e,damage,true,roll);e.Model.RemoveEffectsWithTag("Debuff.GunnerSlow");e.Model.ApplyEffect(new GameplayEffectDefinition{Id="Gunner.ShellSlow",Duration=EffectDuration.Timed,DurationSeconds=1,GrantedTags=new[]{"Debuff.GunnerSlow"},Modifiers=new[]{new GameplayModifier("MoveSpeed",ModifierOperation.Multiply,1-slow)}},actor.Model);}}
            foreach(var b in FindObjectsByType<GunnerBarrel>())if(b.Owner==this&&Vector3.Distance(b.transform.position,point)<radius)b.Ignite(0,false);
        }
        private void BuffSpeed(string id,float scale,float seconds){actor.Model.RemoveEffectsWithTag("Buff.Gunner."+id);actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Gunner."+id,Duration=EffectDuration.Timed,DurationSeconds=seconds,GrantedTags=new[]{"Buff.Gunner."+id},Modifiers=new[]{new GameplayModifier("MoveSpeed",ModifierOperation.Multiply,scale)}},actor.Model);}
        private void OnDisable(){if(actor&&actor.Model!=null)SetBrace(false);}
    }
    public sealed class GunnerShot
    {
        public readonly GunnerCombat Owner;public readonly float Roll;private readonly Dictionary<AbilitySystemComponent,int> hits=new Dictionary<AbilitySystemComponent,int>();private readonly bool refund;private bool refunded;
        public GunnerShot(GunnerCombat owner,float roll,bool refund){Owner=owner;Roll=roll;this.refund=refund;}
        public float Scale(AbilitySystemComponent victim){hits.TryGetValue(victim,out int n);hits[victim]=n+1;return n==0?1:GunnerRules.ShotgunRepeatHit;}
        public void Killed(){if(refund&&!refunded){Owner.Shotgun.Refund();refunded=true;}}
    }
}
