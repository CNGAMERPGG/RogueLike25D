using UnityEngine;
namespace RogueLike25D.GAS
{
    public static class InkCombatStyle
    {
        public static Color Ink=>new Color(.105f,.075f,.055f);
        public static Color Bone=>new Color(.94f,.85f,.67f);
        public static Color Rust=>new Color(.66f,.245f,.15f);
        public static Color Gold=>new Color(.95f,.68f,.29f);
        public static Color Dust=>new Color(.56f,.46f,.31f);
        public static LineRenderer Line(Transform parent,string name,Color color,float width,int points,bool local=false)
        {
            var go=new GameObject(name,typeof(LineRenderer));go.transform.SetParent(parent,false);var line=go.GetComponent<LineRenderer>();
            line.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");line.useWorldSpace=!local;line.positionCount=points;
            line.widthMultiplier=width;line.startColor=line.endColor=color;line.numCapVertices=2;line.numCornerVertices=2;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;line.sortingOrder=8;return line;
        }
    }
}
