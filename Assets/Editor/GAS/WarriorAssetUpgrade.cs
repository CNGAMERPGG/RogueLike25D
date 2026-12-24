using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using RogueLike25D.GAS;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.Editor
{
    [InitializeOnLoad]
    public static class WarriorAssetUpgrade
    {
        static WarriorAssetUpgrade(){EditorApplication.delayCall+=Ready;}
        private static void Ready(){if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Ready;return;}if(EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(GASAssetBuilder.CatalogPath))return;Apply();}
        public static void Apply()
        {
            const string folder="Assets/Resources/Gameplay/Abilities/Warrior";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
            var assets=new GameplayAbilityAsset[7];string[] names={"踏风斩","血怒狂战","弧光斩","蓄力弧光","疾风突袭","无敌","环月终斩"};
            for(int i=0;i<7;i++)
            {
                var action=(WarriorAction)i;string path=folder+"/"+action+".asset";var asset=AssetDatabase.LoadAssetAtPath<GameplayAbilityAsset>(path);
                if(!asset){asset=ScriptableObject.CreateInstance<GameplayAbilityAsset>();asset.abilityId=WarriorRules.Id(action);asset.displayName=names[i];asset.keyLabel=i==6?"R":((i/2+1)+(i%2==0?" LMB":" RMB"));asset.executionKind=AbilityExecutionKind.Warrior;asset.warriorAction=action;asset.cooldown=WarriorRules.Cooldown(action,new WarriorLoadout(),0);asset.castTime=0;asset.energyCost=0;asset.abilityTags=new[]{"Ability.Warrior."+action};AssetDatabase.CreateAsset(asset,path);}
                float baseline=WarriorRules.Cooldown(action,new WarriorLoadout(),0);
                if(!Mathf.Approximately(asset.cooldown,baseline)){asset.cooldown=baseline;EditorUtility.SetDirty(asset);}
                assets[i]=asset;
            }
            var catalog=AssetDatabase.LoadAssetAtPath<GASDemoCatalog>(GASAssetBuilder.CatalogPath);
            if(catalog){bool same=catalog.playerAbilities.Length==7;for(int i=0;i<7&&same;i++)same=catalog.playerAbilities[i]==assets[i];if(!same){catalog.playerAbilities=assets;EditorUtility.SetDirty(catalog);}}
            AssetDatabase.SaveAssets();
        }
    }
}
