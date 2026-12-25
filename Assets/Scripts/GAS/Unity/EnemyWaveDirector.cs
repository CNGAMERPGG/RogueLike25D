using System;
using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed partial class EnemyWaveDirector:MonoBehaviour
    {
        public bool autoTick=true,specialEncounters=true;
        [Min(1)]public int maximumAlive=320;
        public float initialDelay=1.5f,despawnDistance=65;
        public float Elapsed{get;private set;}public int WavesSpawned{get;private set;}public int TotalSpawned{get;private set;}
        public int RushGroupsSpawned{get;private set;}public int ElitesSpawned{get;private set;}
        public bool RushPending=>rushWarningLeft>0;public Vector3 PendingRushTarget=>rushTarget;
        public SurvivalStats Difficulty=>SurvivalRules.Evaluate(Elapsed);
        public IReadOnlyList<WaveEnemy> Enemies=>enemies;
        public int AliveCount=>Count(0);public int RangedAlive=>Count(1);public int RushAlive=>Count(2);public int EliteAlive=>Count(3);public int HeavyAlive=>Count(4);
        private readonly List<WaveEnemy> enemies=new List<WaveEnemy>();private AbilitySystemComponent player;private GASDemoCatalog catalog;private Camera view;private Transform floor;
        private float countdown,nextRanged,nextHeavy,nextRush,nextElite,rushWarningLeft,nextRushHit;private Vector3 rushDirection,rushTarget;private GameObject warning;
        private int Count(int kind){int n=0;foreach(var e in enemies)if(e&&e.gameObject.activeInHierarchy&&e.actor&&e.actor.Model!=null&&!e.actor.Model.Tags.Has("State.Dead")&&(kind==0||(kind==1&&e.ranged&&!e.elite)||(kind==2&&e.rush)||(kind==3&&e.elite)||(kind==4&&e.heavy)))n++;return n;}
        public void Initialize(AbilitySystemComponent player,GASDemoCatalog catalog)
        {
            this.player=player;this.catalog=catalog;view=Camera.main;countdown=initialDelay;Elapsed=0;nextRanged=SurvivalRules.FirstRanged;nextHeavy=SurvivalRules.FirstHeavy;nextRush=SurvivalRules.FirstRush;nextElite=SurvivalRules.FirstElite;nextRushHit=0;CancelWarning();
            WavesSpawned=TotalSpawned=RushGroupsSpawned=ElitesSpawned=0;ResetEncirclements();ResetBossFlow();var ground=GameObject.Find("Arena Ground")??GameObject.Find("Ground");if(ground){floor=ground.transform;floor.localScale=new Vector3(256,ground.transform.localScale.y,256);}
        }
        private void Update(){if(autoTick&&Time.deltaTime>0)Tick(Time.deltaTime);}
        private void LateUpdate(){if(floor&&player){var p=floor.position;p.x=Mathf.Round(player.transform.position.x/32)*32;p.z=Mathf.Round(player.transform.position.z/32)*32;floor.position=p;}}
        public void Tick(float seconds)
        {
            if(float.IsNaN(seconds)||float.IsInfinity(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
            if(seconds==0||!player||player.Model==null||player.Model.Tags.Has("State.Dead")||PlayerProgression.ChoiceOpen)return;
            Elapsed=Mathf.Min(86400,Elapsed+seconds);if(bossStarted)return;if(specialEncounters&&bossArrival.Due(Elapsed)){BeginBoss();return;}UpdateTracking(seconds);
            countdown-=seconds;if(countdown<=0){SpawnBatch();countdown=Difficulty.Interval;}
            if(!specialEncounters)return;TickEncirclements(seconds);
            if(rushWarningLeft>0){rushWarningLeft-=seconds;if(rushWarningLeft<=0){SpawnRush(rushDirection,rushTarget);CancelWarning();}}
            if(rushWarningLeft<=0&&Elapsed>=nextRush){rushTarget=player.transform.position;rushTarget.y=0;rushDirection=Quaternion.AngleAxis(UnityEngine.Random.Range(0,360f),Vector3.up)*Vector3.forward;rushWarningLeft=SurvivalRules.RushWarning;nextRush=Elapsed+SurvivalRules.RushInterval(Elapsed);ShowWarning();}
            if(ElitesSpawned<BossArrivalSchedule.EliteCount&&Elapsed>=nextElite&&Elapsed>=nextEliteRetry&&AliveCount<maximumAlive){Vector3 point;if(TryFindSpawnPoint(out point,1.6f)){var elite=CreateElite(point,Difficulty);elite.GetComponent<EliteLevelReward>().TrackScheduledWave(this,ElitesSpawned);nextElite+=120;nextEliteRetry=0;}else nextEliteRetry=Elapsed+2;}
        }
        public int SpawnBatch()
        {
            if(bossStarted||!player||player.Model==null||player.Model.Tags.Has("State.Dead")||PlayerProgression.ChoiceOpen||!catalog)return 0;
            int ordinary=AliveCount-RushAlive-EliteAlive-RingAlive,cap=specialEncounters?Mathf.Max(1,maximumAlive-(encirclementsEnabled?224:30)):maximumAlive;
            var profile=Difficulty;int requested=Mathf.Max(0,Mathf.Min(profile.Batch,Mathf.Min(cap-ordinary,maximumAlive-AliveCount))),made=0;
            for(int i=0;i<requested;i++){Vector3 p;if(!TryFindSpawnPoint(out p))continue;bool ranged=catalog.enemyBolt&&Elapsed>=nextRanged&&RangedAlive<SurvivalRules.RangedLimit(Elapsed);bool heavy=!ranged&&Elapsed>=nextHeavy&&HeavyAlive<SurvivalRules.HeavyLimit(Elapsed);if(heavy){CreateHeavy(p,profile);nextHeavy=Elapsed+SurvivalRules.HeavyInterval(Elapsed);}else CreateEnemy(p,profile,ranged);if(ranged)nextRanged=Elapsed+SurvivalRules.RangedInterval(Elapsed);made++;}
            if(made>0)WavesSpawned++;return made;
        }
        public bool TryFindSpawnPoint(out Vector3 point,float scale=1)
        {
            point=Vector3.zero;if(!view)view=Camera.main;if(!view)return false;var planes=GeometryUtility.CalculateFrustumPlanes(view);
            for(int attempt=0;attempt<32;attempt++)
            {
                int edge=UnityEngine.Random.Range(0,4);float along=UnityEngine.Random.Range(0f,1f);Vector2 uv=edge==0?new Vector2(-.28f,along):edge==1?new Vector2(1.28f,along):edge==2?new Vector2(along,-.28f):new Vector2(along,1.28f);
                var ray=view.ViewportPointToRay(new Vector3(uv.x,uv.y,0));float distance;if(!new Plane(Vector3.up,Vector3.zero).Raycast(ray,out distance))continue;var candidate=ray.GetPoint(distance);if(scale>1&&player){var away=candidate-player.transform.position;away.y=0;candidate+=away.normalized*(scale-1)*4;}
                if(GeometryUtility.TestPlanesAABB(planes,new Bounds(candidate+Vector3.up*(1.1f*scale),new Vector3(1.5f,2.8f,1.5f)*scale)))continue;
                if(Physics.CheckCapsule(candidate+Vector3.up*(.33f*scale+.08f),candidate+Vector3.up*(1.3f*scale),.33f*scale,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;point=candidate;return true;
            }return false;
        }
        public WaveEnemy CreateEnemy(Vector3 point,SurvivalStats profile,bool ranged,float scaleMultiplier=1,bool encircler=false,bool heavy=false,EliteAppearance? eliteAppearance=null)
        {
            ranged=ranged&&catalog.enemyBolt;float size=(1+Mathf.Min(.15f,(profile.Tier-1)*.004f))*scaleMultiplier;
            var item=GameObject.CreatePrimitive(PrimitiveType.Capsule);item.name=(ranged?"Ember Caster":"Hunter")+" T"+profile.Tier+" #"+(++TotalSpawned);item.transform.position=point+Vector3.up*(.8f*size);item.transform.localScale=new Vector3(.65f,.8f,.65f)*size;
            var old=item.GetComponent<Collider>();old.enabled=false;Destroy(old);var marker=item.AddComponent<WaveEnemy>();marker.owner=this;marker.tier=profile.Tier;marker.ranged=ranged;marker.encircler=encircler;marker.heavy=heavy;marker.elite=eliteAppearance.HasValue;marker.eliteAppearance=eliteAppearance.GetValueOrDefault();marker.nextRecycle=Elapsed+2;
            marker.ownedMaterial=EnemyHitReaction.CreateMaterial(ranged?new Color(.34f,.20f,.38f):new Color(.34f,.25f,.19f));item.GetComponent<Renderer>().sharedMaterial=marker.ownedMaterial;
            var body=item.AddComponent<CharacterController>();body.height=2;body.radius=.48f;body.center=Vector3.zero;
            var actor=item.AddComponent<AbilitySystemComponent>();var shooter=ranged?item.AddComponent<EnemyRangedCombat>():null;actor.Initialize(catalog.enemyAttributes,new[]{encircler?Resources.Load<GameplayAbilityAsset>("Gameplay/Abilities/EnemyBarkSlam"):ranged?catalog.enemyBolt:catalog.enemyAttack},false,false);
            actor.respawnWhenDead=false;actor.aggroRange=1000;actor.experienceReward=Mathf.RoundToInt(profile.Experience*(ranged?1.25f:1));
            var a=actor.Model.Attributes;a.SetBase("MaxHealth",a.GetBase("MaxHealth")*profile.HealthMultiplier*(ranged?.8f:1));a.SetBase("Health",a.Get("MaxHealth"));a.SetBase("MoveSpeed",a.GetBase("MoveSpeed")*profile.SpeedMultiplier*(ranged?.85f:1));
            if(!a.Contains("DamageMultiplier"))a.Define("DamageMultiplier",profile.DamageMultiplier,.01f,100);else a.SetBase("DamageMultiplier",profile.DamageMultiplier);if(encircler)actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Enemy.WardenAnchor",Duration=EffectDuration.Infinite,GrantedTags=new[]{"State.KnockupImmune","State.KnockbackImmune","State.BlockWhirlwind"}},actor.Model);if(shooter)shooter.Initialize();marker.actor=actor;enemies.Add(marker);return marker;
        }
        public WaveEnemy CreateHeavy(Vector3 point,SurvivalStats profile){var e=CreateEnemy(point,profile,false,1.18f,false,true);e.name="Hollow Stump Tank T"+profile.Tier;var a=e.actor.Model.Attributes;a.SetBase("MaxHealth",320*profile.HealthMultiplier);a.SetBase("Health",a.Get("MaxHealth"));a.SetBase("MoveSpeed",.75f*profile.SpeedMultiplier);e.actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Enemy.StumpWeight",Duration=EffectDuration.Infinite,GrantedTags=new[]{"State.KnockupImmune","State.KnockbackImmune","State.BlockWhirlwind"}},e.actor.Model);e.actor.experienceReward=30;return e;}public WaveEnemy CreateElite(Vector3 point,SurvivalStats profile,EliteAppearance? appearance=null)
        {
            var selected=appearance??EliteVisualRules.ForOrdinal(ElitesSpawned+1);var marker=CreateEnemy(point,profile,true,1.28f,false,false,selected);marker.name=EliteVisualRules.Name(selected)+" T"+profile.Tier;var a=marker.actor.Model.Attributes;a.SetBase("MaxHealth",Mathf.Min(5000,500*profile.HealthMultiplier));a.SetBase("Health",a.Get("MaxHealth"));a.SetBase("MoveSpeed",a.GetBase("MoveSpeed")*.42f);marker.actor.experienceReward=Mathf.Min(360,120+12*profile.Tier);
            marker.actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Enemy.EliteWeight",Duration=EffectDuration.Infinite,GrantedTags=new[]{"State.KnockupImmune"}},marker.actor.Model);var shooter=marker.GetComponent<EnemyRangedCombat>();if(shooter)shooter.enabled=false;marker.gameObject.AddComponent<EliteBarrage>().Initialize(catalog.enemyBolt);marker.gameObject.AddComponent<EliteLevelReward>().Initialize(marker.actor);ElitesSpawned++;return marker;
        }
        private float CorridorRadius(Vector3 target)
        {
            if(!view)view=Camera.main;float radius=12;if(view)for(int x=0;x<2;x++)for(int y=0;y<2;y++){var ray=view.ViewportPointToRay(new Vector3(x,y,0));float t;if(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out t))radius=Mathf.Max(radius,Vector3.Distance(ray.GetPoint(t),target));}return radius;
        }
        public int SpawnRush(Vector3 direction,Vector3 target)
        {
            if(!catalog||!player)return 0;direction.y=0;if(direction.sqrMagnitude<.01f)direction=Vector3.forward;direction.Normalize();target.y=0;
            int requested=Mathf.Min(SurvivalRules.RushCount(Elapsed),maximumAlive-AliveCount);if(requested<8)return 0;float radius=CorridorRadius(target);var side=Vector3.Cross(Vector3.up,direction);var planes=GeometryUtility.CalculateFrustumPlanes(view);int made=0;
            for(int i=0;i<requested;i++)
            {
                var point=target-direction*(radius+6+(i/6)*.95f)+side*((i%6-2.5f)*.92f);bool clear=false;
                for(int attempt=0;attempt<10;attempt++){if(!GeometryUtility.TestPlanesAABB(planes,new Bounds(point+Vector3.up,new Vector3(1.4f,2.8f,1.4f)))&&!Physics.CheckCapsule(point+Vector3.up*.35f,point+Vector3.up*1.3f,.27f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){clear=true;break;}point-=direction*1.3f;}
                if(!clear)continue;var marker=CreateEnemy(point,Difficulty,false,.78f);marker.rush=true;marker.name="Thorn Rush #"+TotalSpawned;var a=marker.actor.Model.Attributes;a.SetBase("MaxHealth",SurvivalRules.RushHealth(Elapsed));a.SetBase("Health",a.Get("MaxHealth"));a.SetBase("MoveSpeed",SurvivalRules.RushSpeed(Elapsed));marker.actor.experienceReward=2;
                foreach(var sprite in marker.GetComponentsInChildren<SpriteRenderer>())sprite.color=new Color(.92f,.85f,.73f);var paper=marker.GetComponent<EnemyPaperAnimator>();if(paper)paper.PlaybackRate=1.7f;
                marker.gameObject.AddComponent<SwarmRushController>().Initialize(this,target,direction,radius+6,8*Mathf.Min(4,Difficulty.DamageMultiplier));made++;
            }if(made>0)RushGroupsSpawned++;return made;
        }
        public void TryRushContact(AbilitySystemComponent source,float damage)
        {
            if(!player||player.Model==null||player.Model.Tags.Has("State.Dead")||player.Model.Tags.Has("State.Invulnerable")||Time.time<nextRushHit)return;
            var delta=source.transform.position-player.transform.position;delta.y=0;if(delta.sqrMagnitude>.65f*.65f)return;nextRushHit=Time.time+.3f;DamageExecution.Apply(source.Model,player.Model,damage,"Damage.Physical.Rush");
        }
        private void ShowWarning()
        {
            if(warning)Destroy(warning);warning=new GameObject("Rush corridor warning");float r=CorridorRadius(rushTarget)+6;var side=Vector3.Cross(Vector3.up,rushDirection);
            for(int i=0;i<2;i++){var go=new GameObject("Corridor edge",typeof(LineRenderer));go.transform.SetParent(warning.transform,false);var line=go.GetComponent<LineRenderer>();line.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");line.positionCount=2;line.widthMultiplier=.065f;line.startColor=line.endColor=new Color(.66f,.28f,.16f,.6f);var offset=side*(i==0?-3:3)+Vector3.up*.06f;line.SetPosition(0,rushTarget-rushDirection*r+offset);line.SetPosition(1,rushTarget+rushDirection*r+offset);}
        }
        private void CancelWarning(){rushWarningLeft=0;if(warning)Destroy(warning);warning=null;}
        public void Unregister(WaveEnemy enemy){enemies.Remove(enemy);}
        public void ClearEnemies(){CancelWarning();ClearRings();foreach(var enemy in enemies.ToArray())if(enemy)Destroy(enemy.gameObject);enemies.Clear();}
        private void OnDestroy(){ClearEnemies();ResetBossFlow();}
    }
}