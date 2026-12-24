using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class WarriorRingEffect:MonoBehaviour
    {
        private const int Segments=160,Bands=12;private Mesh mesh;private Material material;private float age;private Color tint;
        private readonly Vector3[] vertices=new Vector3[(Segments+1)*Bands];private readonly Color[] colors=new Color[(Segments+1)*Bands];
        private readonly LineRenderer[] scuffs=new LineRenderer[8];
        public float Radius{get;private set;}public bool Ultimate{get;private set;}public float Duration=>Ultimate?.65f:.36f;
        public static void Spawn(Vector3 point,float radius,Color color,bool ultimate=false)
        {
            var root=new GameObject("Ink radial slash",typeof(MeshFilter),typeof(MeshRenderer));root.transform.position=point+Vector3.up*.18f;
            var ring=root.AddComponent<WarriorRingEffect>();ring.Radius=radius;ring.tint=color;ring.Ultimate=ultimate;
            ring.mesh=new Mesh{name="Broken brush ring"};ring.mesh.MarkDynamic();var indices=new int[Segments*(Bands-1)*6];int k=0;
            for(int i=0;i<Segments;i++)for(int b=0;b<Bands-1;b++){int a=i*Bands+b,c=(i+1)*Bands+b;indices[k++]=a;indices[k++]=c;indices[k++]=a+1;indices[k++]=a+1;indices[k++]=c;indices[k++]=c+1;}
            ring.mesh.vertices=ring.vertices;ring.mesh.triangles=indices;root.GetComponent<MeshFilter>().sharedMesh=ring.mesh;
            ring.material=new Material(Resources.Load<Material>("Gameplay/SwordSlash"));var renderer=root.GetComponent<MeshRenderer>();renderer.sharedMaterial=ring.material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            for(int i=0;i<ring.scuffs.Length;i++)ring.scuffs[i]=InkCombatStyle.Line(root.transform,"Ground brush scuff "+i,i%3==0?InkCombatStyle.Rust:InkCombatStyle.Ink,ultimate?.09f:.055f,4,true);
            ring.Render();
        }
        private void Render()
        {
            float t=Mathf.Clamp01(age/Duration),fade=Mathf.Pow(1-t,1.1f);float r=Radius*(Ultimate?Mathf.Lerp(.55f,1,Mathf.Clamp01(t*5)):.82f+.18f*Mathf.Clamp01(t*4));
            float[] band={.84f,.845f,.867f,.869f,.885f,.887f,.965f,.967f,.979f,.981f,.995f,1};
            for(int i=0;i<=Segments;i++)
            {
                float a=i*Mathf.PI*2/Segments,wave=1+Mathf.Sin(a*17+.4f)*.006f+Mathf.Sin(a*31)*.003f;
                float gesture=.72f+.28f*Mathf.Sin(a*5-t*3);if(i%37>33)gesture*=.25f;
                for(int b=0;b<Bands;b++)
                {
                    int n=i*Bands+b;vertices[n]=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(r*band[b]*wave);
                    var c=b<=2||b>=9?InkCombatStyle.Ink:b<=4?InkCombatStyle.Rust:b<=6?InkCombatStyle.Bone:Ultimate?InkCombatStyle.Gold:tint;
                    c.a=fade*gesture*(b==0||b==11?0:1);colors[n]=c;
                }
            }
            mesh.vertices=vertices;mesh.colors=colors;mesh.RecalculateBounds();
            for(int j=0;j<scuffs.Length;j++)
            {
                float a=j*Mathf.PI*.25f+.13f;var axis=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var side=Vector3.Cross(Vector3.up,axis);
                for(int i=0;i<4;i++)scuffs[j].SetPosition(i,axis*r*(.85f+i*.042f)+side*Mathf.Sin(i*1.8f+j)*Radius*.012f);
                var c=j%3==0?InkCombatStyle.Rust:InkCombatStyle.Ink;c.a=fade*.9f;scuffs[j].startColor=scuffs[j].endColor=c;
            }
        }
        private void Update(){if(PlayerProgression.ChoiceOpen)return;age+=Time.deltaTime;Render();if(age>=Duration)Destroy(gameObject);}
        private void OnDestroy(){if(mesh)Destroy(mesh);if(material)Destroy(material);}
    }
}