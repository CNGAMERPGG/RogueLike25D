using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public static class TimePacingRuntimeVerification
    {
        public static IEnumerator Run(AbilitySystemComponent player,PlayerProgression progress,EnemyWaveDirector waves,Action<bool,string> check)
        {
            waves.autoTick=false;waves.specialEncounters=false;waves.ClearEnemies();foreach(var orb in new List<ExperienceOrb>(ExperienceOrb.Active))if(orb)UnityEngine.Object.Destroy(orb.gameObject);yield return null;
            float delay=waves.initialDelay;waves.initialDelay=9999;waves.Initialize(player,Resources.Load<GASDemoCatalog>("Gameplay/DemoCatalog"));progress.SetDebugLevel(1);player.ResetVitals();
            var ui=UnityEngine.Object.FindAnyObjectByType<UpgradeSelectionUI>();int previous=progress.State.Level;
            for(int second=1;second<=240;second++)
            {
                waves.Tick(1);int minute=(second-1)/60;int pickups=minute==0?(second%2==0?1:0):minute==1?2:minute==2?8:12;
                for(int i=0;i<pickups;i++){checkOnce(progress.TryAddLootExperience(20,out _));while(PlayerProgression.ChoiceOpen)ui.Select(0);}
                if(second%60==0){int upgraded=progress.State.Level-previous;check(upgraded>=3&&upgraded<=4,"minute "+(minute+1)+" has 3-4 real ordinary upgrades despite increasing pickup throughput");previous=progress.State.Level;}
                if(second%20==0)yield return null;
            }
            check(progress.LootPacing.Granted==1980&&progress.State.TotalExperience==1980,"runtime loot path awards 1980 XP over four combat minutes instead of multiplying with kill count");
            long earned=progress.LootPacing.Granted;int level=progress.State.Level;progress.GrantEliteReward();check(progress.State.Level==level+1&&progress.LootPacing.Granted==earned,"elite reward remains separate from ordinary time allowance");while(PlayerProgression.ChoiceOpen)ui.Select(0);
            progress.AddExperience(progress.State.ExperienceNeeded);float paused=waves.Elapsed;waves.Tick(120);check(!progress.TryAddLootExperience(20,out _)&&waves.Elapsed==paused&&progress.LootPacing.Granted==earned,"upgrade pause neither advances pacing nor accepts new gameplay loot");while(PlayerProgression.ChoiceOpen)ui.Select(0);
            progress.SetDebugLevel(1);waves.Tick(600);check(progress.State.Level==1&&progress.State.TotalExperience==0,"waiting alone never grants XP or upgrades");progress.TryAddLootExperience(int.MaxValue,out int first);progress.TryAddLootExperience(int.MaxValue,out int secondReward);check(first==75&&secondReward==0&&progress.State.Level==1,"long inactivity and a hoard of loot cannot stockpile a multi-level burst");
            progress.SetDebugLevel(1);waves.Tick(1);var item=ExperienceOrb.Spawn(player.transform.position,20);item.enabled=false;typeof(ExperienceOrb).GetField("age",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(item,.5f);item.transform.position=player.transform.position+Vector3.up*.22f;check(item.TryCollect(progress)&&item.GrantedValue==8&&progress.State.Experience==8,"actual orb records the scaled award used by its XP popup rather than its raw value");check(!item.TryCollect(progress),"a paced orb cannot award twice");yield return null;
            waves.ClearEnemies();waves.initialDelay=delay;waves.Initialize(player,Resources.Load<GASDemoCatalog>("Gameplay/DemoCatalog"));progress.SetDebugLevel(1);player.ResetVitals();
        }
        private static void checkOnce(bool accepted){if(!accepted)throw new InvalidOperationException("Paced loot unexpectedly refused outside a modal");}
    }
}