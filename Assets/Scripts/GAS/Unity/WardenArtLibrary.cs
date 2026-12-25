using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class WardenArtLibrary:ScriptableObject
    {
        public Sprite[] idle,walk;public Material material;
        public bool IsReady{get{if(idle==null||walk==null||idle.Length!=5||walk.Length!=5||!material)return false;for(int i=0;i<5;i++)if(!idle[i]||!walk[i])return false;return true;}}
    }
}