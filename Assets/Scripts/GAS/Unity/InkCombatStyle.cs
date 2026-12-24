using UnityEngine;
namespace RogueLike25D.GAS
{
    // A: paper ivory and charcoal. Shape and motion identify buffs, not a colour glow.
    public static class InkCombatStyle
    {
        public static Color Ink=>new Color(.12f,.115f,.105f);
        public static Color Bone=>new Color(.98f,.96f,.90f);
        public static Color Dust=>new Color(.54f,.52f,.47f);
        public static LineRenderer Line(Transform parent,string name,Color color,float width,int points,bool local=false)
        {
            var go=new GameObject(name,typeof(LineRenderer));go.transform.SetParent(parent,false);var line=go.GetComponent<LineRenderer>();
            line.sharedMaterial=Resources.Load<Material>("Gameplay/InkDryBrush");line.textureMode=LineTextureMode.Stretch;line.useWorldSpace=!local;line.positionCount=points;
            line.widthMultiplier=width;line.startColor=line.endColor=color;line.numCapVertices=2;line.numCornerVertices=2;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;line.sortingOrder=8;return line;
        }
    }
}