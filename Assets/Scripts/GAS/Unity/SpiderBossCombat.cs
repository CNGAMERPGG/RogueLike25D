using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(10)]
    public sealed class SpiderBossCombat:MonoBehaviour
    {
        public static readonly string[] Ids={"Boss.MoonLines","Boss.MoonRings","Boss.SilkMarks","Boss.ScytheSweep"};
        public bool autoTick=true;public int Phase{get;private set;}=1;public int CastsStarted{get;private set;}public int ShotsFired{get;private set;}public int Transitions{get;private set;}
        public bool WarningVisible=>warning&&warning.activeInHierarchy;public double ReadyAt=>readyAt;
        private AbilitySystemComponent actor,player;private BossEncounter boss;private SpiderBossPaper paper;private GameplayAbilityAsset[] assets;private GameObject warning;private Vector3 lockedAim=Vector3.back,lockedPoint;private Vector3[] silk;private double readyAt;private int cursor;private bool cleaning;
        public void Initialize(AbilitySystemComponent owner)
        {
            actor=owner;boss=GetComponent<BossEncounter>();paper=GetComponent<SpiderBossPaper>();player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);var template=Resources.Load<GameplayAbilityAsset>("Gameplay/Abilities/EnemyEmberBolt");assets=new GameplayAbilityAsset[4];float[] casts={.9f,.85f,1,1.1f},cd={3.2f,4,4.5f,5.5f},power={13,12,18,22};
            for(int i=0;i<4;i++){var a=Instantiate(template);a.name=Ids[i];a.abilityId=Ids[i];a.displayName=new[]{"八足裂地","蚀月弹环","缚丝落印","镰足回旋"}[i];a.energyCost=0;a.castTime=casts[i];a.cooldown=cd[i];a.power=power[i];a.attackCoefficient=0;a.range=45;a.projectileSpeed=i==1?4.8f:8;a.cueColor=i==1?new Color(.7f,.55f,.62f):new Color(.91f,.85f,.71f);a.blockedTags=new[]{"State.Dead","State.Casting","State.PhaseTransition"};a.cancelOnTags=new[]{"State.Dead"};a.targetEffects=Array.Empty<GameplayEffectAsset>();a.selfEffects=Array.Empty<GameplayEffectAsset>();assets[i]=a;}
            actor.ReplaceAbilities(assets);actor.Model.AbilityEnded+=Ended;actor.Model.Attributes.Changed+=Changed;readyAt=actor.Model.Time+1.5;
        }
        public bool Owns(string id)=>Array.IndexOf(Ids,id)>=0;
        private void Update(){if(autoTick)Tick();}
        public void Tick(){if(!actor||actor.Model==null||!player||PlayerProgression.ChoiceOpen||Time.deltaTime<=0||actor.Model.Tags.Has("State.Dead"))return;UpdatePhase();if(actor.Model.Time<readyAt||actor.Model.Tags.Has("State.Casting")||player.Model.Tags.Has("State.Dead"))return;for(int n=0;n<4;n++){int i=(cursor+n)%4;if(TryCast(i)){cursor=(i+1)%4;return;}}}
        public bool TryCast(int index)
        {
            if(index<0||index>=4||!actor||actor.Model==null||!player||actor.Model.Time<readyAt||actor.Model.Tags.Has("State.Dead"))return false;
            lockedPoint=player.transform.position;lockedPoint.y=0;lockedAim=lockedPoint-boss.Center;lockedAim.y=0;if(lockedAim.sqrMagnitude<.01f)lockedAim=Vector3.back;lockedAim.Normalize();
            var result=actor.TryActivate(Ids[index],null,new AbilityTargetData(lockedPoint,lockedAim));if(!result.Succeeded)return false;CastsStarted++;Prepare(index);MakeWarningsReadable();paper.ShowPose(index==2?SpiderBossPose.Silk:index==3?SpiderBossPose.Windup:SpiderBossPose.Cast,assets[index].castTime+.3f);return true;
        }
        private void Prepare(int index)
        {
            ClearWarning();warning=new GameObject("Spider locked cast warning");warning.transform.SetParent(transform,false);
            if(index==2){var move=player.LastMoveDirection;move.y=0;if(move.sqrMagnitude<.01f)move=Vector3.forward;silk=new Vector3[3];for(int n=0;n<3;n++){var p=lockedPoint+move.normalized*((n-1)*2.1f);var arena=GetComponent<BossArenaController>();p.x=arena.Bounds.ClampX(p.x,1.6f);p.z=arena.Bounds.ClampZ(p.z,1.6f);silk[n]=p;var circle=InkCombatStyle.Line(warning.transform,"Locked silk circle",new Color(.65f,.33f,.27f,.65f),.055f,49);for(int j=0;j<49;j++)circle.SetPosition(j,p+Quaternion.AngleAxis(j/48f*360,Vector3.up)*Vector3.forward*1.5f+Vector3.up*.06f);}}
            else if(index==0){int count=SpiderBossRules.Volley(Phase);for(int n=0;n<count;n++)Ray(Quaternion.AngleAxis((n-(count-1)*.5f)*15,Vector3.up)*lockedAim,30);}
            else if(index==1){var gap=Quaternion.AngleAxis(90,Vector3.up)*lockedAim;Ray(Quaternion.AngleAxis(-28,Vector3.up)*gap,20);Ray(Quaternion.AngleAxis(28,Vector3.up)*gap,20);}
            else{Ray(Quaternion.AngleAxis(-110,Vector3.up)*lockedAim,7);Ray(Quaternion.AngleAxis(110,Vector3.up)*lockedAim,7);var arc=InkCombatStyle.Line(warning.transform,"Sweep footprint",new Color(.65f,.33f,.27f,.65f),.05f,49);for(int i=0;i<49;i++)arc.SetPosition(i,boss.Center+Quaternion.AngleAxis(-110+220*i/48f,Vector3.up)*lockedAim*7+Vector3.up*.06f);}
        }
        private void Ray(Vector3 direction,float reach){var bounds=GetComponent<BossArenaController>().Bounds;float x=Mathf.Abs(direction.x)>.001f?(direction.x>0?bounds.MaxX-boss.Center.x:bounds.MinX-boss.Center.x)/direction.x:999;float z=Mathf.Abs(direction.z)>.001f?(direction.z>0?bounds.MaxZ-boss.Center.z:bounds.MinZ-boss.Center.z)/direction.z:999;var line=InkCombatStyle.Line(warning.transform,"Danger ray",new Color(.72f,.49f,.31f,.65f),.055f,2);line.SetPosition(0,boss.Center+Vector3.up*.06f);line.SetPosition(1,boss.Center+direction*Mathf.Min(reach,Mathf.Min(x,z))*.98f+Vector3.up*.06f);}
        public void Release(string id,Vector3 direction,float damage)
        {
            int index=Array.IndexOf(Ids,id);if(index<0||actor.Model.Tags.Has("State.Dead"))return;readyAt=actor.Model.Time+(Phase==3?.35:Phase==2?.5:.7);GameAudio.Play(CombatSound.Arc,boss.Center,.6f);BossAttackAccent.Spawn(boss.Center+Vector3.up*.8f,1.2f);
            if(index==0){int n=SpiderBossRules.Volley(Phase);for(int i=0;i<n;i++)Fire(assets[0],Quaternion.AngleAxis((i-(n-1)*.5f)*15,Vector3.up)*direction,damage);}
            else if(index==1)StartCoroutine(Rings(direction,damage));
            else if(index==2){for(int i=0;i<silk.Length;i++)BossThreat.Spawn(actor,BossThreat.Shape.Circle,silk[i],direction,1.5f,.05f+i*.28f,damage);}
            else BossThreat.Spawn(actor,BossThreat.Shape.Sweep,boss.Center,direction,7,0,damage,Phase==3?1.0f:1.3f);
        }
        private void Fire(GameplayAbilityAsset asset,Vector3 direction,float damage){var shot=GASProjectile.Spawn(actor,asset,direction,damage);if(shot){ShotsFired++;shot.gameObject.AddComponent<BossProjectileInk>();}}
        private IEnumerator Rings(Vector3 aim,float damage){var gap=Quaternion.AngleAxis(90,Vector3.up)*aim;int n=SpiderBossRules.Ring(Phase);for(int wave=0;wave<2;wave++){if(!actor||actor.Model==null||actor.Model.Tags.Has("State.Dead"))yield break;for(int i=0;i<n;i++){var d=Quaternion.AngleAxis(360f*i/n+wave*5,Vector3.up)*Vector3.forward;if(Vector3.Angle(d,gap)>=28)Fire(assets[1],d,damage);}yield return new WaitForSeconds(.35f);}}
        private void Changed(string name,float before,float after){if(name!="Health")return;if(after<=0){Cleanup();return;}if(autoTick)UpdatePhase();}
        public void UpdatePhase()
        {
            int phase=SpiderBossRules.Phase(actor.Model.Attributes.Get("Health"),actor.Model.Attributes.Get("MaxHealth"));if(phase<=Phase)return;Phase=phase;Transitions++;actor.Model.CancelAll();StopAllCoroutines();ClearWarning();ClearThreats();actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Boss.PhaseBuffer",Duration=EffectDuration.Timed,DurationSeconds=1.2f,GrantedTags=new[]{"State.Invulnerable","State.PhaseTransition"}},actor.Model);readyAt=actor.Model.Time+1.25;paper.ShowPose(SpiderBossPose.Enraged,1.2f);var gap=Quaternion.AngleAxis(90,Vector3.up)*lockedAim;var bounds=GetComponent<BossArenaController>().Bounds;float radius=0;foreach(float x in new[]{bounds.MinX,bounds.MaxX})foreach(float z in new[]{bounds.MinZ,bounds.MaxZ})radius=Mathf.Max(radius,Vector3.Distance(boss.Center,new Vector3(x,0,z))+1);
            for(int i=0;i<3;i++)BossThreat.Spawn(actor,BossThreat.Shape.Pulse,boss.Center,gap,radius,1+i*.7f,16+2*Phase);GameAudio.Play(CombatSound.Ultimate,boss.Center,.55f);
        }
        private void Ended(AbilityActivation activation){ClearWarning();if(activation.State!=ActivationState.Completed)readyAt=Math.Max(readyAt,actor.Model.Time+.75);}
        private void MakeWarningsReadable(){if(!warning)return;foreach(var line in warning.GetComponentsInChildren<LineRenderer>()){line.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");line.widthMultiplier=.11f;line.startColor=line.endColor=new Color(.94f,.39f,.19f,.88f);}}private void ClearWarning(){if(warning){warning.SetActive(false);Destroy(warning);}warning=null;}
        private void ClearThreats(){BossThreat.Clear(actor);foreach(var shot in UnityEngine.Object.FindObjectsByType<GASProjectile>())if(shot.Owner==actor){shot.gameObject.SetActive(false);Destroy(shot.gameObject);}}
        public void Cleanup(){if(cleaning)return;cleaning=true;StopAllCoroutines();ClearWarning();if(actor)ClearThreats();cleaning=false;}
        private void OnDisable(){Cleanup();}
        private void OnDestroy(){if(actor&&actor.Model!=null){actor.Model.AbilityEnded-=Ended;actor.Model.Attributes.Changed-=Changed;}if(assets!=null)foreach(var asset in assets)if(asset)Destroy(asset);}
    }
}