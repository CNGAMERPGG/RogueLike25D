using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class EliteArtLibrary:ScriptableObject
    {
        public Sprite[] idle,walk,cast;public Material material;public float height;
        public bool IsReady{get{if(!material||height<=0||idle==null||walk==null||cast==null||idle.Length!=5||walk.Length!=5||cast.Length!=5)return false;for(int i=0;i<5;i++)if(!idle[i]||!walk[i]||!cast[i])return false;return true;}}
    }
}