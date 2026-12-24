using System;
using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed class EnemyWaveDirector:MonoBehaviour
    {
        public bool autoTick=true;
        [Min(1)] public int maximumAlive=90;
        public float initialDelay=1.5f,despawnDistance=65;
        public float Elapsed{get;private set;}
        public int WavesSpawned{get;private set;}
        public int TotalSpawned{get;private set;}
        public SurvivalStats Difficulty=>SurvivalRules.Evaluate(Elapsed);
        public IReadOnlyList<WaveEnemy> Enemies=>enemies;
        public int AliveCount{get{int count=0;foreach(var enemy in enemies)if(enemy&&enemy.actor&&enemy.actor.Model!=null&&!enemy.actor.Model.Tags.Has("State.Dead"))count++;return count;}}
        private readonly List<WaveEnemy> enemies=new List<WaveEnemy>();
        private AbilitySystemComponent player;
        private GASDemoCatalog catalog;
        private Camera view;
        private Transform floor;
        private float countdown;
        public void Initialize(AbilitySystemComponent player,GASDemoCatalog catalog)
        {
            this.player=player;this.catalog=catalog;view=Camera.main;countdown=initialDelay;
            var ground=GameObject.Find("Arena Ground")??GameObject.Find("Ground");
            if(ground){floor=ground.transform;floor.localScale=new Vector3(256,ground.transform.localScale.y,256);}
        }
        private void Update(){if(autoTick)Tick(Time.deltaTime);}
        private void LateUpdate()
        {
            if(floor&&player){var point=floor.position;point.x=Mathf.Round(player.transform.position.x/32)*32;point.z=Mathf.Round(player.transform.position.z/32)*32;floor.position=point;}
        }
        public void Tick(float seconds)
        {
            if(float.IsNaN(seconds)||float.IsInfinity(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
            if(!player||player.Model==null||player.Model.Tags.Has("State.Dead")||PlayerProgression.ChoiceOpen)return;
            Elapsed=Mathf.Min(86400,Elapsed+seconds);
            foreach(var enemy in enemies.ToArray())if(enemy&&Vector3.Distance(enemy.transform.position,player.transform.position)>despawnDistance)Destroy(enemy.gameObject);
            countdown-=seconds;
            if(countdown<=0){SpawnBatch();countdown=Difficulty.Interval;}
        }
        public int SpawnBatch()
        {
            if(!player||player.Model==null||player.Model.Tags.Has("State.Dead")||PlayerProgression.ChoiceOpen||!catalog)return 0;
            var profile=Difficulty;int requested=Mathf.Min(profile.Batch,maximumAlive-AliveCount),made=0;
            for(int i=0;i<requested;i++){Vector3 point;if(TryFindSpawnPoint(out point)){CreateEnemy(point,profile,catalog.enemyBolt&&(TotalSpawned+1)%(Elapsed>=60?3:4)==0);made++;}}
            if(made>0)WavesSpawned++;return made;
        }
        public bool TryFindSpawnPoint(out Vector3 point)
        {
            point=Vector3.zero;if(!view)view=Camera.main;if(!view)return false;
            var planes=GeometryUtility.CalculateFrustumPlanes(view);
            for(int attempt=0;attempt<24;attempt++)
            {
                int edge=UnityEngine.Random.Range(0,4);float along=UnityEngine.Random.Range(0f,1f);
                Vector2 uv=edge==0?new Vector2(-0.28f,along):edge==1?new Vector2(1.28f,along):edge==2?new Vector2(along,-0.28f):new Vector2(along,1.28f);
                var ray=view.ViewportPointToRay(new Vector3(uv.x,uv.y,0));float distance;
                if(!new Plane(Vector3.up,Vector3.zero).Raycast(ray,out distance))continue;
                var candidate=ray.GetPoint(distance);
                if(GeometryUtility.TestPlanesAABB(planes,new Bounds(candidate+Vector3.up,new Vector3(1.2f,2.2f,1.2f))))continue;
                if(Physics.CheckCapsule(candidate+Vector3.up*0.4f,candidate+Vector3.up*1.3f,0.33f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                point=candidate;return true;
            }
            return false;
        }
        public WaveEnemy CreateEnemy(Vector3 point,SurvivalStats profile,bool ranged)
        {
            ranged=ranged&&catalog.enemyBolt;
            float size=1+Mathf.Min(0.15f,(profile.Tier-1)*0.004f);
            var item=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            item.name=(ranged?"Ember Caster":"Hunter")+" T"+profile.Tier+" #"+(++TotalSpawned);
            item.transform.position=point+Vector3.up*(0.8f*size);
            item.transform.localScale=new Vector3(0.65f,0.8f,0.65f)*size;
            var original=item.GetComponent<Collider>();original.enabled=false;Destroy(original);
            var marker=item.AddComponent<WaveEnemy>();marker.owner=this;marker.tier=profile.Tier;marker.ranged=ranged;
            var tint=ranged?new Color(0.34f,0.20f,0.38f):Color.Lerp(new Color(0.34f,0.25f,0.19f),new Color(0.42f,0.13f,0.38f),Mathf.Clamp01((profile.Tier-1)/30f));
            marker.ownedMaterial=EnemyHitReaction.CreateMaterial(tint);
            item.GetComponent<Renderer>().sharedMaterial=marker.ownedMaterial;
            var controller=item.AddComponent<CharacterController>();controller.height=2;controller.radius=0.48f;controller.center=Vector3.zero;
            var actor=item.AddComponent<AbilitySystemComponent>();
            var shooter=ranged?item.AddComponent<EnemyRangedCombat>():null;
            actor.Initialize(catalog.enemyAttributes,new[]{ranged?catalog.enemyBolt:catalog.enemyAttack},false,false);
            actor.respawnWhenDead=false;actor.aggroRange=1000;actor.experienceReward=Mathf.RoundToInt(profile.Experience*(ranged?1.3f:1));
            var attributes=actor.Model.Attributes;
            attributes.SetBase("MaxHealth",attributes.GetBase("MaxHealth")*profile.HealthMultiplier*(ranged?0.8f:1));
            attributes.SetBase("Health",attributes.Get("MaxHealth"));
            attributes.SetBase("MoveSpeed",attributes.GetBase("MoveSpeed")*profile.SpeedMultiplier*(ranged?0.85f:1));
            if(!attributes.Contains("DamageMultiplier"))attributes.Define("DamageMultiplier",profile.DamageMultiplier,0.01f,100);
            else attributes.SetBase("DamageMultiplier",profile.DamageMultiplier);
            if(shooter)shooter.Initialize();
            marker.actor=actor;enemies.Add(marker);return marker;
        }

        public void Unregister(WaveEnemy enemy){enemies.Remove(enemy);}
        public void ClearEnemies(){foreach(var enemy in enemies.ToArray())if(enemy)Destroy(enemy.gameObject);enemies.Clear();}
        private void OnDestroy(){ClearEnemies();}
    }
}
