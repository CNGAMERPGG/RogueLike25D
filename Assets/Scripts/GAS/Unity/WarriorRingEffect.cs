using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class WarriorRingEffect:MonoBehaviour
    {
        private const int Segments=180,Bands=12;private Mesh mesh;private Material material;private float age;
        private readonly Vector3[] vertices=new Vector3[(Segments+1)*Bands];private readonly Color[] colors=new Color[(Segments+1)*Bands];
        private readonly Vector2[] uv=new Vector2[(Segments+1)*Bands];private readonly LineRenderer[] scuffs=new LineRenderer[8];
        public float Radius{get;private set;}public bool Ultimate{get;private set;}public float Duration=>Ultimate?.65f:.36f;
        public static void Spawn(Vector3 point,float radius,Color color,bool ultimate=false)
        {
            var root=new GameObject("Ink radial slash",typeof(MeshFilter),typeof(MeshRenderer));root.transform.position=point+Vector3.up*.18f;
            var ring=root.AddComponent<WarriorRingEffect>();ring.Radius=radius;ring.Ultimate=ultimate;
            ring.mesh=new Mesh{name="Three broken dry brush sweeps"};ring.mesh.MarkDynamic();var indices=new int[Segments*(Bands-1)*6];int k=0;
            for(int i=0;i<Segments;i++)for(int b=0;b<Bands-1;b++){int a=i*Bands+b,c=(i+1)*Bands+b;indices[k++]=a;indices[k++]=c;indices[k++]=a+1;indices[k++]=a+1;indices[k++]=c;indices[k++]=c+1;}
            ring.mesh.vertices=ring.vertices;ring.mesh.triangles=indices;root.GetComponent<MeshFilter>().sharedMesh=ring.mesh;
            ring.material=new Material(Resources.Load<Material>("Gameplay/InkDryBrush"));var renderer=root.GetComponent<MeshRenderer>();renderer.sharedMaterial=ring.material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            for(int i=0;i<ring.scuffs.Length;i++)ring.scuffs[i]=InkCombatStyle.Line(root.transform,"Tangential dry ink hatch "+i,InkCombatStyle.Ink,ultimate?.065f:.035f,7,true);
            ring.Render();
        }
        private void Render()
        {
            float t=Mathf.Clamp01(age/Duration),fade=Mathf.Pow(1-t,1.1f);float r=Radius*(Ultimate?Mathf.Lerp(.55f,1,Mathf.Clamp01(t*5)):.82f+.18f*Mathf.Clamp01(t*4));
            for(int i=0;i<=Segments;i++)
            {
                float u=(float)i/Segments,a=u*Mathf.PI*2,wave=1+Mathf.Sin(a*17+.4f)*.005f+Mathf.Sin(a*31)*.002f;
                float pressure=.84f+.16f*Mathf.Sin(a*3+.4f);float width=(Ultimate?.20f:.18f)*pressure;
                for(int b=0;b<Bands;b++)
                {
                    float v=(float)b/(Bands-1);int n=i*Bands+b;
                    vertices[n]=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(r*(1-width+width*v)*wave);
                    uv[n]=new Vector2(u*3,v);colors[n]=new Color(1,1,1,fade);
                }
            }
            mesh.vertices=vertices;mesh.colors=colors;mesh.uv=uv;mesh.RecalculateBounds();
            for(int j=0;j<scuffs.Length;j++)
            {
                float start=(j/3)*2.094f+.28f+(j%3)*.14f;
                for(int i=0;i<7;i++){float a=start+i*.018f;float q=r*(1.018f+j%3*.018f)+Mathf.Sin(i*1.6f+j)*Radius*.002f;scuffs[j].SetPosition(i,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*q);}
                var c=InkCombatStyle.Ink;c.a=fade*.85f;scuffs[j].startColor=scuffs[j].endColor=c;
            }
        }
        private void Update(){if(PlayerProgression.ChoiceOpen)return;age+=Time.deltaTime;Render();if(age>=Duration)Destroy(gameObject);}
        private void OnDestroy(){if(mesh)Destroy(mesh);if(material)Destroy(material);}
    }
}