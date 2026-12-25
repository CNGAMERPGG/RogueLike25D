using System.Collections;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed partial class EnemyWaveDirector
    {
        private bool bossStarted;private BossEncounter boss;private float nextEliteRetry;private BossArrivalSchedule bossArrival=new BossArrivalSchedule();
        private Coroutine bossEntrance;private BossEntranceInk entranceInk;private EffectHandle entranceSafety;private float entrySize,entryHeight,entryPitch;
        public bool BossEntranceActive{get;private set;}public float BossEntranceProgress{get;private set;}
        public int ScheduledElitesDefeated=>bossArrival.DefeatedCount;public float? BossArrivalTime=>bossArrival.ArrivalTime;
        public void NotifyScheduledEliteDefeated(int ordinal){if(!bossStarted)bossArrival.RecordDefeat(ordinal,Elapsed);}
        public bool BossPhaseStarted=>bossStarted;public bool BossDefeated=>bossStarted&&boss&&boss.Defeated;public BossEncounter Boss=>boss;
        private void ResetBossFlow()
        {
            if(bossEntrance!=null)StopCoroutine(bossEntrance);bossEntrance=null;
            if(entranceInk)Destroy(entranceInk.gameObject);entranceInk=null;
            if(player&&player.Model!=null)player.Model.RemoveEffect(entranceSafety);entranceSafety=default;
            if(BossEntranceActive&&!boss&&player)player.GetComponent<PlayerController25D>().SetCameraFraming(entrySize,entryHeight,entryPitch);
            BossEntranceActive=false;BossEntranceProgress=0;bossStarted=false;nextEliteRetry=0;bossArrival=new BossArrivalSchedule();if(boss)Destroy(boss.gameObject);boss=null;
        }
        private void BeginBoss()
        {
            if(bossStarted)return;bossStarted=true;BossEntranceActive=true;BossEntranceProgress=0;
            Vector3 center=player.transform.position;center.y=0;if(!view)view=Camera.main;
            if(view){var ray=view.ViewportPointToRay(new Vector3(.5f,.5f,0));float t;if(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out t))center=ray.GetPoint(t);}
            CancelWarning();CancelRingWarning();foreach(var ring in rings)if(ring)ring.autoTick=false;
            foreach(var unit in AbilitySystemComponent.Actors.ToArray())if(unit&&!unit.isPlayer&&unit.Model!=null)
            {
                unit.experienceReward=0;unit.respawnWhenDead=false;var reward=unit.GetComponent<EliteLevelReward>();if(reward)reward.Suppress();
                unit.Model.CancelAll();unit.Model.Attributes.SetBase("Health",0);unit.autoTick=false;
            }
            foreach(var shot in Object.FindObjectsByType<GASProjectile>())if(!shot.PlayerTeam){shot.gameObject.SetActive(false);Destroy(shot.gameObject);}
            var movement=player.GetComponent<PlayerController25D>();entrySize=movement.cameraSize;entryHeight=movement.cameraHeight;entryPitch=movement.cameraPitch;
            entranceSafety=player.Model.ApplyEffect(new GameplayEffectDefinition{Id="Boss.EntranceSafety",Duration=EffectDuration.Infinite,GrantedTags=new[]{"State.Invulnerable","State.Stunned"}},player.Model);
            entranceInk=BossEntranceInk.Spawn(center);movement.EaseArenaCamera(center,BossArenaController.CameraSize,22,55,3.1f);
            bossEntrance=StartCoroutine(EnterBoss(center,movement));
        }
        private IEnumerator EnterBoss(Vector3 center,PlayerController25D movement)
        {
            float age=0;bool purged=false;
            while(age<3.1f)
            {
                if(!player||player.Model==null||player.Model.Tags.Has("State.Dead"))yield break;
                if(Time.deltaTime>0&&Time.timeScale>0&&!PlayerProgression.ChoiceOpen)
                {
                    age+=Time.deltaTime;BossEntranceProgress=Mathf.Clamp01(age/3.9f);
                    if(!movement.enabled)movement.RefreshFollowCamera();
                    if(age>=.85f&&!purged){purged=true;ClearEnemies();foreach(var unit in AbilitySystemComponent.Actors.ToArray())if(unit&&!unit.isPlayer){unit.gameObject.SetActive(false);Destroy(unit.gameObject);}}
                }
                yield return null;
            }
            movement.RefreshFollowCamera();CreateBoss(center);boss.GetComponent<BossArenaController>().SetRestoreFraming(entrySize,entryHeight,entryPitch);
            var paper=boss.GetComponent<SpiderBossPaper>();paper.SetEntranceFraction(0);var body=boss.GetComponent<CharacterController>();body.enabled=false;age=0;
            while(age<.8f)
            {
                if(Time.deltaTime>0&&Time.timeScale>0&&!PlayerProgression.ChoiceOpen){age+=Time.deltaTime;paper.SetEntranceFraction(Mathf.Clamp01(age/.8f));BossEntranceProgress=Mathf.Lerp(.795f,1,Mathf.Clamp01(age/.8f));}
                yield return null;
            }
            paper.SetEntranceFraction(1);body.enabled=true;boss.GetComponent<BossArenaController>().ConstrainPlayer();
            if(entranceInk)entranceInk.Finish();player.Model.RemoveEffect(entranceSafety);entranceSafety=default;BossEntranceActive=false;BossEntranceProgress=1;bossEntrance=null;
        }
        private void CreateBoss(Vector3 center)
        {
            var item=GameObject.CreatePrimitive(PrimitiveType.Capsule);item.name="Boss anchor";item.transform.position=center;
            var primitive=item.GetComponent<Collider>();primitive.enabled=false;Destroy(primitive);item.GetComponent<Renderer>().sharedMaterial=EnemyHitReaction.CreateMaterial(new Color(.18f,.16f,.14f));item.GetComponent<Renderer>().enabled=false;
            var body=item.AddComponent<CharacterController>();body.height=5.2f;body.radius=2.5f;body.center=Vector3.up*2.6f;
            boss=item.AddComponent<BossEncounter>();var actor=item.AddComponent<AbilitySystemComponent>();SpiderBossPaper.Attach(actor);actor.Initialize(catalog.enemyAttributes,System.Array.Empty<GameplayAbilityAsset>(),false,true);actor.respawnWhenDead=false;actor.experienceReward=0;
            actor.Model.Attributes.SetBase("MaxHealth",12000);actor.Model.Attributes.SetBase("Health",12000);actor.Model.Attributes.SetBase("MoveSpeed",0);
            actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Boss.Anchor",Duration=EffectDuration.Infinite,GrantedTags=new[]{"Enemy.Boss","State.Rooted","State.KnockbackImmune","State.KnockupImmune","State.ControlImmune"}},actor.Model);
            actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Boss.Entrance",Duration=EffectDuration.Timed,DurationSeconds=1.5f,GrantedTags=new[]{"State.Invulnerable"}},actor.Model);boss.Initialize(actor,center);
        }
    }
}
