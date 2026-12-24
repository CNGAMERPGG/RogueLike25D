using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using RogueLike25D.GAS;

namespace RogueLike25D.Editor
{
    [InitializeOnLoad]
    public static class SwordAssetUpgrade
    {
        static SwordAssetUpgrade()
        {
            EditorApplication.delayCall+=WhenReady;
            EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=WhenReady;};
        }
        private static void WhenReady()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=WhenReady;return;}
            if(!File.Exists(GASAssetBuilder.CatalogPath))return;
            try{Apply();}catch(Exception error){Debug.LogException(error);}
        }
        public static void Apply()
        {
            var sword=AssetDatabase.LoadAssetAtPath<GameplayAbilityAsset>(GASAssetBuilder.Root+"/Abilities/Claw.asset");
            if(sword&&sword.executionKind==AbilityExecutionKind.Melee)
            {
                sword.executionKind=AbilityExecutionKind.SwordSlash;sword.displayName="Sword Slash";sword.keyLabel="HOLD LMB";
                sword.energyCost=0;sword.cooldown=0.55f;sword.castTime=0;sword.range=2.1f;
                sword.abilityTags=new[] {"Ability.Claw","Ability.Attack.Sword"};EditorUtility.SetDirty(sword);
            }
            var stats=AssetDatabase.LoadAssetAtPath<AttributeSetAsset>(GASAssetBuilder.Root+"/Attributes/Player.asset");
            if(stats&&!Array.Exists(stats.attributes,item=>item.name=="Level"))
            {
                var values=new List<AttributeDefinition>(stats.attributes);values.Add(new AttributeDefinition{name="Level",initialValue=1,minimum=1,maximum=100});
                stats.attributes=values.ToArray();EditorUtility.SetDirty(stats);
            }
            const string path=GASAssetBuilder.Root+"/SwordSlash.mat";
            if(!File.Exists(path))
            {
                var shader=Shader.Find("RogueLike25D/SwordSlash");if(!shader)throw new Exception("SwordSlash shader not imported.");
                AssetDatabase.CreateAsset(new Material(shader),path);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
