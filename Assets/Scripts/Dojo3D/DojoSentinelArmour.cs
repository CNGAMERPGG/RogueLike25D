using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoSentinel
    {
        // Rigid weights, one indexed mesh, one palette pass for the whole guard.
        // Local +Y along each limb and +Z from the gripping hand to the moon blade.
        enum Joint
        {
            Chest, Head, Cord, Glaive, LArm, LBracer, RArm, RBracer,
            LThigh, LShin, LFoot, RThigh, RShin, RFoot, Count
        }

        const float BladeLength = 1.87f;
        sealed class Armour
        {
            const int Ink=0x0c1524, Dark=0x123044, Plate=0x166071, Jade=0x329998,
                Rim=0x7bdac0, Brass=0xca8237, Gold=0xf7bf55, Pale=0xffedac,
                Bone=0xecd6a7, Horn=0xa87446, Red=0x983322, Ember=0xff6426,
                Cloth=0x164756, Steel=0xa0c3c8, Edge=0xe5ffff;

            readonly List<Vector3> points=new List<Vector3>();
            readonly List<Color32> colors=new List<Color32>();
            readonly List<int> triangles=new List<int>();
            readonly List<BoneWeight> weights=new List<BoneWeight>();
            Joint joint;
            static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward;

            void Vertex(Vector3 p,int color,float light)
            {
                byte Tone(int v) => (byte)Min(255,RoundToInt(light*(v&255)));
                points.Add(p);
                colors.Add(new Color32(Tone(color>>16),Tone(color>>8),Tone(color),255));
                weights.Add(new BoneWeight { boneIndex0=(int)joint, weight0=1 });
            }

            void Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color,float light=1)
            {
                int i=points.Count;
                Vertex(a,color,light); Vertex(b,color,light); Vertex(c,color,light);
                triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
                // A tube end or taper closes with a triangle, not a zero-area quad.
                if (d==a || d==c) return;
                Vertex(d,color,light);
                triangles.Add(i); triangles.Add(i+2); triangles.Add(i+3);
            }

            void Tube(Vector3 a,Vector3 b,float start,float end,int color,float flatten=1,int sides=8)
            {
                var axis=(b-a).normalized;
                var u=Abs(axis.y)>.98f? X : Vector3.Cross(Y,axis).normalized;
                var v=Vector3.Cross(u,axis)*flatten;
                Vector3 Corner(int n)
                {
                    float angle=(n-.5f)*2*PI/sides;
                    return u*Cos(angle)+v*Sin(angle);
                }
                var prev=Corner(0);
                for(int i=1;i<=sides;i++)
                {
                    var next=Corner(i);
                    float light=.82f+.22f*Vector3.Dot((prev+next).normalized,new Vector3(-.5f,.7f,.5f));
                    Panel(a+prev*start,a+next*start,b+next*end,b+prev*end,color,light);
                    if(end>0) Panel(b,b+prev*end,b+next*end,b,color,1.04f);
                    if(start>0) Panel(a,a+prev*start,a+next*start,a,color,.58f);
                    prev=next;
                }
            }
            void Band(float y,float top,float r,float r2,int color,float flat=1) =>
                Tube(Y*y,Y*top,r,r2,color,flat);

            void Coat()
            {
                joint=Joint.Chest;
                Band(-.28f,.29f,.42f,.37f,Ink,.8f);
                Band(-.25f,-.21f,.46f,.46f,Gold,.81f);
                Band(-.21f,-.11f,.46f,.405f,Plate,.81f);
                Band(-.095f,.035f,.43f,.39f,Dark,.8f);
                Band(.04f,.51f,.35f,.52f,Plate,.74f);
                for(int n=0;n<3;n++)
                {
                    float a=.055f+.13f*n, r=.40f+.045f*n;
                    Band(a,a+.115f,r,r-.032f,n==2?Jade:Cloth,.8f);
                    Band(a,a+.029f,r+.01f,r+.01f,n==2?Gold:Ink,.8f);
                }
                Band(.44f,.58f,.54f,.29f,Dark,.77f);
                Band(.535f,.61f,.36f,.37f,Brass);
                Band(.6f,.65f,.39f,.36f,Gold);
                Band(-.035f,.09f,.414f,.414f,Red,.855f);
                for(int s=-1;s<=1;s+=2)
                {
                    // Gilded lamellar pauldrons and paired fangs on the cuirass.
                    var p=X*(s*.49f)+Y*.45f;
                    Tube(p-Y*.1f,p+Y*.16f,.30f,.222f,Ink);
                    Tube(p-Y*.06f,p+Y*.015f,.309f,.30f,Brass);
                    Tube(p+Y*.01f,p+Y*.175f,.30f,.22f,Plate);
                    Tube(p+Y*.15f,p+Y*.218f,.235f,.14f,Gold);
                    Tube(p+Y*.198f,p+Y*.24f,.15f,.085f,Jade);
                    Tube(new Vector3(.30f*s,.47f,.285f),new Vector3(.03f*s,.265f,.40f),.050f,.035f,Gold,1,5);
                }
                Tube(Y*.35f+Z*.38f,Y*.35f+Z*.46f,.105f,.06f,Ember,1,5);
                Tube(Y*.04f+Z*.30f,Y*.04f+Z*.39f,.134f,.087f,Gold,1,6);
                // Broad, split gold-fringed sash trailing behind the cuirass.
                joint=Joint.Cord;
                for(int side=-1;side<=1;side+=2)
                {
                    var a=X*(side*.055f);
                    var b=new Vector3(.24f*side,-.24f,-.38f);
                    var c=new Vector3(.37f*side,-.62f,-.53f);
                    Tube(a,b,.079f,.124f,Red,.49f,5);
                    Tube(b,c,.126f,.102f,Ember,.51f,5);
                    Tube(c,c-Y*.085f,.113f,.092f,Gold,.55f,5);
                    Tube(c-Y*.085f,c-Y*.235f,.086f,.012f,Brass,.56f,5);
                }
            }

            void Mask()
            {
                joint=Joint.Head;
                Band(-.31f,.085f,.32f,.46f,Ink,.92f);
                Band(-.20f,-.04f,.462f,.442f,Dark,.88f);
                Band(-.18f,-.14f,.466f,.457f,Brass,.89f);
                Band(-.025f,.097f,.487f,.457f,Plate,.94f);
                Band(.095f,.255f,.46f,.316f,Dark,.95f);
                Band(.249f,.332f,.32f,.11f,Jade,.95f);
                Band(.325f,.372f,.129f,.085f,Gold);
                // Tapered brow and swept ivory horns. Eyes are visible from the overhead camera.
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 V(float x,float y,float z) => new Vector3(s*x,y,z);
                    Tube(V(.31f,.15f,.08f),V(.526f,.274f,.086f),.128f,.103f,Horn,1,6);
                    Tube(V(.505f,.26f,.086f),V(.61f,.465f,.125f),.111f,.068f,Bone,1,6);
                    Tube(V(.60f,.445f,.123f),V(.56f,.64f,.16f),.075f,0,Pale,1,6);
                    Tube(V(.33f,.06f,.18f),V(.53f,.14f,-.22f),.104f,.012f,Gold,.61f,5);
                    Panel(V(0,.21f,.40f),V(.375f,.225f,.33f),V(.245f,-.16f,.431f),V(0,-.225f,.465f),Ink);
                    Panel(V(.018f,.026f,.49f),V(.347f,.186f,.383f),V(.27f,.025f,.444f),V(.069f,-.07f,.496f),Ember);
                    Panel(V(.046f,.018f,.504f),V(.294f,.125f,.426f),V(.208f,.028f,.47f),V(.086f,-.021f,.509f),Pale);
                    Panel(V(.0f,.085f,.49f),V(.386f,.218f,.35f),V(.294f,.298f,.287f),V(.0f,.212f,.437f),Bone);
                    Panel(V(.0f,.213f,.437f),V(.294f,.298f,.287f),V(.2f,.328f,.145f),V(.0f,.355f,.207f),Gold);
                    Panel(V(.357f,.127f,.361f),V(.437f,.015f,.251f),V(.274f,-.262f,.311f),V(.145f,-.117f,.467f),Bone);
                    Panel(V(.145f,-.117f,.467f),V(.27f,-.267f,.318f),V(.07f,-.336f,.393f),V(.04f,-.155f,.488f),Horn);
                    Tube(V(.177f,-.135f,.456f),V(.13f,-.342f,.486f),.071f,0,Pale,1,5);
                }
                Tube(Z*.48f+Y*.14f,Z*.54f-Y*.15f,.044f,.075f,Gold,.7f,4);
                Tube(Y*.13f+Z*.45f,Y*.425f+Z*.08f,.069f,.046f,Brass,1,5);
            }

            void Limbs(bool right)
            {
                joint=right?Joint.RArm:Joint.LArm;
                Band(0,1,.18f,.135f,Ink);
                Band(.49f,.83f,.16f,.15f,Cloth);
                joint=right?Joint.RBracer:Joint.LBracer;
                Band(0,.94f,.14f,.13f,Ink);
                Band(.19f,.83f,.185f,.133f,Plate);
                Band(.20f,.27f,.19f,.191f,Gold);
                Band(.69f,.83f,.16f,.16f,Brass);
                Band(.80f,1.22f,.16f,.137f,Dark);
                Band(.90f,1.08f,.164f,.162f,Gold);
                joint=right?Joint.RThigh:Joint.LThigh;
                Band(0,1,.2f,.138f,Dark);
                joint=right?Joint.RShin:Joint.LShin;
                Band(-.08f,.96f,.15f,.132f,Ink);
                Band(.13f,.87f,.166f,.118f,Plate);
                Band(.14f,.25f,.169f,.16f,Brass);
                joint=right?Joint.RFoot:Joint.LFoot;
                Tube(-Y*.108f+Z*.06f,Y*.068f+Z*.048f,.176f,.159f,Ink,1.46f);
                Tube(-Y*.015f+Z*.071f,Y*.094f+Z*.052f,.181f,.136f,Dark,1.34f);
                Tube(Y*.044f+Z*.067f,Y*.08f+Z*.053f,.161f,.15f,Brass,1.34f);
            }

            void Weapon()
            {
                joint=Joint.Glaive;
                Tube(-Z*.53f,Z*1.05f,.057f,.051f,Ink);
                Tube(Z*.16f,Z*.89f,.061f,.057f,Horn);
                for(int i=0;i<3;i++)
                    Tube(Z*(.60f+i*.107f),Z*(.64f+i*.107f),.066f,.066f,Gold);
                Tube(-Z*.6f,-Z*.461f,.059f,.091f,Gold);
                Tube(Z*.861f,Z*1.06f,.106f,.114f,Brass);
                Tube(Z*.952f,Z*.996f,.163f,.162f,Gold);
                // Broad bevel on both sides readable in profile and when seen from above.
                float[] z={.96f,1.11f,1.42f,1.68f,BladeLength};
                float[] spine={-.07f,-.105f,-.156f,-.116f,0};
                float[] edge={.074f,.276f,.244f,.14f,0};
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 V(int i,float t,float bulge) => new Vector3(i==4?0:bulge*side,Lerp(spine[i],edge[i],t),z[i]);
                    for(int i=1;i<z.Length;i++)
                    {
                        Panel(V(i-1,0,0), V(i-1,.23f,.067f), V(i,.23f,.067f), V(i,0,0),Dark);
                        Panel(V(i-1,.23f,.067f), V(i-1,.47f,.08f), V(i,.47f,.08f), V(i,.23f,.067f),Jade);
                        Panel(V(i-1,.47f,.08f), V(i-1,.71f,.059f), V(i,.71f,.059f), V(i,.47f,.08f),Steel);
                        Panel(V(i-1,.71f,.059f), V(i-1,1,0), V(i,1,0), V(i,.71f,.059f),Edge);
                    }
                }
            }

            public Mesh Build()
            {
                Coat(); Mask(); Limbs(false); Limbs(true); Weapon();
                Matrix4x4[] binds=new Matrix4x4[(int)Joint.Count];
                for(int i=0;i<binds.Length;i++) binds[i]=Matrix4x4.identity;
                var mesh=new Mesh { name="Moon Sentinel · 玄甲月卫" };
                mesh.SetVertices(points);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles,0);
                mesh.bindposes=binds;
                mesh.boneWeights=weights.ToArray();
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}
