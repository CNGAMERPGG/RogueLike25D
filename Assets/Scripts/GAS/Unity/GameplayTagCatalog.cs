using UnityEngine;
using RogueLike25D.GAS.Core;

namespace RogueLike25D.GAS
{
    [CreateAssetMenu(menuName = "RogueLike25D/GAS/Tag Catalog")]
    public sealed class GameplayTagCatalog : ScriptableObject
    {
        public string[] tags;
        public bool Contains(string query)
        {if (tags != null) foreach (var tag in tags) if (GameplayTag.Matches(tag, query)) return true; return false;}
    }
}
