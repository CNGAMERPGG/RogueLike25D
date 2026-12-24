using System;
using UnityEngine;
using RogueLike25D.GAS.Core;

namespace RogueLike25D.GAS
{
    [Serializable]
    public sealed class AttributeDefinition
    {
        public string name;
        public float initialValue, minimum;
        public float maximum = 1000000f;
        public string maximumAttribute;
    }
    [CreateAssetMenu(menuName = "RogueLike25D/GAS/Attribute Set")]
    public sealed class AttributeSetAsset : ScriptableObject
    {
        public AttributeDefinition[] attributes;
        public void Initialize(GameplayAttributeSet target)
        {
            foreach (var attribute in attributes)
                target.Define(attribute.name, attribute.initialValue, attribute.minimum, attribute.maximum,
                    string.IsNullOrWhiteSpace(attribute.maximumAttribute) ? null : attribute.maximumAttribute);
        }
    }
}
