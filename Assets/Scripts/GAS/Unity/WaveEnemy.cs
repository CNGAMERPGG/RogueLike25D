using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class WaveEnemy:MonoBehaviour
    {
        public EnemyWaveDirector owner;
        public AbilitySystemComponent actor;
        public int tier;public RogueLike25D.GAS.Core.EliteAppearance eliteAppearance;
        public bool ranged,rush,elite,encircler,heavy;
        public bool IsTracking=>!rush&&!encircler;
        public int Recycles{get;internal set;}
        internal float offscreenAge,nextRecycle;
        public Material ownedMaterial;
        private void OnDestroy()
        {
            if(owner)owner.Unregister(this);
            if(ownedMaterial)Destroy(ownedMaterial);
        }
    }
}
