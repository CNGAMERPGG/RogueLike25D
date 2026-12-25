using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class SpiderBossArt:ScriptableObject
    {
        public Sprite[] poses;public Material material;
        public bool IsReady{get{if(poses==null||poses.Length!=6||!material)return false;foreach(var sprite in poses)if(!sprite)return false;return true;}}
    }
}