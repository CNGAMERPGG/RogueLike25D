using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace RogueLike25D.GAS
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class InkGraphic : MaskableGraphic
    {
        public enum Form { Panel, Circle, Ring, Sector, Diamond }
        [SerializeField] public Form form;
        [SerializeField] private float amount=1;
        public float thickness=3;
        public const float FeatherPixels=.85f;
        public bool smoothEdges=true;
        public float Fraction {get=>amount;set{value=Mathf.Clamp01(value);if(Mathf.Abs(amount-value)>.0001f){amount=value;SetVerticesDirty();}}}
        protected override void OnEnable(){if(!TryGetComponent<CanvasRenderer>(out _))gameObject.AddComponent<CanvasRenderer>();base.OnEnable();}
        private float Feather
        {
            get
            {
                float scale=canvas?canvas.scaleFactor*Mathf.Abs(rectTransform.lossyScale.x/Mathf.Max(.00001f,Mathf.Abs(canvas.transform.lossyScale.x))):1;
                return FeatherPixels/Mathf.Max(.01f,scale);
            }
        }
        private void Fringe(VertexHelper mesh,IList<Vector2> points)
        {
            int count=points.Count;if(!smoothEdges||count<3)return;int start=mesh.currentVertCount;float width=Feather;
            var clear=color;clear.a=0;
            for(int i=0;i<count;i++)
            {
                var p=points[i];var a=(p-points[(i+count-1)%count]).normalized;var b=(points[(i+1)%count]-p).normalized;
                var normalA=new Vector2(-a.y,a.x);var normalB=new Vector2(-b.y,b.x);var miter=(normalA+normalB).normalized;
                float d=Mathf.Max(.5f,Vector2.Dot(miter,normalB));
                mesh.AddVert(p,color,Vector2.zero);mesh.AddVert(p+miter*(width/d),clear,Vector2.zero);
            }
            for(int i=0;i<count;i++){int n=start+i*2,next=start+(i+1)%count*2;mesh.AddTriangle(n,next,next+1);mesh.AddTriangle(n,next+1,n+1);}
        }
        private void Solid(VertexHelper mesh,IList<Vector2> points,Vector2 centre)
        {
            int start=mesh.currentVertCount;mesh.AddVert(centre,color,Vector2.zero);
            foreach(var p in points)mesh.AddVert(p,color,Vector2.zero);
            for(int i=0;i<points.Count;i++)mesh.AddTriangle(start,start+i+1,start+(i+1)%points.Count+1);
            Fringe(mesh,points);
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var r=rectTransform.rect;var c=r.center;if(r.width<=0||r.height<=0)return;
            if(form==Form.Panel||form==Form.Diamond)
            {
                float bx=Mathf.Min(.3f,12/r.width),by=Mathf.Min(.3f,12/r.height);
                Vector2[] points=form==Form.Diamond?new[]{new Vector2(0,1),new Vector2(1,0),new Vector2(0,-1),new Vector2(-1,0)}:
                    new[]{new Vector2(-1+bx,1),new Vector2(1-bx,1),new Vector2(1,1-by),new Vector2(1,-1+by),new Vector2(1-bx,-1),new Vector2(-1+bx,-1),new Vector2(-1,-1+by),new Vector2(-1,1-by)};
                for(int i=0;i<points.Length;i++)points[i]=c+Vector2.Scale(points[i],r.size*.5f);
                Solid(mesh,points,c);return;
            }
            if(amount<=0)return;int steps=Mathf.Max(2,Mathf.CeilToInt(128*amount));bool full=amount>=.99999f;
            float rx=r.width*.5f,ry=r.height*.5f;var outer=new List<Vector2>(steps+1);var inner=new List<Vector2>(steps+1);
            for(int i=0;i<=steps;i++)
            {
                float a=(90-360*amount*i/steps)*Mathf.Deg2Rad;float x=Mathf.Cos(a),y=Mathf.Sin(a);
                outer.Add(c+new Vector2(x*rx,y*ry));inner.Add(c+new Vector2(x*Mathf.Max(0,rx-thickness),y*Mathf.Max(0,ry-thickness)));
            }
            if(form!=Form.Ring)
            {
                if(full)outer.RemoveAt(outer.Count-1);else outer.Add(c);
                Solid(mesh,outer,c);return;
            }
            for(int i=0;i<outer.Count;i++){mesh.AddVert(outer[i],color,Vector2.zero);mesh.AddVert(inner[i],color,Vector2.zero);if(i>0){int n=i*2;mesh.AddTriangle(n-2,n,n+1);mesh.AddTriangle(n-2,n+1,n-1);}}
            if(full){outer.RemoveAt(outer.Count-1);inner.RemoveAt(inner.Count-1);inner.Reverse();Fringe(mesh,outer);Fringe(mesh,inner);}
            else{inner.Reverse();outer.AddRange(inner);Fringe(mesh,outer);}
        }
    }
}
