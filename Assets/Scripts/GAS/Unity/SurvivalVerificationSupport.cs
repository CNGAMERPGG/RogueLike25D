using UnityEngine;
namespace RogueLike25D.GAS
{
    public static class SurvivalVerificationSupport
    {
        public static void PrepareSandbox()
        {
            var waves=Object.FindAnyObjectByType<EnemyWaveDirector>();if(waves){waves.autoTick=false;waves.ClearEnemies();}
            var bootstrap=Object.FindAnyObjectByType<GASDemoBootstrap>();if(bootstrap)bootstrap.CreateTrainingTargets();
        }
    }
}
