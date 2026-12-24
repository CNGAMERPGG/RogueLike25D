using UnityEngine;

namespace RogueLike25D.GAS
{
    [CreateAssetMenu(menuName = "RogueLike25D/GAS/Demo Catalog")]
    public sealed class GASDemoCatalog : ScriptableObject
    {
        public AttributeSetAsset playerAttributes, enemyAttributes;
        public GameplayAbilityAsset[] playerAbilities;
        public GameplayAbilityAsset enemyAttack,enemyBolt;
        public GameplayEffectAsset energyRegeneration;
    }
}
