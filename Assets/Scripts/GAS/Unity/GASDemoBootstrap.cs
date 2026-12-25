using UnityEngine;

namespace RogueLike25D.GAS
{
    public sealed class GASDemoBootstrap : MonoBehaviour
    {
        public GASDemoCatalog catalog;
        private bool installed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (!Object.FindAnyObjectByType<PlayerController25D>()) return;
            var bootstrap = Object.FindAnyObjectByType<GASDemoBootstrap>();
            if (!bootstrap) bootstrap = new GameObject("Gameplay Systems").AddComponent<GASDemoBootstrap>();
            bootstrap.Install();
        }
        private void Start() {Install();}
        public void Install()
        {
            if (installed) return;
            if (!catalog) catalog = Resources.Load<GASDemoCatalog>("Gameplay/DemoCatalog");
            if (!catalog) return;
            var movement = Object.FindAnyObjectByType<PlayerController25D>();
            if (!movement) return;
            var player = movement.GetComponent<AbilitySystemComponent>();
            if (!player) player = movement.gameObject.AddComponent<AbilitySystemComponent>();
            if (player.Model == null) player.Initialize(catalog.playerAttributes,catalog.playerAbilities,true,false);
            if(!player.GetComponent<WarriorCombatController>())player.gameObject.AddComponent<WarriorCombatController>();
            if(!player.GetComponent<PlayerProgression>())player.gameObject.AddComponent<PlayerProgression>();
            player.GetComponent<PlayerProgression>().EnsureState();
            player.ReplaceAbilities(catalog.playerAbilities);
            if(!player.GetComponent<PlayerCombatAnimator>())player.gameObject.AddComponent<PlayerCombatAnimator>();
            if(!player.GetComponent<InkPlayerVFX>())player.gameObject.AddComponent<InkPlayerVFX>();
            if(!player.GetComponent<PlayerDamageFeedback>())player.gameObject.AddComponent<PlayerDamageFeedback>();
            movement.SetCameraFraming(6.4f,14f,55f);
            RenderQuality.Configure(movement.followCamera);
            if(!player.GetComponent<PaperGroundShadow>())player.gameObject.AddComponent<PaperGroundShadow>();
            GameAudio.Ensure();
            WoodlandEnvironment.Ensure(movement);
            if(!movement.GetComponent<WoodlandActorSorting>())movement.gameObject.AddComponent<WoodlandActorSorting>();
            if(!Object.FindAnyObjectByType<UpgradeSelectionUI>())new GameObject("Level Up UI").AddComponent<UpgradeSelectionUI>();
            if (!movement.GetComponent<GASPlayerInput>()) movement.gameObject.AddComponent<GASPlayerInput>();
            if (catalog.energyRegeneration) player.Model.ApplyEffect(catalog.energyRegeneration.Build(),player.Model);
            if (!Object.FindAnyObjectByType<GASHud>()) gameObject.AddComponent<GASHud>();
            if(!Object.FindAnyObjectByType<EnemyWaveDirector>())
                new GameObject("Enemy Waves").AddComponent<EnemyWaveDirector>().Initialize(player,catalog);
            if(!Object.FindAnyObjectByType<EliteDirectionIndicators>())gameObject.AddComponent<EliteDirectionIndicators>();if(!Object.FindAnyObjectByType<VictoryScreen>())gameObject.AddComponent<VictoryScreen>();if(!Object.FindAnyObjectByType<CharacterSelection>())gameObject.AddComponent<CharacterSelection>();installed = true;
            Debug.Log("[GAS] Warrior ready: three switchable modes, independent mouse cooldowns, persistent specials and ring ultimate.");
        }
        public void CreateTrainingTargets()
        {
            if(AbilitySystemComponent.Actors.Exists(actor=>actor&&!actor.isPlayer))return;
            SpawnEnemy("Training Dummy A",new Vector3(3,0,2.5f),true);
            SpawnEnemy("Training Dummy B",new Vector3(-3,0,2.5f),true);
            SpawnEnemy("Training Dummy C",new Vector3(0,0,6),true);
            SpawnEnemy("Woodland Hunter",new Vector3(-5,0,6),false);
        }
        private void SpawnEnemy(string actorName, Vector3 point, bool dummy)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            item.name = actorName; item.transform.position = point + Vector3.up * 0.8f;
            item.transform.localScale = new Vector3(0.65f,0.8f,0.65f);
            var collider = item.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
            item.GetComponent<Renderer>().sharedMaterial = GASVisuals.Material(dummy ? new Color(0.69f,0.52f,0.28f) : new Color(0.66f,0.24f,0.21f));
            var controller = item.AddComponent<CharacterController>(); controller.height = 2f; controller.center = Vector3.zero; controller.radius = 0.48f;
            var actor = item.AddComponent<AbilitySystemComponent>();
            actor.Initialize(catalog.enemyAttributes,new[] {catalog.enemyAttack},false,dummy);
            actor.experienceReward=dummy?10:20;
        }
    }
}
