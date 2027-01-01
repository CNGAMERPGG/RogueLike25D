using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RogueLike25D.Rooms
{
    // Each kind of decoration uses one mesh. Keep static rubble separate from loose leaves.
    internal sealed class EclipseDecor
    {
        const int Strips=12;
        readonly Layer carpet, flags, leaves;
        readonly EclipseLeaves loose;
        bool reactive;
        readonly Vector3[] cloth=new Vector3[4*Strips*4];
        EclipseGrid grid;
        int seed, density;
        float breeze;
        int frame=-1;

        sealed class Layer
        {
            public readonly Mesh Mesh;
            public readonly MeshRenderer Renderer;
            public readonly List<Vector3> Points=new();
            readonly List<Vector2> uv=new();
            readonly List<int> indices=new();

            public Layer(string name, int order, Func<string,Mesh,Texture,int,MeshRenderer> create,List<Object> owned)
            {
                Mesh=new Mesh { name=name };
                owned.Add(Mesh);
                Renderer=create(name,Mesh,Texture2D.whiteTexture,order);
            }

            public void Reset()
            {
                Points.Clear();
                uv.Clear();
                indices.Clear();
            }

            public void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Rect rect)
            {
                int k=Points.Count;
                Points.Add(new(a.x,-a.y)); Points.Add(new(b.x,-b.y));
                Points.Add(new(c.x,-c.y)); Points.Add(new(d.x,-d.y));
                uv.Add(new(rect.xMin,rect.yMax)); uv.Add(new(rect.xMax,rect.yMax));
                uv.Add(new(rect.xMax,rect.yMin)); uv.Add(new(rect.xMin,rect.yMin));
                indices.Add(k); indices.Add(k+1); indices.Add(k+2);
                indices.Add(k); indices.Add(k+2); indices.Add(k+3);
            }

            public void Upload()
            {
                Mesh.Clear();
                Mesh.SetVertices(Points);
                Mesh.SetUVs(0,uv);
                Mesh.SetTriangles(indices,0);
                Renderer.enabled=Points.Count>0;
            }
        }

        public EclipseDecor(Func<string,Mesh,Texture,int,MeshRenderer> create,List<Object> owned)
        {
            carpet=new Layer("Runner",-190,create,owned);
            leaves=new Layer("Debris",-185,create,owned);
            loose=new EclipseLeaves(create,owned);
            flags=new Layer("Pennant",-140,create,owned);
            flags.Mesh.MarkDynamic();
        }

        bool custom;

        public bool Changed(EclipseLayout layout) =>
            custom!=layout.Custom || seed!=layout.decorSeed || density!=layout.litter || breeze!=layout.breeze || reactive!=layout.disturbLeaves ||
            carpet.Renderer.enabled!=(!layout.Custom && layout.carpet) || flags.Renderer.enabled!=(!layout.Custom && layout.banners);

        public void Configure(EclipseLayout data,EclipseSkin skin,Vector2[] posts,EclipsePixels pixels)
        {
            var next=data.Grid;
            bool resize=grid.Columns!=next.Columns || grid.Rows!=next.Rows;
            grid=next;
            if(resize)
            {
                var gate=(grid.North-grid.East)*.5f;
                var across=new Vector2(EclipseGrid.Dx,-EclipseGrid.Dy)*EclipseGrid.RunnerWidth;
                var along=new Vector2(EclipseGrid.Dx,EclipseGrid.Dy)*EclipseGrid.RunnerLength;
                carpet.Reset();
                carpet.Quad(gate-across,gate+across,gate+across+along,gate-across+along,
                    Rect.MinMaxRect(.092f,.02f,.908f,.986f));
                carpet.Upload();

                flags.Reset();
                for(int side=0;side<2;side++)
                {
                    var end=side==0 ? -grid.East : grid.East;
                    var direction=(end-grid.North).normalized;
                    var half=direction*44;
                    foreach(float fraction in new[]{.215f,.785f})
                    {
                        var anchor=Vector2.Lerp(grid.North,end,fraction)-new Vector2(0,252);
                        for(int i=0;i<Strips;i++)
                        {
                            float t0=(float)i/Strips,t1=(float)(i+1)/Strips;
                            var top=anchor+new Vector2(0,215*t0);
                            var bottom=anchor+new Vector2(0,215*t1);
                            flags.Quad(top-half,top+half,bottom+half,bottom-half,
                                Rect.MinMaxRect(.14f,.96f-.91f*t1,.86f,.96f-.91f*t0));
                        }
                    }
                }
                flags.Upload();
            }
            if(data.Custom || custom || resize || seed!=data.decorSeed || density!=data.litter)
            {
                seed=data.decorSeed;
                density=data.litter;
                custom=data.Custom;
                if(custom) ScatterArea(data,posts,pixels);
                else Scatter();
            }
            carpet.Renderer.enabled=!data.Custom && data.carpet;
            if(!custom)
            {
                skin.Bind(carpet.Renderer,"Runner",1);
                skin.Bind(flags.Renderer,"Pennant",2);
            }
            if(custom)
            {
                var mat=leaves.Renderer.sharedMaterial;
                mat.mainTexture=pixels.Debris;
                mat.mainTextureScale=Vector2.one;
                mat.mainTextureOffset=Vector2.zero;
            }
            else skin.Bind(leaves.Renderer,"Debris",3);
            reactive=data.disturbLeaves;
            if(!reactive) ResetLeaves();
            flags.Renderer.enabled=!data.Custom && data.banners;
            breeze=data.breeze;
            frame=-1;
            Animate(Time.time);
        }

        public bool OnCarpet(Vector2 feet) => carpet.Renderer.enabled && grid.OnRunner(feet);

        void ScatterArea(EclipseLayout data,Vector2[] posts,EclipsePixels pixels)
        {
            leaves.Reset();
            for(int y=0;y<grid.Rows;y++)
            for(int x=0;x<grid.Columns;x++)
            {
                if(!EclipseDressing.Debris(data,posts,x,y)) continue;
                var center=data.plan.Center(new Vector2Int(x,y));
                var dx=new Vector2((x+y)%2==0 ? 24 : -24,0);
                var dy=new Vector2(0,6);
                leaves.Quad(center-dx-dy,center+dx-dy,center+dx+dy,center-dx+dy,Rect.MinMaxRect(.05f,.23f,.95f,.81f));
            }
            leaves.Upload();
            loose.Scatter(grid,leaves.Points,pixels.Leaf);
        }

        void Scatter()
        {
            leaves.Reset();
            var random=new System.Random(seed);
            // Keep every candidate independent of the density cutoff. Increasing the
            // slider fills gaps without shuffling the existing clusters.
            for(int side=0;side<4;side++)
            {
                var start=side<2 ? grid.North : -grid.North;
                var end=side%2==0 ? -grid.East : grid.East;
                int slots=(side==0 || side==3 ? grid.Rows : grid.Columns)/3;
                for(int i=0;i<slots;i++)
                {
                    float f=(i+random.Next(30,71)*.01f)/slots;
                    int inset=random.Next(48,81);
                    int width=random.Next(62,115);
                    bool flip=random.Next(2)==0;
                    if(random.Next(100)>=density || (side==0 && Mathf.Abs(f-.5f)<.16f) ||
                        (side==3 && Mathf.Abs(f-.5f)*grid.Rows<4)) continue;
                    var p=Vector2.Lerp(start,end,f)+new Vector2(0,side<2 ? inset : -inset);
                    var dx=new Vector2(width*.5f,0);
                    var dy=new Vector2(0,width*.13f);
                    // Reserve the projected radius of the whole decal at both adjacent edges.
                    p=grid.Clamp(p,dy.y+dx.x*EclipseGrid.Dy/EclipseGrid.Dx+1);
                    if(flip) dx=-dx;
                    leaves.Quad(p-dx-dy,p+dx-dy,p+dx+dy,p-dx+dy,Rect.MinMaxRect(.05f,.23f,.95f,.81f));
                }
            }
            leaves.Upload();
            loose.Scatter(grid,leaves.Points);
        }

        public void ResetLeaves() => loose.Reset();
        public void Disturb(Vector2 feet,Vector2 delta,float seconds)
        {
            if(reactive) loose.Tick(feet,delta,seconds);
        }

        public void Animate(float time)
        {
            int tick=Mathf.FloorToInt(time*12);
            if(!flags.Renderer.enabled || tick==frame || (frame>=0 && breeze==0)) return;
            frame=tick;
            for(int i=0;i<cloth.Length;i++)
            {
                int flag=i/(Strips*4);
                float v=((i/4)%Strips+(i%4>=2 ? 1 : 0))/(float)Strips;
                float phase=tick*.16f+flag*2.1f-v*3.5f;
                var p=flags.Points[i];
                p.x+=Mathf.Round(breeze*v*v*(10*Mathf.Sin(phase)+4*Mathf.Sin(phase*1.8f)));
                p.y+=Mathf.Round(breeze*v*v*3*Mathf.Cos(phase));
                cloth[i]=p;
            }
            flags.Mesh.vertices=cloth;
        }
    }
}
