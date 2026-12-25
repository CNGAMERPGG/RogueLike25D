using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed partial class EnemyWaveDirector
    {
        private bool bossStarted;private BossEncounter boss;private float nextEliteRetry;private BossArrivalSchedule bossArrival=new BossArrivalSchedule();public int ScheduledElitesDefeated=>bossArrival.DefeatedCount;public float? BossArrivalTime=>bossArrival.ArrivalTime;public void NotifyScheduledEliteDefeated(int ordinal){if(!bossStarted)bossArrival.RecordDefeat(ordinal,Elapsed);}
        public bool BossPhaseStarted=>bossStarted;public bool BossDefeated=>bossStarted&&(!boss||boss.Defeated);public BossEncounter Boss=>boss;
        private void ResetBossFlow(){bossStarted=false;nextEliteRetry=0;bossArrival=new BossArrivalSchedule();if(boss)Destroy(boss.gameObject);boss=null;}
        private void BeginBoss()
        {
            if(bossStarted)return;bossStarted=true;Vector3 center=player.transform.position;center.y=0;if(!view)view=Camera.main;if(view){var ray=view.ViewportPointToRay(new Vector3(.5f,.5f,0));float t;if(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out t))center=ray.GetPoint(t);}
            ClearEnemies();foreach(var unit in AbilitySystemComponent.Actors.ToArray())if(unit&&!unit.isPlayer){unit.experienceReward=0;unit.gameObject.SetActive(false);Destroy(unit.gameObject);}
            foreach(var shot in Object.FindObjectsByType<GASProjectile>())if(!shot.PlayerTeam){shot.gameObject.SetActive(false);Destroy(shot.gameObject);}
            // Separate the entering player from the anchor before enabling the boss collider.
            var playerBody=player.GetComponent<CharacterController>();Vector3 entry=center+Vector3.back*5.5f;for(int i=0;i<16;i++){var candidate=center+(Quaternion.AngleAxis(i*22.5f,Vector3.up)*Vector3.back)*5.5f;if(!Physics.CheckCapsule(candidate+Vector3.up*.5f,candidate+Vector3.up*1.5f,.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){entry=candidate;break;}}
            if(playerBody)playerBody.enabled=false;player.transform.position=new Vector3(entry.x,.03f,entry.z);if(playerBody)playerBody.enabled=true;
            var item=GameObject.CreatePrimitive(PrimitiveType.Capsule);item.name="Boss anchor";item.transform.position=center;var primitive=item.GetComponent<Collider>();primitive.enabled=false;Destroy(primitive);item.GetComponent<Renderer>().sharedMaterial=EnemyHitReaction.CreateMaterial(new Color(.18f,.16f,.14f));item.GetComponent<Renderer>().enabled=false;
            var body=item.AddComponent<CharacterController>();body.height=3.2f;body.radius=1.05f;body.center=Vector3.up*1.6f;
            boss=item.AddComponent<BossEncounter>();var actor=item.AddComponent<AbilitySystemComponent>();SpiderBossPaper.Attach(actor);actor.Initialize(catalog.enemyAttributes,System.Array.Empty<GameplayAbilityAsset>(),false,true);actor.respawnWhenDead=false;actor.experienceReward=0;
            actor.Model.Attributes.SetBase("MaxHealth",12000);actor.Model.Attributes.SetBase("Health",12000);actor.Model.Attributes.SetBase("MoveSpeed",0);
            actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Boss.Anchor",Duration=EffectDuration.Infinite,GrantedTags=new[]{"Enemy.Boss","State.Rooted","State.KnockbackImmune","State.KnockupImmune"}},actor.Model);
            actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Boss.Entrance",Duration=EffectDuration.Timed,DurationSeconds=1.5f,GrantedTags=new[]{"State.Invulnerable"}},actor.Model);boss.Initialize(actor,center);
        }
    }
}