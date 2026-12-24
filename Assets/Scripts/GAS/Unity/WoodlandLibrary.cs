using System;
using UnityEngine;
namespace RogueLike25D.GAS
{
    [Serializable] public sealed class WoodlandDefinition
    {
        public string id;public Sprite sprite;public Material material;public GameObject prefab;
        public float height,radius,blockerHeight;public bool solid,canopy;
    }
    public sealed class WoodlandLibrary:ScriptableObject
    {
        public WoodlandDefinition[] props;public Material ground,shadow;public Mesh shadowMesh;public int obstacleLayer;
        public bool IsReady=>props!=null&&props.Length==9&&ground&&shadow&&shadowMesh&&Array.TrueForAll(props,p=>p.sprite&&p.material);
    }
}
