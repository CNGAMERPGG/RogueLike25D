using System.Collections.Generic;
using UnityEngine;
using MoonForge;

namespace RogueLike25D.Rooms
{
    public sealed partial class EclipseRoom
    {
        Texture2D nocturne,transept;
        EclipseAtlas architecture,chambers;
        readonly List<MeshRenderer> scenery=new();
        readonly List<(MeshRenderer renderer,Vector2Int cell)> seals=new();
        readonly List<MeshRenderer> halos=new();
        int used;
        float pulse;
        static readonly Rect Whole=new(0,0,1,1);
        static readonly Rect RunnerUV=new(.002f,.002f,.496f,.496f);
        static readonly Rect CompassUV=new(.502f,.002f,.496f,.496f);
        static Rect Icon(int i)=>new((i%4)*.25f+.001f,.75f-i/4*.25f+.002f,.248f,.246f);
        static Rect Cut(EclipseAtlas a,int i)=>a.切片[i].UV(a.图宽,a.图高);

        void LoadCathedral()
        {
            nocturne=Resources.Load<Texture2D>("EclipseRoom/Nocturne");
            transept=Resources.Load<Texture2D>("EclipseRoom/Transept");
            architecture=EclipseAtlas.Load("Architecture",16);
            chambers=EclipseAtlas.Load("Chambers",16);
        }

        static void Sample(MeshRenderer r,Texture2D image,Rect uv,Color tint)
        {
            PixelMaterial(r,image);
            var m=r.sharedMaterial;
            m.mainTextureScale=uv.size;
            m.mainTextureOffset=uv.min;
            m.color=tint;
            m.SetFloat("_Soft",0);
        }

        void BindFurniture(MeshRenderer r,int i,EclipseLayout source)
        {
            int k=District==null ? (i*7+(source.pavingSeed&15))%24 : District.furnishings[i];
            bool old=k>=12;
            int tile=old ? k-12 : k>=8 ? k+4 : k;
            var uv=old ? Cut(chambers,tile) : Icon(tile);
            float w=old ? 172 : tile is 0 or 3 or 6 ? 225 : tile==13 ? 134 : 193;
            float h=old ? w*chambers.切片[tile].高/chambers.切片[tile].宽 : w;
            Sample(r,old ? chambers.Texture : nocturne,uv,Color.white);
            r.transform.localScale=new Vector3(w/174,h/178,1);
        }

        void ClearScenery()
        {
            for(int i=0;i<used;i++) scenery[i].enabled=false;
            used=0;
            seals.Clear();
            halos.Clear();
        }

        // Each slot owns a reusable quad, including sloping bridge decks.
        MeshRenderer Panel(Texture2D tex,Rect uv,int order,Color shade,Vector2 a,Vector2 b,Vector2 c,Vector2 d)
        {
            if(used==scenery.Count) scenery.Add(Piece("Sanctuary",Box(0,0,1,1),tex,order));
            var r=scenery[used++];
            var mesh=r.GetComponent<MeshFilter>().sharedMesh;
            mesh.vertices=new[]{World(a),World(b),World(c),World(d)};
            mesh.RecalculateBounds();
            Sample(r,tex,uv,shade);
            r.sortingOrder=order;
            r.enabled=true;
            return r;
        }

        MeshRenderer Upright(Texture2D tex,Rect uv,Vector2 foot,float w,float h,int order,Color tint)
        {
            var x=Vector2.right*(w/2);
            var y=Vector2.up*h;
            return Panel(tex,uv,order,tint,foot-x-y,foot+x-y,foot+x,foot-x);
        }

        void Beacon(Vector2 p,float size)
        {
            Upright(nocturne,Icon(14),p,size,size,-72,new Color(.78f,.96f,1));
            var light=Upright(Texture2D.whiteTexture,Whole,p+Vector2.up*size*.28f,size*2,size*2,-71,
                new Color(.21f,.91f,1,.24f));
            light.sharedMaterial.SetFloat("_Soft",3);
            halos.Add(light);
        }

        void DressBridge(EclipseDistrict.Span b)
        {
            var p=District.Corner(b.start);
            var dir=District.Corner(b.start+b.step)-p;
            var side=District.Corner(b.start+b.Across)-p;
            var trim=side*1.88f;
            int count=Mathf.RoundToInt((b.length+6)/5f);
            for(int i=0;i<count;i++)
            {
                var a=p+dir*(-3+i*(b.length+6f)/count);
                var z=p+dir*(-3+(i+1)*(b.length+6f)/count);
                Panel(transept,RunnerUV,-188,new Color(.85f,.79f,.88f),a-trim,a+trim,z+trim,z-trim);
            }
            int bays=Mathf.CeilToInt(b.length/6f);
            for(int i=0;i<=bays;i++)
            for(int sign=-1;sign<=1;sign+=2)
            {
                var at=p+dir*(b.length*i/(float)bays)+side*(2.85f*sign);
                Beacon(at,i==0 || i==bays ? 104 : 74);
                if(i>0 && i<bays)
                    Upright(nocturne,Icon(10),at+new Vector2(0,288),326,342,-245,new Color(.38f,.36f,.53f));
            }
            if(!b.seal && !b.oneWay) return;
            var edge=p+(b.oneWay ? b.length : 0)*dir;
            var high=Vector2.up*116;
            var rail=3*side;
            var gate=Panel(pixels.Door(6,true,false),Whole,-65,Color.white,
                edge-rail-high,edge+rail-high,edge+rail,edge-rail);
            seals.Add((gate,b.At(b.oneWay ? b.length-1 : 0,0)));
        }

        void DressCathedral()
        {
            if(District==null) return;
            foreach(var span in District.bridges) DressBridge(span);
            for(int i=0;i<District.halls.Length;i++)
            {
                var hall=District.halls[i];
                var center=District.Center(i);
                int style=hall.style;
                if(i==0 || hall.role=="首领")
                {
                    var x=new Vector2(260,0);
                    var y=new Vector2(0,110);
                    Panel(transept,CompassUV,-192,new Color(.84f,.91f,1),center-y,center+x,center+y,center-x);
                }
                else if(hall.role=="钥匙" || style%3==0)
                    Upright(pixels.Medallion,Whole,center+new Vector2(0,100),480,200,-192,Color.white);
                else if(hall.role=="商店" || style%3==1)
                {
                    var a=new Vector2(90,-37.5f);
                    var b=new Vector2(225,93.75f);
                    Panel(transept,RunnerUV,-192,new Color(.77f,.7f,.86f),center-a-b,center+a-b,center+a+b,center-a+b);
                }

                var rng=new Picks(District.seed+7127*i);
                foreach(var normal in new[]{Vector2Int.left,Vector2Int.down,Vector2Int.right,Vector2Int.up})
                {
                    var tangent=new Vector2Int(normal.y,normal.x);
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        int shift=sign*(6+rng.Next(6));
                        var edge=hall.center+tangent*shift+normal*hall.Half(normal);
                        for(int k=0;k<hall.Half(normal) && !plan.Has(edge) && !plan.Has(edge-normal);k++) edge-=normal;
                        var basePoint=District.Corner(edge);
                        if(normal.x+normal.y<0)
                        {
                            var shade=Upright(Texture2D.whiteTexture,Whole,basePoint+new Vector2(0,98),
                                510,202,-167,new Color(.054f,.032f,.091f,.67f));
                            shade.sharedMaterial.SetFloat("_Soft",2);
                        }
                        var beyond=District.Corner(edge+normal*(5+rng.Next(4)))+new Vector2(0,170);
                        int plinth=8+rng.Next(4);
                        Upright(architecture.Texture,Cut(architecture,plinth),beyond,406,295,-286,new Color(.32f,.31f,.48f));
                        Upright(nocturne,Icon(rng.Next(2)==0 ? 10 : 11),beyond-new Vector2(0,110),
                            347,347,-280,new Color(.41f,.4f,.58f));
                        if(normal.x+normal.y<0)
                            Upright(nocturne,Icon(8+rng.Next(2)),basePoint+new Vector2(0,16),233,233,-145,new Color(.73f,.72f,.88f));
                        else
                            Upright(architecture.Texture,Cut(architecture,4+rng.Next(4)),basePoint+new Vector2(0,204),
                                212,255,-226,new Color(.58f,.55f,.73f));
                    }
                }
            }
        }

        void AnimateScenery(float dt)
        {
            pulse+=dt;
            foreach(var s in seals) s.renderer.enabled=plan.barriers.Contains(s.cell);
            for(int i=0;i<halos.Count;i++)
            {
                if(!halos[i].isVisible) continue;
                halos[i].sharedMaterial.color=new Color(.21f,.91f,1,.23f+.049f*Mathf.Sin(4*pulse+i*17));
            }
        }
    }
}
