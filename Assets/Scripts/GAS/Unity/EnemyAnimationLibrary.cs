using System;
using UnityEngine;
namespace RogueLike25D.GAS
{
    [Serializable] public sealed class EnemyDirectionArt
    {
        public string direction;
        public Sprite[] parts;
        public Material material;
    }
    [CreateAssetMenu(menuName="RogueLike25D/Enemy paper animation library")]
    public sealed class EnemyAnimationLibrary:ScriptableObject
    {
        public bool ranged;
        public EnemyDirectionArt[] directions;
        public bool IsReady
        {
            get
            {
                if(directions==null||directions.Length!=5)return false;
                foreach(var direction in directions)
                {
                    if(direction==null||direction.parts==null||direction.parts.Length!=9||!direction.material)return false;
                    foreach(var part in direction.parts)if(!part)return false;
                }
                return true;
            }
        }
    }
}
