using UnityEngine;using UnityEngine.UI;
namespace RogueLike25D.GAS
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ElitePointerGraphic:MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();Quad(vh,new Vector2(0,22),new Vector2(-17,-13),new Vector2(0,-5),new Vector2(17,-13),InkUI.Charcoal);Quad(vh,new Vector2(0,16),new Vector2(-11,-8),new Vector2(0,-2),new Vector2(11,-8),InkUI.Gold);
        }
        private static void Quad(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint){int n=v.currentVertCount;v.AddVert(a,tint,Vector2.zero);v.AddVert(b,tint,Vector2.zero);v.AddVert(c,tint,Vector2.zero);v.AddVert(d,tint,Vector2.zero);v.AddTriangle(n,n+1,n+2);v.AddTriangle(n,n+2,n+3);}
    }
}