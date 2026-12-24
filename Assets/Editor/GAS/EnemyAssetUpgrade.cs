using System.IO;
using UnityEditor;
using UnityEngine;
using RogueLike25D.GAS;
namespace RogueLike25D.Editor
{
    [InitializeOnLoad]
    public static class EnemyAssetUpgrade
    {
        static EnemyAssetUpgrade(){EditorApplication.delayCall+=Ready;}
        private static void Ready()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Ready;return;}
            if(EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(GASAssetBuilder.CatalogPath))return;
            Apply();
        }
        public static void Apply()
        {
            const string path="Assets/Resources/Gameplay/Abilities/EnemyEmberBolt.asset";
            var asset=AssetDatabase.LoadAssetAtPath<GameplayAbilityAsset>(path);
            if(!asset)
            {
                asset=ScriptableObject.CreateInstance<GameplayAbilityAsset>();
                asset.abilityId=EnemyRangedCombat.AbilityId;asset.displayName="余烬弹";asset.keyLabel="";asset.showInHud=false;
                asset.executionKind=AbilityExecutionKind.Projectile;asset.energyCost=0;asset.cooldown=2.6f;asset.castTime=0.45f;
                asset.range=13;asset.projectileSpeed=6.5f;asset.power=5;asset.attackCoefficient=0.75f;
                asset.abilityTags=new[]{"Ability.Enemy.Projectile"};
                asset.blockedTags=new[]{"State.Dead","State.Stunned","State.Casting","State.HitReact"};
                asset.cancelOnTags=new[]{"State.Dead","State.Stunned","State.HitReact"};
                asset.cueColor=new Color(1,0.48f,0.06f);AssetDatabase.CreateAsset(asset,path);
            }
            var catalog=AssetDatabase.LoadAssetAtPath<GASDemoCatalog>(GASAssetBuilder.CatalogPath);
            if(catalog&&catalog.enemyBolt!=asset){catalog.enemyBolt=asset;EditorUtility.SetDirty(catalog);}
            AssetDatabase.SaveAssets();
        }
    }
}
