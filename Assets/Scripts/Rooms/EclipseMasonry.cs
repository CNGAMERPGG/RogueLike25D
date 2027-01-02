using UnityEngine;

namespace RogueLike25D.Rooms
{
    // Source pixels are measured from the top left of each original texture.
    internal static class EclipseMasonry
    {
        static readonly Vector2[] Stone = {
            new(1418,476),new(1326,346),new(848,104),new(320,180),new(1102,234),
            new(598,234),new(944,578),new(356,282),new(638,170),new(344,106),
            new(676,868),new(346,616),new(554,296),new(1436,652),new(1470,250),
            new(958,200),new(1540,496),new(596,694),new(224,314)
        };

        internal sealed class Strip
        {
            readonly Vector3[] points;
            readonly Vector2[] uv;
            readonly int[] indices;
            readonly Vector2[] rooms;
            Vector2[] occlusion;
            public int Owner;
            public bool Foreground;
            public bool SoftCut;
            int count;
            public Strip(int size)
            {
                points=new Vector3[size*4];
                rooms=new Vector2[size*4];
                uv=new Vector2[size*4];
                indices=new int[size*6];
            }
            public void Add(Vector2 a,Vector2 b,Vector2 c,Vector2 d,
                Vector2 ta,Vector2 tb,Vector2 tc,Vector2 td)
            {
                int i=count*4, j=count*6;
                for(int k=i;k<i+4;k++) rooms[k]=new Vector2(Owner,Foreground ? (SoftCut ? 2 : 1) : 0);
                points[i]=World(a); points[i+1]=World(b); points[i+2]=World(c); points[i+3]=World(d);
                uv[i]=ta; uv[i+1]=tb; uv[i+2]=tc; uv[i+3]=td;
                indices[j]=i; indices[j+1]=i+1; indices[j+2]=i+2;
                indices[j+3]=i; indices[j+4]=i+2; indices[j+5]=i+3;
                count++;
            }
            // Only architecture that needs contact shading allocates this channel.
            public void ShadeLast(float a,float b,float c,float d)
            {
                occlusion??=new Vector2[points.Length];
                int i=(count-1)*4;
                // Only explicitly shaded vertices opt in. Missing UV4 can read as (1,1).
                occlusion[i]=new Vector2(a,-1);
                occlusion[i+1]=new Vector2(b,-1);
                occlusion[i+2]=new Vector2(c,-1);
                occlusion[i+3]=new Vector2(d,-1);
            }
            // Positive marker is floor weathering. Negative markers are wall contact shadows.
            public void WeatherLast()
            {
                occlusion??=new Vector2[points.Length];
                for(int i=count*4-4;i<count*4;i++) occlusion[i].y=2;
            }
            static Vector3 World(Vector2 p) => new(p.x,-p.y,0);
            public void Write(Mesh mesh)
            {
                mesh.Clear();
                if(points.Length>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices=points;
                mesh.uv=uv;
                var local=new Vector2[points.Length];
                for(int i=0;i<local.Length;i+=4)
                {
                    local[i+1]=Vector2.right;
                    local[i+2]=Vector2.one;
                    local[i+3]=Vector2.up;
                }
                mesh.uv2=local;
                mesh.uv3=rooms;
                if(occlusion!=null) mesh.uv4=occlusion;
                mesh.triangles=indices;
            }
        }

        // Address each tile separately so an unrelated art change never advances gameplay RNG.
        internal static int Variant(int x,int y,int seed,int accents)
        {
            uint h=unchecked((uint)(seed+x*1274126177+y*668265263));
            h=unchecked((h^(h>>16))*2246822519u);
            h=unchecked((h^(h>>13))*3266489917u);
            h^=h>>16;
            if (h%100<accents) return 15+(int)((h>>8)%4);
            return (int)((h>>8)%15);
        }

        public static void Floor(Mesh mesh,EclipseGrid grid,int seed,int accents,EclipsePlan plan=null,Mesh skirt=null)
        {
            int cells=grid.Columns*grid.Rows, edges=0;
            if(plan!=null)
            for(int x=0;x<grid.Columns;x++)
            for(int y=0;y<grid.Rows;y++)
            {
                if(!plan.Has(x,y)) { cells--; continue; }
                if(!plan.Has(x+1,y)) edges++;
                if(!plan.Has(x,y+1)) edges++;
            }
            var strip=new Strip(cells);
            var faces=new Strip(edges);
            for (int x=0;x<grid.Columns;x++)
            for (int y=0;y<grid.Rows;y++)
            {
                if(plan!=null && !plan.Has(x,y)) continue;
                int tile=plan==null ? Variant(x-grid.Columns/2,y-grid.Rows/2,seed,accents)
                    : EclipseDressing.Tile(plan,x,y,seed,accents);
                if(plan!=null)
                {
                    strip.Owner=faces.Owner=plan.Owner(new Vector2Int(x,y));
                    int sample=tile%16;
                    float l=(sample%4)*.125f+.001f,r=l+.123f,topV=.5f-(sample/4)*.125f-.001f;
                    float lowV=topV-.123f;
                    if(plan.district!=null && !plan.rails.Contains(new Vector2Int(x,y)))
                    {
                        // Choose the brick bond per pair of rows, so neighbouring cells share a bevel.
                        int owner=strip.Owner;
                        int style=plan.district.halls[owner-1].style;
                        int width=style==2 ? 3 : 2;
                        int shift=style is 2 or 4 or 5 ? (y/2)%2 : 0;
                        int column=x+shift;
                        sample=Variant(column/width,y/2,seed+owner,0)%15;
                        float chunk=.123f/width;
                        l=(sample%4)*.125f+.001f+(column%width)*chunk;
                        r=l+chunk;
                        topV=.499f-(sample/4)*.125f-(y%2)*.0615f;
                        lowV=topV-.0615f;
                    }
                    else if(tile>=15) { l=.24f; r=.36f; topV=.74f; lowV=.60f; }
                    strip.Add(grid.Corner(x,y),grid.Corner(x+1,y),grid.Corner(x+1,y+1),grid.Corner(x,y+1),
                        new(l,topV),new(r,topV),new(r,lowV),new(l,lowV));
                    if(strip.Owner>0 && (!plan.Has(x-1,y) || !plan.Has(x+1,y) ||
                        !plan.Has(x,y-1) || !plan.Has(x,y+1))) strip.WeatherLast();
                    Vector2 down=new(0,EclipseBorder.FoundationDepth),corner=grid.Corner(x+1,y+1);
                    void Face(Vector2 a,Vector2 b)=>faces.Add(a,b,b+down,a+down,new(.506f,.746f),new(.595f,.746f),new(.595f,.502f),new(.506f,.502f));
                    if(!plan.Has(x+1,y)) Face(corner,grid.Corner(x+1,y));
                    if(!plan.Has(x,y+1)) Face(grid.Corner(x,y+1),corner);
                    continue;
                }
                Vector2 p=Stone[tile];
                Vector2 center=new(p.x/1672,1-p.y/941);
                var top=new Vector2(0,21f/941);
                var right=new Vector2(42f/1672,0);
                strip.Add(grid.Corner(x,y),grid.Corner(x+1,y),grid.Corner(x+1,y+1),grid.Corner(x,y+1),
                    center+top,center+right,center-top,center-right);
            }
            if(skirt) faces.Write(skirt);
            strip.Write(mesh);
        }

        // Horizontal strips, darker risers and side foundations share the floor atlas.
        // A tread runs half a cell, then drops by StepRise. The last four form a landing.
        public static void Stairs(Mesh treads,Mesh risers,Mesh foundation,EclipseGrid grid)
        {
            const int count=EclipseGrid.Steps, runs=count+4;
            const int half=(int)EclipseGrid.HalfOpening;
            var tops=new Strip(runs*half);
            var fronts=new Strip(count*half);
            var sides=new Strip(runs+half);
            var top=new Vector2(0,19f/941);
            var right=new Vector2(38f/1672,0);
            var drop=new Vector2(0,EclipseGrid.StepRise);
            var baseLine=new Vector2(0,245);
            Vector2 Point(int step,int side) => grid.OnSteps(step*.5f,side)+drop*Mathf.Min(step,count);
            Vector2 Sample(int index)
            {
                Vector2 c=Stone[index%15];
                return new Vector2(c.x/1672,1-c.y/941);
            }
            for(int i=0;i<runs;i++)
            {
                for(int j=-half;j<half;j+=2)
                {
                    Vector2 a=Point(i,j), b=Point(i+1,j), c=Point(i+1,j+2), d=Point(i,j+2);
                    var uv=Sample(i*3+j+half);
                    var rise=i<count ? drop : Vector2.zero;
                    tops.Add(a,b-rise,c-rise,d,uv+top,uv+right,uv-top,uv-right);
                    if(i<count)
                        fronts.Add(b-rise,b,c,c-rise,uv+top,uv+right,uv-top,uv-right);
                    if(i==runs-1)
                        sides.Add(b,b+baseLine,c+baseLine,c,uv+top,uv+right,uv-top,uv-right);
                }
                var p=Point(i,half);
                var q=Point(i+1,half);
                var tile=Sample(i);
                sides.Add(p,q,q+baseLine,p+baseLine,tile+top,tile+right,tile-top,tile-right);
            }
            tops.Write(treads);
            fronts.Write(risers);
            sides.Write(foundation);
        }

        // Keep end caps and the 16-cell central feature at native width.
        // Duplicate two-cell side bays in pairs to extend the wall without scaling the doorway.
        public static void Wall(Mesh mesh,int length,Vector2 a,Vector2 b,
            float u0,float u1,float base0,float base1,float height,bool opening=false)
        {
            int repeats=(length-20)/4;
            var strip=new Strip((opening?4:3)+repeats*2);
            float cursor=0;
            void Segment(int start,int end)
            {
                float f0=start/24f,f1=end/24f;
                float l=Mathf.Lerp(u0,u1,f0),r=Mathf.Lerp(u0,u1,f1);
                var down=new Vector2(0,height);
                var left=Vector2.Lerp(a,b,cursor/length)-down*Mathf.Lerp(base0,base1,f0);
                cursor+=end-start;
                var right=Vector2.Lerp(a,b,cursor/length)-down*Mathf.Lerp(base0,base1,f1);
                strip.Add(left,right,right+down,left+down,new(l,1),new(r,1),new(r,0),new(l,0));
            }
            Segment(0,2);
            for (int i=0;i<repeats;i++) Segment(2,4);
            if(opening)
            {
                int half=(int)EclipseGrid.HalfOpening;
                Segment(4,12-half);
                cursor+=half*2;
                Segment(12+half,20);
            }
            else Segment(4,20);
            for (int i=0;i<repeats;i++) Segment(20,22);
            Segment(22,24);
            strip.Write(mesh);
        }
    }
}
