using UnityEngine;
namespace RogueLike25D.GAS
{
    [CreateAssetMenu(menuName="RogueLike25D/Player weapon artwork")]
    public sealed class PlayerWeaponLibrary:ScriptableObject
    {
        public Sprite blade,scabbard,hilt;
        public Material material;
        public bool IsReady=>blade&&scabbard&&hilt&&material;
    }
}
