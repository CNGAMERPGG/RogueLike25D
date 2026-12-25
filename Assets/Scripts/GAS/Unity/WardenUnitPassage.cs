using UnityEngine;
namespace RogueLike25D.GAS
{
    public static class WardenUnitPassage
    {
        // Register in either spawn order, including NPC controllers re-enabled by recycling.
        public static void NotifySpawned(AbilitySystemComponent unit)
        {
            if(!unit||unit.isPlayer)return;
            var marker=unit.GetComponent<WaveEnemy>();bool warden=marker&&marker.encircler;
            var body=unit.GetComponent<CharacterController>();if(!body||!body.enabled)return;
            foreach(var other in AbilitySystemComponent.Actors)
            {
                if(!other||other==unit||other.isPlayer||!other.gameObject.activeInHierarchy)continue;
                var tag=other.GetComponent<WaveEnemy>();if(!warden&&!(tag&&tag.encircler))continue;
                var collider=other.GetComponent<CharacterController>();
                if(collider&&collider.enabled)Physics.IgnoreCollision(body,collider,true);
            }
        }
    }
}
