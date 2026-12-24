using UnityEngine;
using UnityEngine.UI;
namespace RogueLike25D.GAS
{
    // Native UI geometry keeps borders and clocks crisp at any window size.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class InkGraphic : MaskableGraphic
    {
        public enum Form { Panel, Circle, Ring, Sector, Diamond }
        [SerializeField] public Form form;
        [SerializeField] private float amount=1;
        public float thickness=3;
        public float Fraction {get=>amount;set{value=Mathf.Clamp01(value);if(Mathf.Abs(amount-value)>0.0001f){amount=value;SetVerticesDirty();}}}
        protected override void OnEnable()
        {
            // Existing editor objects can predate the dependency declaration.
            if(!TryGetComponent<CanvasRenderer>(out _))gameObject.AddComponent<CanvasRenderer>();
            base.OnEnable();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;var c=r.center;
            if(form==Form.Panel||form==Form.Diamond)
            {
                float bx=Mathf.Min(.3f,12/Mathf.Max(.001f,r.width)),by=Mathf.Min(.3f,12/Mathf.Max(.001f,r.height));
                Vector2[] points=form==Form.Diamond?new[]{new Vector2(0,1),new Vector2(1,0),new Vector2(0,-1),new Vector2(-1,0)}:
                    new[]{new Vector2(-1+bx,1),new Vector2(1-bx,1),new Vector2(1,1-by),new Vector2(1,-1+by),new Vector2(1-bx,-1),new Vector2(-1+bx,-1),new Vector2(-1,-1+by),new Vector2(-1,1-by)};
                vh.AddVert(c,color,Vector2.zero);
                foreach(var p in points)vh.AddVert(c+Vector2.Scale(p,r.size*.5f),color,Vector2.zero);
                for(int i=0;i<points.Length;i++)vh.AddTriangle(0,i+1,(i+1)%points.Length+1);
                return;
            }
            if(amount<=0)return;
            float rx=r.width*.5f,ry=r.height*.5f;
            int steps=Mathf.Max(1,Mathf.CeilToInt(96*amount));
            bool ring=form==Form.Ring;
            for(int i=0;i<=steps;i++)
            {
                float angle=(90-360*amount*i/steps)*Mathf.Deg2Rad;var p=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                vh.AddVert(c+new Vector2(p.x*rx,p.y*ry),color,Vector2.zero);
                vh.AddVert(ring?c+new Vector2(p.x*Mathf.Max(0,rx-thickness),p.y*Mathf.Max(0,ry-thickness)):c,color,Vector2.zero);
                if(i>0){int n=i*2;vh.AddTriangle(n-2,n,n+1);vh.AddTriangle(n-2,n+1,n-1);}
            }
        }
    }
}
