using UnityEngine;
namespace RogueLike25D.GAS{public sealed class GunnerArtLibrary:ScriptableObject{public float height=2.35f;public Sprite[] poses;public Sprite[] icons;public Sprite portrait;public Material material;public bool IsReady=>poses!=null&&poses.Length==20&&System.Array.TrueForAll(poses,s=>s)&&material;}}
