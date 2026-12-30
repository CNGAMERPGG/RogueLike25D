using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    // All ornament is baked into a single indexed court. Dummy instances share
    // a second mesh and the same material, including their tilted target plates.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Released by the owning scene.
    public static class MoonCourt
    {
        const int Ink = 0x101e30, Dark = 0x172f41, Slate = 0x284756, Stone = 0x496979;
        const int Jade = 0x367881, Bronze = 0x986547, Brass = 0xd3a360, Sun = 0xffdb85;
        const int Glass = 0x85e7d7;
        const float Tau = PI*2;
        static Material finish;
        static Mesh court, wood;

        internal static void Release()
        {
            if(finish)Object.Destroy(finish);
            if(court)Object.Destroy(court);
            if(wood)Object.Destroy(wood);
            finish=null;
            court=wood=null;
        }

        const float StageScale = 1.33f;
        const float HalfWidth = 13, HalfDepth = 9;

        public static Transform Build(Transform parent)
        {
            if (!court)
            {
                var model = new Model();
                Paving(model);
                Promenade(model);
                Shrine(model);
                Pond(model);
                court = model.Bake("Moonwell / court");
            }
            // Only the architecture rotates. Player movement, aim and target positions stay in world space.
            var stage = Place(parent, court, "Moonwell · 月泉台");
            stage.localRotation = Quaternion.Euler(0,-45,0);
            stage.localScale = new Vector3(StageScale,Sqrt(StageScale),StageScale);
            return stage;
        }

        // The camera follows a smaller rectangle inside the same walkable floor.
        internal static Vector3 ClampToFloor(Transform stage, Vector3 point, float inset = 0)
        {
            var local = stage.InverseTransformPoint(point);
            float x = HalfWidth - inset, z = HalfDepth - inset;
            if (Abs(local.x) <= x && Abs(local.z) <= z) return point;
            local.x = Clamp(local.x,-x,x);
            local.z = Clamp(local.z,-z,z);
            return stage.TransformPoint(local);
        }

        public static Transform Dummy(Transform parent)
        {
            if (!wood)
            {
                var model = new Model();
                Target(model);
                wood = model.Bake("Moonwell / training post");
            }
            return Place(parent, wood, "木人桩");
        }

        static Transform Place(Transform parent, Mesh mesh, string label)
        {
            if (!finish)
            {
                finish = new Material(Shader.Find("Moonwell/Dojo3D/ArenaStone"));
                finish.name = "Moonwell · stone, brass and cedar";
            }
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }

        static Vector3 Rad(float angle, float radius) =>
            new Vector3(Cos(angle)*radius, 0, Sin(angle)*radius);

        sealed class Model
        {
            readonly List<Vector3> points = new List<Vector3>();
            readonly List<Color32> shades = new List<Color32>();
            readonly List<Vector2> effects = new List<Vector2>();
            readonly List<int> tris = new List<int>();

            public Mesh Bake(string label)
            {
                var m = new Mesh {name=label};
                if (points.Count > 65534) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(points);
                m.SetColors(shades);
                m.SetUVs(0, effects);
                m.SetTriangles(tris, 0);
                m.UploadMeshData(true);
                return m;
            }

            void Vertex(Vector3 p, int c, int pass)
            {
                points.Add(p);
                shades.Add(new Color32((byte)(c>>16), (byte)(c>>8), (byte)c, 255));
                effects.Add(new Vector2(pass,0));
            }

            static int Shade(int c, float light)
            {
                int Q(int channel) => Min(255, RoundToInt((channel&255)*light));
                return Q(c>>16)<<16 | Q(c>>8)<<8 | Q(c);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color, int pass=0)
            {
                int i = points.Count;
                Vertex(a,color,pass); Vertex(b,color,pass); Vertex(c,color,pass); Vertex(d,color,pass);
                tris.Add(i); tris.Add(i+1); tris.Add(i+2);
                tris.Add(i); tris.Add(i+2); tris.Add(i+3);
            }

            public void Flat(float x, float y, float z, float w, float d, int color, int pass=0)
            {
                Vector3 p = new Vector3(x, y, z), a=Vector3.right*w*.5f, b=Vector3.forward*d*.5f;
                Quad(p-a-b, p-a+b, p+a+b, p+a-b, color, pass);
            }

            public void Box(float x, float y, float z, float w, float h, float d, int c, int pass=0)
            {
                Vector3 s = new Vector3(x,y,z), u=Vector3.up*h;
                Vector3 a=Vector3.right*w*.5f, b=Vector3.forward*d*.5f;
                Vector3 l=s-a-b, m=s-a+b, n=s+a+b, r=s+a-b;
                Quad(l+u,m+u,n+u,r+u,c,pass);
                Quad(l,l+u,r+u,r,Shade(c,.74f),pass);
                Quad(m,m+u,n+u,n,Shade(c,.59f),pass);
                Quad(m,m+u,l+u,l,Shade(c,.86f),pass);
                Quad(n,n+u,r+u,r,Shade(c,.50f),pass);
                Quad(l,r,n,m,Shade(c,.42f),pass);
            }

            public void Drum(Vector3 p, float bottom, float top, float height, int color, int sides=8, int pass=0)
            {
                Vector3 q = p + Vector3.up*height;
                for (int i=0; i<sides; i++)
                {
                    float a=i*Tau/sides;
                    Vector3 b=Rad(a-PI/sides,1), c=Rad(a+PI/sides,1);
                    Quad(p+b*bottom,p+c*bottom,q+c*top,q+b*top,
                        Shade(color,.82f-.18f*Cos(a-.42f)),pass);
                    if (top>0) Quad(q,q+b*top,q+c*top,q,color,pass);
                }
            }

            public void Ring(Vector3 p,float radius,float width,int color,
                float start=0,float sweep=Tau,int count=80)
            {
                for (int i=0;i<count;i++)
                {
                    Vector3 a=Rad(start+sweep*i/count,1), b=Rad(start+sweep*(i+1)/count,1);
                    Quad(p+a*radius,p+b*radius,p+b*(radius-width),p+a*(radius-width),color);
                }
            }

            public void Inlay(Vector3 p,float angle,float length,float width,int color)
            {
                Vector3 a=Rad(angle,length*.5f), b=Rad(angle+PI*.5f,width*.5f);
                Quad(p-a,p-b,p+a,p+b,color);
            }
        }

        static void Paving(Model m)
        {
            m.Box(0,-1.36f,0,27.3f,1.3f,19.3f,Slate);
            m.Flat(0,0,0,27.25f,19.25f,0x345968,1);
            for (int side=-1;side<=1;side+=2)
            {
                m.Flat(0,.006f,9.05f*side,26.76f,.48f,Dark);
                m.Flat(13.05f*side,.006f,0,.48f,18.76f,Dark);
                for(int j=0;j<2;j++)
                {
                    float pad=j*.185f;
                    int c=j==0?0xb68d55:Jade;
                    m.Flat(0,.011f,(8.82f+pad)*side,25.66f+pad*2,.052f,c);
                    m.Flat((12.82f+pad)*side,.011f,0,.052f,17.66f+pad*2,c);
                }
                for(int i=-10;i<=10;i+=2)
                    m.Inlay(new Vector3(i,.015f,8.93f*side),0,.3f,.15f,Brass);
                for(int i=-6;i<=6;i+=2)
                    m.Inlay(new Vector3(12.93f*side,.015f,i),PI*.5f,.3f,.15f,Brass);
            }

            // Moon dial. Two offset arcs share their end points to leave a
            // crescent of bare metal with the tiled surface visible inside.
            Vector3 o=Vector3.up*.009f;
            m.Ring(o,3.82f,.17f,0x284857);
            m.Ring(o+Vector3.up*.004f,3.80f,.055f,0xc19b63);
            m.Ring(o,3.42f,.045f,0x628a89);
            for (int i=0;i<8;i++)
            {
                float a=i*PI/4;
                m.Ring(o+Vector3.up*.005f,3.61f,.056f,0x7a8373,a+.09f,.60f,11);
                Vector3 v=Rad(a,3.72f)+Vector3.up*.018f;
                m.Inlay(v,a,i%2==0?1.1f:.63f,.52f,Dark);
                m.Inlay(v+Vector3.up*.004f,a,i%2==0?.86f:.49f,.37f,Brass);
                m.Inlay(v+Vector3.up*.008f,a,.36f,.19f,0x38616a);
                if(i%2==0) m.Inlay(v+Vector3.up*.012f,a,.17f,.094f,Glass);
                for(int j=1;j<=4;j++)
                    m.Inlay(Rad(a+j*Tau/40,3.29f)+o,a+j*Tau/40,.12f,.063f,0x618483);
            }

            Vector3 Moon(float a,float factor)
            {
                Vector3 v=Rad(a,2.67f);
                v.x+=factor*(v.x-1.02f);
                return new Vector3(.84f*v.x-.54f*v.z,.012f,.54f*v.x+.84f*v.z);
            }
            float begin=Acos(1.02f/2.67f);
            for (int i=0;i<56;i++)
            {
                float a=begin+(Tau-2*begin)*i/56,b=begin+(Tau-2*begin)*(i+1)/56;
                m.Quad(Moon(a,0),Moon(b,0),Moon(b,-.335f),Moon(a,-.335f),0xae905e);
                Vector3 y=Vector3.up*.003f;
                m.Quad(Moon(a,0)+y,Moon(b,0)+y,Moon(b,-.07f)+y,Moon(a,-.07f)+y,Sun);
            }
            for(int j=0;j<4;j++)
            {
                float a=j*PI*.5f;
                m.Inlay(new Vector3(.5f,.014f,.36f)+Rad(a,.51f),a,1.12f,.32f,0xcbad70);
            }
            m.Inlay(new Vector3(.5f,.019f,.36f),0,.49f,.49f,Glass);
            for(int s=-1;s<=1;s+=2)
            {
                m.Flat(8.58f*s,.007f,0,7.82f,.06f,0x2a4959);
                for(int i=0;i<4;i++)
                {
                    float x=(5+i*1.9f)*s;
                    m.Inlay(new Vector3(x,.012f,0),0,.43f,.23f,0x779088);
                }
                for(int t=-1;t<=1;t+=2)
                {
                    Vector3 p=new Vector3(12.8f*s,.019f,8.8f*t);
                    float start=Atan2(-t,-s)-PI*.25f;
                    m.Ring(p,2.02f,.10f,0x2a4657,start,PI*.5f,21);
                    m.Ring(p+Vector3.up*.004f,1.98f,.039f,Brass,start,PI*.5f,21);
                    m.Ring(p,1.71f,.046f,0x658583,start,PI*.5f,19);
                    m.Inlay(p+new Vector3(-s*.76f,0,-t*.76f),s*t*PI*.25f,1.12f,.47f,Brass);
                }
            }
        }

        static void Promenade(Model m)
        {
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=-9;i<=9;i++)
                {
                    float x=i*1.405f;
                    if (Abs(i)<=1) continue;
                    m.Box(x,-.28f,s*9.49f,1.391f,.36f,.57f,Stone);
                    m.Box(x,.08f,s*9.49f,1.34f,.033f,.52f,0x587180);
                    m.Box(x,-.60f,s*9.52f,1.33f,.19f,.53f,Ink);
                }
                for(int i=-6;i<=6;i++)
                {
                    m.Box(s*13.48f,-.28f,i*1.448f,.59f,.36f,1.427f,Stone);
                    m.Box(s*13.48f,.08f,i*1.448f,.52f,.033f,1.37f,0x587180);
                    m.Box(s*13.53f,-.60f,i*1.448f,.53f,.19f,1.36f,Ink);
                }
                for(int i=0;i<8;i++)
                {
                    float z=s*(9.48f+i*.49f);
                    float h=s>0?i*.18f:i*-.17f;
                    m.Box(0,h-.31f,z,4.16f,.31f,.496f,Stone);
                    m.Box(0,h,z-.203f,4.16f,.026f,.076f,0x72929a);
                    m.Box(0,h+.001f,z,.91f,.026f,.435f,Dark);
                    m.Inlay(new Vector3(0,h+.032f,z),0,.36f,.19f,Brass);
                }
                Lamp(m,s*13.54f,0,0);
                for(int t=-1;t<=1;t+=2)
                {
                    Lamp(m,s*10.7f,.106f,t*9.5f);
                    Lamp(m,s*2.49f,.101f,t*9.5f);
                    Post(m,s*6.8f,t*9.64f,.69f);
                    Post(m,s*13.66f,t*4.74f,.84f);
                    Post(m,s*13.6f,t*9.53f,t<0?1:2.25f);
                    for(int j=0;j<2;j++)
                    {
                        float y=.245f+j*.279f;
                        m.Box(s*4.73f,y,t*9.71f,3.67f,.09f,.145f,j==0?Slate:Bronze);
                        m.Box(s*8.71f,y,t*9.71f,3.4f,.09f,.145f,j==0?Slate:Bronze);
                        m.Box(13.59f*s,y,t*2.41f,.145f,.09f,4.24f,j==0?Slate:Bronze);
                        m.Box(13.59f*s,y,t*7.04f,.145f,.09f,4.24f,j==0?Slate:Bronze);
                    }
                }
            }
        }

        static void Post(Model m,float x,float z,float h)
        {
            m.Box(x,-.99f,z,1.03f,1.29f,1.03f,Dark);
            m.Box(x,.17f,z,.96f,.18f,.96f,Stone);
            m.Box(x,.35f,z,.65f,h,.65f,Slate);
            m.Box(x,.38f,z-.33f,.07f,h-.08f,.04f,Bronze);
            m.Box(x,h+.23f,z,.77f,.16f,.77f,Brass);
            m.Box(x,h+.39f,z,.91f,.14f,.91f,Stone);
            m.Drum(new Vector3(x,h+.53f,z),.37f,.16f,.26f,Jade,4);
        }

        static void Lamp(Model m,float x,float baseY,float z)
        {
            Vector3 p=new Vector3(x,baseY,z);
            void Layer(float y,float r,float top,float h,int c,int pass=0)=>
                m.Drum(p+Vector3.up*y,r,top,h,c,6,pass);
            Layer(0,.53f,.45f,.2f,Ink);
            Layer(.2f,.42f,.34f,.11f,Bronze);
            Layer(.31f,.29f,.25f,.56f,Slate);
            Layer(.87f,.39f,.32f,.08f,Sun);
            Layer(.95f,.28f,.3f,.53f,0xffc45e,4);
            for(int i=0;i<6;i++)
            {
                Vector3 q=p+Rad(Tau*i/6,.275f);
                m.Box(q.x,q.y+.93f,q.z,.065f,.6f,.065f,Dark);
            }
            Layer(1.48f,.49f,.49f,.085f,Brass);
            Layer(1.565f,.52f,.12f,.29f,Dark);
            Layer(1.855f,.12f,.02f,.18f,Sun);
        }

        static void Shrine(Model m)
        {
            m.Box(0,-1.41f,14.82f,12.6f,2.68f,3.57f,Slate);
            m.Box(0,1.27f,14.82f,12.85f,.17f,3.69f,Stone);
            m.Box(0,1.44f,14.82f,9.45f,.22f,2.59f,Dark);
            m.Box(0,1.66f,15.97f,8.37f,5.53f,.42f,Ink);
            Vector3 center=new Vector3(0,4.58f,15.48f);
            Vector3 Clock(float a,float r)=>center+new Vector3(Cos(a)*r,Sin(a)*r,0);
            for(int i=0;i<48;i++)
            {
                float a=Tau*i/48,b=Tau*(i+1)/48;
                m.Quad(Clock(a,2.14f),Clock(b,2.14f),Clock(b,2.01f),Clock(a,2.01f),Brass);
                m.Quad(Clock(a,1.78f),Clock(b,1.78f),Clock(b,1.70f),Clock(a,1.70f),Glass,4);
                if(i%3==0) m.Quad(Clock(a,2.49f),Clock(a+.08f,2.26f),Clock(a,2.17f),Clock(a-.08f,2.26f),Sun);
                m.Quad(Clock(a,1.34f),Clock(b,1.34f),Clock(b,.82f)+new Vector3(.53f,.28f,0),
                    Clock(a,.82f)+new Vector3(.53f,.28f,0),0xffde8c,4);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Post(m,4.18f*s,14.58f,5.29f);
                Post(m,5.83f*s,13.55f,3.21f);
                Lamp(m,2.72f*s,1.66f,13.96f);
                for(int i=0;i<10;i++)
                {
                    float x=(2.96f+i*.28f)*s;
                    m.Box(x,-1.29f,12.96f,.282f,2.81f,.38f,i%3==0?0x53bec7:0x3e939e,3);
                    m.Drum(new Vector3(x,-.83f,12.66f),.37f,.31f,.09f,0x95e8d9);
                }
                for(int i=0;i<7;i++)
                {
                    float x=s*(7.5f+i*2.3f);
                    m.Box(x,-1.28f,16.34f,2.32f,3.95f,1.23f,Dark);
                    m.Box(x,2.67f,16.34f,2.31f,.22f,1.48f,Slate);
                    Post(m,x,16.28f,3.4f+(i%3)*.56f);
                }
                m.Box(s*3.28f,3.23f,14.66f,.89f,2.65f,.105f,0x933853);
                m.Box(s*3.28f,3.35f,14.58f,.09f,2.54f,.115f,Sun);
            }
            m.Box(0,5.94f,14.53f,10.13f,.28f,.65f,Bronze);
            m.Box(0,6.39f,14.53f,11.39f,.51f,.99f,Slate);
            m.Box(0,6.88f,14.53f,11.71f,.11f,1.07f,Brass);
            m.Box(0,6.99f,14.53f,11.86f,.28f,1.12f,Dark);
        }

        static void Pond(Model m)
        {
            m.Flat(0,-.84f,0,87,82,0x194458,2);
            var rng = new System.Random(581);
            float Sample()=>(float)rng.NextDouble();
            for(int j=0;j<64;j++)
            {
                float a=Sample()*Tau;
                Vector3 v=Rad(a,1);
                Vector3 p=v*(Min(13.95f/Abs(v.x),10.15f/Abs(v.z))+.43f+Sample()*4.6f);
                if (Abs(p.x)<3 || p.z>10 && Abs(p.x)<6.61f) continue;
                p.y=-.826f;
                float r=.19f+Sample()*.4f;
                m.Ring(p,r,r-.012f,j%3==0?0x41746b:0x29645f,a,5.91f,9);
                m.Ring(p+Vector3.up*.006f,r,.04f,0x54867a,a,2.97f,6);
                if(j%2==0)continue;
                for(int i=0;i<7;i++)
                {
                    float angle=Tau*i/7;
                    Vector3 off=Rad(angle,.076f),tip=Rad(angle,.26f),side=Rad(angle+PI*.5f,.093f);
                    m.Quad(p,p+off+side,p+tip+Vector3.up*.13f,p+off-side,i%2==0?0xe48fa6:0xf7b9b3);
                }
                m.Drum(p,.098f,.076f,.109f,Sun,6);
            }
            for(int i=0;i<186;i++)
            {
                var pos=new Vector3((Sample()-.5f)*26,.008f,(Sample()-.5f)*18);
                if (Abs(pos.x)<10&&Abs(pos.z)<6.82f&&i%7!=0)continue;
                if (pos.sqrMagnitude<14)continue;
                m.Inlay(pos,Sample()*Tau,.067f+Sample()*.14f,.064f,i%3==0?0xbf7889:0x925e78);
            }
        }

        static void Target(Model m)
        {
            const int Oak=0xad6540, Bark=0x76402d, Cut=0xeaad66, Thread=0xffcc79;
            const int Wine=0x8a2338, Red=0xf14a3a, Rim=0x362538;
            void Stack(float y,float r,float top,float h,int color)=>
                m.Drum(new Vector3(0,y,0),r,top,h,color,10);
            Stack(0,.4f,.46f,.116f,Rim);
            Stack(.116f,.454f,.385f,.115f,0x478080);
            Stack(.231f,.39f,.34f,.041f,Brass);
            Stack(.272f,.307f,.23f,.092f,Bark);
            Stack(.364f,.167f,.16f,.27f,Oak);
            Stack(.44f,.19f,.19f,.076f,Thread);
            Stack(.597f,.21f,.32f,.09f,Rim);
            Stack(.68f,.32f,.34f,.72f,Oak);
            for(int j=0;j<10;j++)
            {
                var v=Rad((j+.5f)*Tau/10,.317f);
                m.Box(v.x,.77f,v.z,.029f,.53f,.029f,Bark);
            }
            for(int i=0;i<2;i++)
            {
                float y=.656f+i*.59f;
                Stack(y,.36f,.36f,.149f,Rim);
                for(int j=0;j<3;j++)Stack(y+.009f+j*.045f,.368f,.368f,.032f,j==1?Thread:Cut);
            }
            Stack(1.395f,.18f,.18f,.084f,Rim);
            Stack(1.479f,.225f,.274f,.091f,Bark);
            Stack(1.57f,.274f,.287f,.217f,0xd78748);
            Stack(1.787f,.309f,.309f,.092f,Wine);
            Stack(1.82f,.315f,.315f,.043f,Red);
            Stack(1.88f,.29f,.263f,.049f,Rim);
            Stack(1.929f,.247f,.24f,.017f,Cut);
            Stack(1.946f,.168f,.168f,.009f,Oak);
            Stack(1.955f,.11f,.11f,.006f,Cut);
            m.Box(0,1.615f,-.253f,.324f,.046f,.039f,Rim);
            m.Box(0,1.782f,-.32f,.096f,.094f,.062f,Sun);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(s*.39f,1.098f,0,.37f,.133f,.178f,Bark);
                m.Box(s*.57f,1.033f,0,.205f,.265f,.23f,Rim);
                m.Box(s*.57f,1.06f,0,.19f,.244f,.25f,Cut);
                m.Box(s*.57f,1.1f,0,.213f,.069f,.262f,Oak);
            }

            // Tilt the lacquer bullseye up toward the high camera.
            Vector3 origin=new Vector3(0,1.04f,-.394f);
            Vector3 normal=new Vector3(0,.54464f,-.83867f);
            Vector3 vertical=new Vector3(0,.83867f,.54464f);
            Vector3 Plate(float a,float r,float depth)=>
                origin+normal*depth+(Cos(a)*Vector3.right+Sin(a)*vertical)*r;
            void Band(float outer,float inner,float depth,int c)
            {
                for(int i=0;i<16;i++)
                {
                    float a=i*Tau/16,b=(i+1)*Tau/16;
                    m.Quad(Plate(a,outer,depth),Plate(b,outer,depth),Plate(b,inner,depth),Plate(a,inner,depth),c);
                    if (depth>0) m.Quad(Plate(a,outer,depth),Plate(b,outer,depth),
                        Plate(b,outer,0),Plate(a,outer,0),Bark);
                }
            }
            Band(.379f,0,0,Rim);
            Band(.341f,0,.035f,Thread);
            Band(.303f,.213f,.05f,Red);
            Band(.213f,.139f,.05f,0xffdfa0);
            Band(.139f,.083f,.05f,Wine);
            Band(.083f,0,.05f,Red);
        }
    }
}
