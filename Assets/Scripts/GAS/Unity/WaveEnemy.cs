using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class WaveEnemy:MonoBehaviour
    {
        public EnemyWaveDirector owner;
        public AbilitySystemComponent actor;
        public int tier;
        public bool ranged,rush,elite;
        public Material ownedMaterial;
        private void OnDestroy()
        {
            if(owner)owner.Unregister(this);
            if(ownedMaterial)Destroy(ownedMaterial);
        }
    }
}
