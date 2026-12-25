using System;
using System.Collections;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(10)]
    public sealed class SpiderBossCombat:MonoBehaviour
    {
        public static readonly string[] Ids={"Boss.MoonLines","Boss.MoonRings","Boss.SilkMarks","Boss.ScytheSweep"};
        public bool autoTick=true;public int Phase{get;private set;}=1;public int CastsStarted{get;private set;}public int ShotsFired{get;private set;}public int Transitions{get;private set;}
        public bool Executing{get;private set;}public int ActivePattern{get;private set;}=-1;public float AssaultAge{get;private set;}
        public bool WarningVisible=>warning&&warning.activeInHierarchy;public double ReadyAt=>readyAt;
        private AbilitySystemComponent actor,player;private BossEncounter boss;private SpiderBossPaper paper;private GameplayAbilityAsset[] assets;private GameObject warning;private BossAssaultInk ritual;
        private Vector3 lockedAim=Vector3.back,lockedPoint;private Vector3[] silk;private double readyAt;private int cursor;private bool cleaning;private EffectHandle assaultState;
        public void Initialize(AbilitySystemComponent owner)
        {
            actor=owner;boss=GetComponent<BossEncounter>();paper=GetComponent<SpiderBossPaper>();player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);
            var template=Resources.Load<GameplayAbilityAsset>("Gameplay/Abilities/EnemyEmberBolt");assets=new GameplayAbilityAsset[4];float[] casts={.75f,.8f,.85f,.9f},power={13,12,18,22};
            for(int i=0;i<4;i++)
            {
                var a=Instantiate(template);a.name=Ids[i];a.abilityId=Ids[i];a.displayName=new[]{"八足裂地·连射","蚀月弹环·轮舞","缚丝落印·连锁","镰足回旋·三连"}[i];
                a.energyCost=0;a.castTime=casts[i];a.cooldown=5;a.power=power[i];a.attackCoefficient=0;a.range=55;a.projectileSpeed=i==1?7:11;a.cueColor=i==1?new Color(.74f,.53f,.58f):new Color(.94f,.88f,.73f);
                a.blockedTags=new[]{"State.Dead","State.Casting","State.PhaseTransition","State.BossAssault"};a.cancelOnTags=new[]{"State.Dead"};a.targetEffects=Array.Empty<GameplayEffectAsset>();a.selfEffects=Array.Empty<GameplayEffectAsset>();assets[i]=a;
            }
            actor.ReplaceAbilities(assets);actor.Model.AbilityEnded+=Ended;actor.Model.Attributes.Changed+=Changed;readyAt=actor.Model.Time+1.5;
        }
        public bool Owns(string id)=>Array.IndexOf(Ids,id)>=0;
        private void Update(){if(autoTick)Tick();}
        public void Tick()
        {
            if(!actor||actor.Model==null||!player||PlayerProgression.ChoiceOpen||Time.deltaTime<=0||Time.timeScale<=0||actor.Model.Tags.Has("State.Dead"))return;
            UpdatePhase();if(Executing||actor.Model.Time<readyAt||actor.Model.Tags.Has("State.Casting")||player.Model.Tags.Has("State.Dead"))return;
            for(int n=0;n<4;n++){int i=(cursor+n)%4;if(TryCast(i)){cursor=(i+1)%4;return;}}
        }
        public bool TryCast(int index)
        {
            if(index<0||index>=4||Executing||!actor||actor.Model==null||!player||actor.Model.Time<readyAt||actor.Model.Tags.Has("State.Dead"))return false;
            lockedPoint=player.transform.position;lockedPoint.y=0;lockedAim=lockedPoint-boss.Center;lockedAim.y=0;if(lockedAim.sqrMagnitude<.01f)lockedAim=Vector3.back;lockedAim.Normalize();
            var result=actor.TryActivate(Ids[index],null,new AbilityTargetData(lockedPoint,lockedAim));if(!result.Succeeded)return false;
            CastsStarted++;Prepare(index);paper.ShowPose(index==2?SpiderBossPose.Silk:index==3?SpiderBossPose.Windup:SpiderBossPose.Cast,assets[index].castTime+.3f);return true;
        }
        private void Prepare(int index)
        {
            ClearWarning();warning=new GameObject("Spider locked cast warning");warning.transform.SetParent(transform,false);
            if(index==2)
            {
                var move=player.LastMoveDirection;move.y=0;if(move.sqrMagnitude<.01f)move=Vector3.forward;silk=new Vector3[3];
                for(int n=0;n<3;n++){var p=lockedPoint+move.normalized*((n-1)*3.2f);p=ClampMark(p);silk[n]=p;CircleWarning(p,2.7f+Phase*.2f);}
            }
            else if(index==0){for(int n=0;n<7;n++)Ray(Quaternion.AngleAxis((n-3)*13,Vector3.up)*lockedAim,35);}
            else if(index==1){var gap=Quaternion.AngleAxis(90,Vector3.up)*lockedAim;Ray(Quaternion.AngleAxis(-30,Vector3.up)*gap,30);Ray(Quaternion.AngleAxis(30,Vector3.up)*gap,30);}
            else{float reach=13+Phase;Ray(Quaternion.AngleAxis(-110,Vector3.up)*lockedAim,reach);Ray(Quaternion.AngleAxis(110,Vector3.up)*lockedAim,reach);var arc=Line("Broad scythe footprint",65,.16f);for(int i=0;i<65;i++)arc.SetPosition(i,boss.Center+Quaternion.AngleAxis(-110+220*i/64f,Vector3.up)*lockedAim*reach+Vector3.up*.06f);}
        }
        private Vector3 ClampMark(Vector3 point){var bounds=GetComponent<BossArenaController>().Bounds;point.y=0;point.x=bounds.ClampX(point.x,2.8f);point.z=bounds.ClampZ(point.z,2.8f);return point;}
        private LineRenderer Line(string label,int count,float width){var line=InkCombatStyle.Line(warning.transform,label,new Color(.94f,.39f,.19f,.94f),width,count);line.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");return line;}
        private void CircleWarning(Vector3 point,float reach){var circle=Line("Locked broad silk circle",65,.14f);for(int i=0;i<65;i++)circle.SetPosition(i,point+Quaternion.AngleAxis(i/64f*360,Vector3.up)*Vector3.forward*reach+Vector3.up*.06f);}
        private void Ray(Vector3 direction,float reach)
        {
            var bounds=GetComponent<BossArenaController>().Bounds;float x=Mathf.Abs(direction.x)>.001f?(direction.x>0?bounds.MaxX-boss.Center.x:bounds.MinX-boss.Center.x)/direction.x:999;
            float z=Mathf.Abs(direction.z)>.001f?(direction.z>0?bounds.MaxZ-boss.Center.z:bounds.MinZ-boss.Center.z)/direction.z:999;
            var line=Line("Heavy danger ray",2,.14f);line.SetPosition(0,boss.Center+Vector3.up*.06f);line.SetPosition(1,boss.Center+direction*Mathf.Min(reach,Mathf.Min(x,z))*.98f+Vector3.up*.06f);
        }
        public void Release(string id,Vector3 direction,float damage)
        {
            int index=Array.IndexOf(Ids,id);if(index<0||actor.Model.Tags.Has("State.Dead")||Executing)return;
            ClearWarning();StartCoroutine(Assault(index,direction.normalized,damage));
        }
        private IEnumerator Assault(int index,Vector3 aim,float damage)
        {
            Executing=true;ActivePattern=index;AssaultAge=0;double start=actor.Model.Time;
            assaultState=actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Boss.SustainedAssault",Duration=EffectDuration.Infinite,GrantedTags=new[]{"State.BossAssault"}},actor.Model);
            ritual=BossAssaultInk.Spawn(actor,index,boss.Center,aim);paper.ShowPose(index==2?SpiderBossPose.Silk:index==3?SpiderBossPose.Windup:SpiderBossPose.Cast,5);
            int waves=index==0?10+Phase*2:index==1?6+Phase:index==2?5:3;
            for(int wave=0;wave<waves;wave++)
            {
                if(!actor||actor.Model==null||actor.Model.Tags.Has("State.Dead"))break;
                if(index==0)
                {
                    int count=5+Phase*2;float sway=Mathf.Sin(wave*.65f)*28;
                    for(int i=0;i<count;i++)Fire(assets[0],Quaternion.AngleAxis((i-(count-1)*.5f)*13+sway,Vector3.up)*aim,damage);
                    BossAttackAccent.Spawn(boss.Center+Vector3.up*.15f,2.2f);
                }
                else if(index==1)
                {
                    int count=24+Phase*6;var gap=Quaternion.AngleAxis(90+wave*17,Vector3.up)*aim;
                    for(int i=0;i<count;i++){var d=Quaternion.AngleAxis(360f*i/count+wave*6,Vector3.up)*Vector3.forward;if(Vector3.Angle(d,gap)>=30)Fire(assets[1],d,damage);}
                    WarriorRingEffect.Spawn(boss.Center,3.6f+wave*.2f,InkCombatStyle.Bone);
                }
                else if(index==2)
                {
                    Vector3[] points=silk;
                    if(wave>0){var target=player.transform.position;target.y=0;var move=player.LastMoveDirection;move.y=0;if(move.sqrMagnitude<.01f)move=Vector3.right;var side=Vector3.Cross(Vector3.up,move.normalized);points=new[]{ClampMark(target+move.normalized*.65f),ClampMark(target+side*3.7f),ClampMark(target-side*3.7f)};}
                    for(int i=0;i<points.Length;i++)BossThreat.Spawn(actor,BossThreat.Shape.Circle,points[i],aim,2.7f+Phase*.2f,wave==0?.14f:.72f,damage);
                    BossAttackAccent.Spawn(boss.Center+Vector3.up*.15f,2.6f);
                }
                else
                {
                    var direction=Quaternion.AngleAxis(wave==1?95:wave==2?-60:0,Vector3.up)*aim;
                    BossThreat.Spawn(actor,BossThreat.Shape.Sweep,boss.Center,direction,13+Phase,0,damage,Phase==3?.75f:.9f);
                    BossAttackAccent.Spawn(boss.Center+Vector3.up*.15f,4);
                }
                if(wave%2==0)GameAudio.Play(CombatSound.Arc,boss.Center,.4f);
                yield return new WaitForSeconds(index==0?.24f:index==1?.42f:index==2?.72f:1.05f);
                AssaultAge=(float)(actor.Model.Time-start);
            }
            if(actor&&actor.Model!=null){actor.Model.RemoveEffect(assaultState);readyAt=actor.Model.Time+(Phase==3?.10:.18);}
            if(ritual)ritual.Finish();ritual=null;Executing=false;ActivePattern=-1;assaultState=default;
        }
        private void Fire(GameplayAbilityAsset asset,Vector3 direction,float damage)
        {
            asset.projectileSpeed=(asset.abilityId==Ids[1]?6.5f:10)+Phase*.8f;var shot=GASProjectile.Spawn(actor,asset,direction,damage);
            if(shot){ShotsFired++;shot.gameObject.AddComponent<BossProjectileInk>();}
        }
        private void Changed(string name,float before,float after){if(name!="Health")return;if(after<=0){Cleanup();return;}if(autoTick)UpdatePhase();}
        public void UpdatePhase()
        {
            int phase=SpiderBossRules.Phase(actor.Model.Attributes.Get("Health"),actor.Model.Attributes.Get("MaxHealth"));if(phase<=Phase)return;
            Phase=phase;Transitions++;actor.Model.CancelAll();Cleanup();
            actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Boss.PhaseBuffer",Duration=EffectDuration.Timed,DurationSeconds=1.2f,GrantedTags=new[]{"State.Invulnerable","State.PhaseTransition"}},actor.Model);
            readyAt=actor.Model.Time+1.25;paper.ShowPose(SpiderBossPose.Enraged,1.2f);var gap=Quaternion.AngleAxis(90,Vector3.up)*lockedAim;var bounds=GetComponent<BossArenaController>().Bounds;float radius=0;
            foreach(float x in new[]{bounds.MinX,bounds.MaxX})foreach(float z in new[]{bounds.MinZ,bounds.MaxZ})radius=Mathf.Max(radius,Vector3.Distance(boss.Center,new Vector3(x,0,z))+1);
            for(int i=0;i<3;i++)BossThreat.Spawn(actor,BossThreat.Shape.Pulse,boss.Center,gap,radius,.7f+i*.6f,16+2*Phase);
            BossAttackAccent.Spawn(boss.Center+Vector3.up*.15f,5);GameAudio.Play(CombatSound.Ultimate,boss.Center,.55f);
        }
        private void Ended(AbilityActivation activation){ClearWarning();if(activation.State!=ActivationState.Completed)readyAt=Math.Max(readyAt,actor.Model.Time+.18);}
        private void ClearWarning(){if(warning){warning.SetActive(false);Destroy(warning);}warning=null;}
        private void ClearThreats(){BossThreat.Clear(actor);foreach(var shot in UnityEngine.Object.FindObjectsByType<GASProjectile>())if(shot.Owner==actor){shot.gameObject.SetActive(false);Destroy(shot.gameObject);}}
        public void Cleanup()
        {
            if(cleaning)return;cleaning=true;StopAllCoroutines();ClearWarning();if(actor){ClearThreats();if(actor.Model!=null)actor.Model.RemoveEffect(assaultState);}
            foreach(var fx in UnityEngine.Object.FindObjectsByType<BossAssaultInk>())if(fx.Owner==actor){fx.gameObject.SetActive(false);Destroy(fx.gameObject);}
            ritual=null;Executing=false;ActivePattern=-1;assaultState=default;cleaning=false;
        }
        private void OnDisable(){Cleanup();}
        private void OnDestroy(){if(actor&&actor.Model!=null){actor.Model.AbilityEnded-=Ended;actor.Model.Attributes.Changed-=Changed;}if(assets!=null)foreach(var asset in assets)if(asset)Destroy(asset);}
    }
}
