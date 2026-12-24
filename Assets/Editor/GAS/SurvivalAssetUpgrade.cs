using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using RogueLike25D.GAS;
namespace RogueLike25D.Editor
{
    [InitializeOnLoad]
    public static class SurvivalAssetUpgrade
    {
        static SurvivalAssetUpgrade(){EditorApplication.delayCall+=Ready;}
        private static void Ready()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Ready;return;}
            if(EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(GASAssetBuilder.CatalogPath))return;
            Apply();
        }
        public static void Apply()
        {
            var current=AssetDatabase.LoadAssetAtPath<GASDemoCatalog>(GASAssetBuilder.CatalogPath);if(current&&Array.Exists(current.playerAbilities,entry=>entry&&entry.executionKind==AbilityExecutionKind.Warrior))return;
            const string path="Assets/Resources/Gameplay/Abilities/CrescentSlash.asset";
            var ability=AssetDatabase.LoadAssetAtPath<GameplayAbilityAsset>(path);
            if(!ability)
            {
                ability=ScriptableObject.CreateInstance<GameplayAbilityAsset>();ability.abilityId="CrescentSlash";ability.displayName="Arc Slash";ability.keyLabel="F";
                ability.executionKind=AbilityExecutionKind.ArcSlash;ability.energyCost=0;ability.cooldown=6;ability.castTime=0;ability.power=90;ability.attackCoefficient=2;ability.range=3.2f;
                ability.abilityTags=new[]{"Ability.Attack.Active.ArcSlash"};ability.cueColor=new Color(1,0.8f,0.25f);
                AssetDatabase.CreateAsset(ability,path);
            }
            var catalog=AssetDatabase.LoadAssetAtPath<GASDemoCatalog>(GASAssetBuilder.CatalogPath);
            if(catalog&&!Array.Exists(catalog.playerAbilities,entry=>entry&&entry.abilityId==ability.abilityId))
            {
                var list=new List<GameplayAbilityAsset>(catalog.playerAbilities);list.Add(ability);catalog.playerAbilities=list.ToArray();EditorUtility.SetDirty(catalog);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
