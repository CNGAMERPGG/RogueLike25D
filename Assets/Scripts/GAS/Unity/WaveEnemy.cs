using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class WaveEnemy:MonoBehaviour
    {
        public EnemyWaveDirector owner;
        public AbilitySystemComponent actor;
        public int tier;
        public Material ownedMaterial;
        private void OnDestroy()
        {
            if(owner)owner.Unregister(this);
            var renderer=GetComponent<Renderer>();
            if(renderer&&renderer.sharedMaterial&&renderer.sharedMaterial!=ownedMaterial)Destroy(renderer.sharedMaterial);
            if(ownedMaterial)Destroy(ownedMaterial);
        }
    }
}
