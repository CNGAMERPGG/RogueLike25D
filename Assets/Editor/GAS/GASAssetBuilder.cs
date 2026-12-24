using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using RogueLike25D.GAS.Core;
using RogueLike25D.GAS;

namespace RogueLike25D.Editor
{
    [InitializeOnLoad]
    public static class GASAssetBuilder
    {
        public const string Root = "Assets/Resources/Gameplay";
        public const string CatalogPath = Root + "/DemoCatalog.asset";
        public const string ScenePath = "Assets/Scenes/GASDemo.unity";
        static GASAssetBuilder()
        {
            EditorApplication.delayCall += BuildOnce;
            EditorApplication.playModeStateChanged += state => {if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += BuildOnce;};
        }
        private static void BuildOnce()
        {
            if (File.Exists(CatalogPath) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) {EditorApplication.delayCall += BuildOnce; return;}
            try {BuildAssets();} catch (Exception error) {Debug.LogException(error);}
        }
        [MenuItem("Tools/RogueLike25D/Build GAS sample assets")]
        private static void BuildAssetsMenu() {BuildAssets();}
        public static GASDemoCatalog BuildAssets()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GASDemoCatalog>(CatalogPath);
            if (existing) return existing;
            Directory.CreateDirectory(Root + "/Attributes"); Directory.CreateDirectory(Root + "/Abilities"); Directory.CreateDirectory(Root + "/Effects");
            AssetDatabase.Refresh();
            var player = Stats("Player", 120, 12, 8, 4);
            var enemy = Stats("Enemy", 100, 8, 0, 1.35f);
            var burn = Effect("Burning", EffectDuration.Timed, 3, 0.5f, new[] {"Debuff.Burning"}, new[] {Mod("Health",-3)});
            burn.maximumStacks = 3; burn.stacking = EffectStacking.BySource; burn.cueTag = "Cue.Burn"; burn.blockedTags = new[] {"Immunity.Burning"}; EditorUtility.SetDirty(burn);
            var focus = Effect("Focus", EffectDuration.Timed, 5, 0, new[] {"Buff.Focus"}, new[] {
                Mod("Attack",10),new EffectModifierData {attribute="MoveSpeed",operation=ModifierOperation.Multiply,magnitude=1.25f}});
            focus.stacking = EffectStacking.BySource; EditorUtility.SetDirty(focus);
            var shield = Effect("Shield", EffectDuration.Instant, 0, 0, Array.Empty<string>(),new[] {Mod("Shield",25)});
            var regeneration = Effect("EnergyRegeneration", EffectDuration.Infinite, 0, 0.5f, new[] {"Passive.EnergyRegeneration"},new[] {Mod("Energy",4)});
            regeneration.stacking = EffectStacking.BySource; EditorUtility.SetDirty(regeneration);
            Effect("Stun", EffectDuration.Timed,1.2f,0,new[] {"State.Stunned","Debuff.Stun"},Array.Empty<EffectModifierData>());
            var claw = Ability("Claw","Sword Slash","HOLD LMB",AbilityExecutionKind.SwordSlash,0,0.55f,0,18,1,2.1f);
            var ember = Ability("Ember","Ember","Q",AbilityExecutionKind.Projectile,15,1.5f,0.25f,24,0.6f,12);
            ember.targetEffects = new[] {burn}; EditorUtility.SetDirty(ember);
            var dash = Ability("Dash","Dash","SPACE",AbilityExecutionKind.Dash,20,2.5f,0,0,0,0);
            dash.cueColor = new Color(0.35f,0.72f,0.95f); EditorUtility.SetDirty(dash);
            var mend = Ability("Mend","Mend","E",AbilityExecutionKind.Heal,25,6,0.3f,35,0,0);
            mend.cueColor = new Color(0.35f,0.95f,0.5f); EditorUtility.SetDirty(mend);
            var focusAbility = Ability("Focus","Focus","R",AbilityExecutionKind.SelfEffects,20,8,0,0,0,0);
            focusAbility.selfEffects = new[] {focus,shield}; EditorUtility.SetDirty(focusAbility);
            var passive = Ability("Recovery","Recovery","",AbilityExecutionKind.Heal,0,1,0,2,0,0);
            passive.triggerEventTag = "Event.Combat.DamageDealt"; passive.showInHud = false;
            passive.blockedTags = new[] {"State.Dead","State.Stunned"}; passive.abilityTags = new[] {"Ability.Passive.Recovery"}; EditorUtility.SetDirty(passive);
            var enemyAttack = Ability("EnemyClaw","Bite","",AbilityExecutionKind.Melee,0,1.4f,0.3f,6,1,2.2f);
            var catalog = ScriptableObject.CreateInstance<GASDemoCatalog>();
            catalog.playerAttributes = player; catalog.enemyAttributes = enemy;
            catalog.playerAbilities = new[] {claw,ember,dash,mend,focusAbility,passive};
            catalog.enemyAttack = enemyAttack; catalog.energyRegeneration = regeneration;
            AssetDatabase.CreateAsset(catalog,CatalogPath);
            var tags = ScriptableObject.CreateInstance<GameplayTagCatalog>();
            tags.tags = new[] {"State.Dead","State.Stunned","State.Casting","State.Dashing","State.Invulnerable",
                "Buff.Focus","Debuff.Burning","Debuff.Stun","Immunity.Burning","Passive.EnergyRegeneration",
                "Cooldown.Claw","Cooldown.Ember","Cooldown.Dash","Cooldown.Mend","Cooldown.Focus","Cooldown.Recovery","Cooldown.EnemyClaw",
                "Cue.Hit","Cue.Heal","Cue.Burn","Event.Combat.DamageTaken","Event.Combat.DamageDealt","Damage.Fire","Damage.Physical"};
            AssetDatabase.CreateAsset(tags,Root+"/TagCatalog.asset");
            AssetDatabase.SaveAssets();
            Debug.Log("[GAS] Data assets ready: 2 attribute sets, 7 abilities, 5 effects and tag catalog.");
            return catalog;
        }
        private static AttributeSetAsset Stats(string name, float health, float attack, float armor, float speed)
        {
            var asset = ScriptableObject.CreateInstance<AttributeSetAsset>();
            asset.attributes = new[] {Attr("MaxHealth",health),Attr("Health",health,"MaxHealth"),Attr("MaxEnergy",100),Attr("Energy",100,"MaxEnergy"),
                Attr("Shield",0),Attr("Attack",attack),Attr("Armor",armor),Attr("MoveSpeed",speed)};
            AssetDatabase.CreateAsset(asset,Root+"/Attributes/"+name+".asset"); return asset;
        }
        private static AttributeDefinition Attr(string name, float value, string maximum = null)
        {return new AttributeDefinition {name=name,initialValue=value,maximumAttribute=maximum};}
        private static EffectModifierData Mod(string attribute, float amount)
        {return new EffectModifierData {attribute=attribute,magnitude=amount,operation=ModifierOperation.Add};}
        private static GameplayEffectAsset Effect(string id, EffectDuration durationPolicy, float duration,float period,string[] tags,EffectModifierData[] modifiers)
        {
            var asset = ScriptableObject.CreateInstance<GameplayEffectAsset>(); asset.effectId="Effect."+id;
            asset.durationPolicy=durationPolicy;asset.duration=duration;asset.period=period;asset.grantedTags=tags;asset.modifiers=modifiers;
            AssetDatabase.CreateAsset(asset,Root+"/Effects/"+id+".asset");return asset;
        }
        private static GameplayAbilityAsset Ability(string id,string display,string key,AbilityExecutionKind kind,float cost,float cooldown,float cast,float power,float coefficient,float range)
        {
            var asset=ScriptableObject.CreateInstance<GameplayAbilityAsset>();asset.abilityId=id;asset.displayName=display;asset.keyLabel=key;
            asset.executionKind=kind;asset.energyCost=cost;asset.cooldown=cooldown;asset.castTime=cast;asset.power=power;asset.attackCoefficient=coefficient;asset.range=range;
            asset.abilityTags=new[] {"Ability."+id};AssetDatabase.CreateAsset(asset,Root+"/Abilities/"+id+".asset");return asset;
        }

        [MenuItem("Tools/RogueLike25D/Create GAS demo scene")]
        public static void BuildScene()
        {
            if (File.Exists(ScenePath)) return;
            var catalog = BuildAssets();
            var original = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(0.65f,0.70f,0.75f);
                var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.name="Arena Ground";ground.transform.position=new Vector3(0,-0.18f,0);ground.transform.localScale=new Vector3(36,0.3f,36);
                var groundMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));groundMaterial.color=new Color(0.31f,0.42f,0.34f);groundMaterial.SetFloat("_Smoothness",0);
                Directory.CreateDirectory("Assets/Materials");const string materialPath="Assets/Materials/GASArenaGround.mat";
                if (!File.Exists(materialPath)) AssetDatabase.CreateAsset(groundMaterial,materialPath);else {UnityEngine.Object.DestroyImmediate(groundMaterial);groundMaterial=AssetDatabase.LoadAssetAtPath<Material>(materialPath);}
                ground.GetComponent<Renderer>().sharedMaterial=groundMaterial;
                var cameraObject=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));cameraObject.tag="MainCamera";
                var camera=cameraObject.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=4.2f;camera.nearClipPlane=0.1f;camera.farClipPlane=100;camera.allowMSAA=true;
                camera.transform.SetPositionAndRotation(new Vector3(0,10,-8),Quaternion.Euler(50,0,0));camera.backgroundColor=new Color(0.21f,0.28f,0.26f);
                var sun=new GameObject("Sun",typeof(Light));sun.transform.rotation=Quaternion.Euler(55,-30,0);sun.GetComponent<Light>().type=LightType.Directional;sun.GetComponent<Light>().intensity=1.4f;sun.GetComponent<Light>().shadows=LightShadows.Soft;
                string prefabPath=File.Exists("Assets/Prefabs/SootCharacterClean.prefab")?"Assets/Prefabs/SootCharacterClean.prefab":"Assets/Prefabs/SootCharacter.prefab";
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (!prefab) throw new InvalidOperationException("Soot character prefab is missing.");
                var player=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);player.name="Soot";player.transform.position=Vector3.up*0.03f;
                var movement=player.GetComponent<PlayerController25D>();movement.followCamera=camera;movement.cameraSize=4.2f;
                movement.paperVisual.rotation=camera.transform.rotation;
                var actor=player.AddComponent<AbilitySystemComponent>();actor.attributeSet=catalog.playerAttributes;actor.abilities=catalog.playerAbilities;actor.isPlayer=true;
                player.AddComponent<GASPlayerInput>();
                var systems=new GameObject("Gameplay Systems");systems.AddComponent<GASDemoBootstrap>().catalog=catalog;
                systems.AddComponent<GASHud>();
                EditorSceneManager.SaveScene(scene,ScenePath);
                EditorBuildSettings.scenes=new[] {new EditorBuildSettingsScene(ScenePath,true)};
                AssetDatabase.SaveAssets();
                Debug.Log("[GAS] Demo scene saved: "+ScenePath);
            }
            finally
            {
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
