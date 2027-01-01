using System;
using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    // Native pixel sprites. Geometry uses the same 45 : 18.75 grid for all four facings.
    internal sealed class EclipsePixels
    {
        [Serializable]
        sealed class Palette
        {
            public string[] 石材=null,月光=null,鎏金=null,封印=null,瞳光=null;
            public Color32[] Resolve()
            {
                int next=1;
                var inks=new Color32[24];
                void Read(string[] row,int count,string label)
                {
                    if(row==null || row.Length!=count) throw new FormatException(label+" 需要 "+count+" 个颜色");
                    foreach(string hex in row)
                    {
                        if(hex?.Length!=6 || !ColorUtility.TryParseHtmlString("#"+hex,out Color color))
                            throw new FormatException(label+" 色值无效 "+hex);
                        inks[next++]=color;
                    }
                }
                Read(石材,10,"石材"); Read(月光,5,"月光"); Read(鎏金,4,"鎏金");
                Read(封印,3,"封印"); Read(瞳光,1,"瞳光");
                return inks;
            }
        }
        readonly Color32[] palette;
        readonly List<UnityEngine.Object> owned;
        public readonly Texture2D Tiles,Wall,Rail,Stone,Post,Seal,Star,Debris,Runner,Medallion,Leaf;
        readonly Dictionary<(int,bool,bool),Texture2D> doors=new();
        readonly Texture2D[] arrows=new Texture2D[4];

        sealed class Canvas
        {
            public readonly int w,h;
            public readonly Color32[] pixels;
            readonly Color32[] ink;
            public Canvas(int width,int height,Color32[] palette) { ink=palette; w=width; h=height; pixels=new Color32[w*h]; }
            public void Dot(int x,int y,int i)
            {
                if((uint)x>=w || (uint)y>=h) return;
                pixels[(h-1-y)*w+x]=ink[i];
            }
            public void Box(int x,int y,int dx,int dy,int ink)
            {
                for(int j=y;j<y+dy;j++) for(int i=x;i<x+dx;i++) Dot(i,j,ink);
            }
            public void Line(int x,int y,int a,int b,int ink)
            {
                int n=Math.Max(1,Math.Max(Math.Abs(a-x),Math.Abs(b-y)));
                for(int i=0;i<=n;i++) Dot(x+Mathf.RoundToInt((a-x)*i/(float)n),y+Mathf.RoundToInt((b-y)*i/(float)n),ink);
            }
            public void Gem(int x,int y,int rx,int ry,int ink)
            {
                for(int j=-ry;j<=ry;j++)
                {
                    int r=rx*(ry-Math.Abs(j))/ry;
                    Box(x-r,y+j,r*2+1,1,ink);
                }
            }
            public void Oval(int x,int y,int rx,int ry,int ink)
            {
                for(int j=-ry;j<=ry;j++)
                {
                    int r=Mathf.RoundToInt(rx*Mathf.Sqrt(1-j*j/(float)(ry*ry)));
                    Box(x-r,y+j,r*2+1,1,ink);
                }
            }
            public void Course(int y,int height,int shade)
            {
                Box(0,y,w,height,1);
                Box(0,y+1,w,height-2,shade);
                Box(0,y+1,w,1,shade+2);
                Box(0,y+height-2,w,1,shade-1);
            }
        }
        Texture2D Make(string id,int w,int h,Action<Canvas> paint)
        {
            var image=new Canvas(w,h,palette);
            paint(image);
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false){
                name="Luna/"+id,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            t.SetPixels32(image.pixels);
            t.Apply(false,true);
            owned.Add(t);
            return t;
        }

        public EclipsePixels(List<UnityEngine.Object> assets)
        {
            owned=assets;
            palette=JsonUtility.FromJson<Palette>(Resources.Load<TextAsset>("EclipseRoom/LunaPalette").text).Resolve();
            Medallion=Make("Orrery",240,100,c=>{
                void Ring(int r,int color)
                {
                    for(int i=0;i<720;i++)
                    {
                        float t=i*Mathf.PI/360;
                        c.Dot(120+Mathf.RoundToInt(r*Mathf.Cos(t)),50+Mathf.RoundToInt(r*Mathf.Sin(t)*5/12),color);
                    }
                }
                Ring(114,2); Ring(111,7); Ring(106,3); Ring(96,17); Ring(92,2); Ring(71,6);
                for(int i=0;i<48;i++)
                {
                    float t=i*Mathf.PI/24;
                    int x=120+Mathf.RoundToInt(101*Mathf.Cos(t)),y=50+Mathf.RoundToInt(42*Mathf.Sin(t));
                    if(i%6==0)
                    {
                        c.Gem(x,y,10,5,2); c.Gem(x,y,7,3,17); c.Gem(x,y,4,2,9);
                    }
                    else c.Box(x,y,2,1,7);
                }
                for(int i=0;i<8;i++)
                {
                    float t=i*Mathf.PI/4;
                    int X(float a,int r)=>120+Mathf.RoundToInt(Mathf.Cos(a)*r);
                    int Y(float a,int r)=>50+Mathf.RoundToInt(Mathf.Sin(a)*r*5/12);
                    for(int k=-1;k<=1;k+=2)
                        c.Line(X(t,86),Y(t,86),X(t+k*.45f,44),Y(t+k*.45f,44),7);
                }
                c.Oval(120,50,46,19,2); c.Oval(120,50,42,17,7); c.Oval(120,50,39,16,3);
                c.Oval(120,50,31,13,18); c.Oval(129,46,28,12,3);
                c.Gem(132,47,10,6,13); c.Gem(132,47,5,3,15);
            });
            Tiles=Make("Slate",32*19,32,c=>{
                var rng=new System.Random(281);
                for(int i=0;i<19;i++)
                {
                    int x=i*32,baseInk=i%5==0 ? 3 : 4;
                    c.Box(x,0,32,32,2);
                    c.Box(x+1,1,31,31,baseInk+1);
                    c.Box(x+1,2,30,29,baseInk);
                    for(int k=0;k<13;k++) c.Box(x+rng.Next(3,27),rng.Next(2,30),rng.Next(1,5),1,k%4==0 ? 5 : 3);
                    if(i%4==1)
                    {
                        c.Line(x+9,1,x+13,7,2); c.Line(x+13,7,x+11,10,2); c.Line(x+11,10,x+15,13,3);
                    }
                    if(i<15) continue;
                    for(int k=0;k<4;k++) c.Gem(x+16,16,14-k*3,14-k*3,k%2==0 ? 7 : 3);
                    c.Gem(x+16,16,2,2,9);
                }
            });
            Stone=Make("Coping",30,18,c=>{
                c.Course(0,18,5); c.Box(1,2,1,13,7); c.Box(27,2,2,13,4);
                c.Line(9,1,4,6,4); c.Line(4,6,7,9,4);
            });
            Wall=Make("Lancets",96,112,c=>{
                c.Box(0,0,96,112,2);
                for(int j=0;j<10;j++) for(int k=-1;k<5;k++)
                {
                    int x=k*24+(j%2)*12,y=j*11;
                    c.Box(x,y,23,10,3+(k+j+1)%2); c.Box(x,y,23,1,5);
                    c.Box(x+2,y+8,18,1,3);
                }
                c.Course(0,10,6); c.Course(11,6,4);
                c.Course(95,7,5); c.Course(102,10,4);
                for(int k=0;k<2;k++)
                {
                    int x=k*48+24;
                    for(int j=-18;j<=18;j++)
                    {
                        int y=18+Math.Abs(j)*4/3;
                        c.Box(x+j,y,1,94-y,1);
                        if(Math.Abs(j)>16) continue;
                        c.Box(x+j,y+2,1,90-y,6);
                        if(Math.Abs(j)>13) continue;
                        c.Box(x+j,y+6,1,83-y,2);
                        if(Math.Abs(j)<11) c.Box(x+j,y+11,1,75-y,k==0 ? 11 : 3);
                    }
                    for(int i=-1;i<=1;i++)
                    {
                        c.Box(x+i*7,46,2,42,1); c.Box(x+i*7+2,47,1,39,6);
                        c.Gem(x+i*7,60+i*i*7,2,7,k==0 ? 12 : 5);
                    }
                    c.Gem(x,41,9,12,1); c.Gem(x,41,7,10,7); c.Gem(x,41,6,8,2);
                    c.Gem(x,41,3,6,k==0 ? 13 : 8); c.Gem(x,40,1,3,k==0 ? 15 : 9);
                    c.Box(x-18,89,37,2,6);
                    x-=24;
                    c.Box(x,10,6,88,1); c.Box(x,12,5,82,5); c.Box(x,12,2,82,7);
                    c.Box(x,17,8,5,2); c.Box(x,18,8,1,18); c.Box(x,85,8,6,3); c.Box(x,85,8,1,7);
                    c.Gem(x+2,29,3,5,17); c.Gem(x+2,29,1,3,19);
                }
            });
            Rail=Make("Arcade",48,56,c=>{
                c.Box(0,0,48,56,2);
                c.Course(0,10,6); c.Course(11,5,4); c.Course(47,9,4);
                for(int i=0;i<48;i+=12)
                {
                    c.Box(i,16,3,31,4); c.Box(i,16,1,30,7); c.Box(i,17,5,3,5);
                    c.Gem(i+6,29,4,9,5); c.Gem(i+6,29,3,7,2); c.Gem(i+6,29,1,4,8);
                }
            });
            Post=Make("Lantern",64,80,c=>{
                c.Gem(32,66,29,13,1); c.Gem(32,62,29,12,5); c.Gem(32,61,25,10,8);
                c.Gem(32,61,23,9,3);
                for(int j=-16;j<=16;j++)
                {
                    int y=57-Math.Abs(j)*5/12;
                    c.Box(32+j,y-35,1,42,1); c.Box(32+j,y-33,1,38,j<0 ? 5 : 3);
                    if(j%7==0) c.Box(32+j,y-31,1,34,j<0 ? 8 : 6);
                    c.Dot(32+j,y+2,17);
                }
                c.Gem(32,29,23,10,1); c.Gem(32,26,23,10,7); c.Gem(32,25,20,8,3);
                c.Gem(32,23,14,6,12); c.Gem(32,23,12,4,14);
                c.Gem(32,13,9,13,11); c.Gem(32,13,7,11,13); c.Gem(31,11,4,8,14);
                c.Line(30,7,30,16,15);
            });
            Seal=Make("Sigil",48,24,c=>{
                for(int i=0;i<5;i++) c.Oval(24,12,23-i*4,11-i*2,new[]{1,8,11,13,15}[i]);
                c.Gem(24,12,17,8,3); c.Gem(24,12,14,6,14); c.Gem(24,12,10,4,11);
            });
            Star=Make("Relic",40,52,c=>{
                c.Gem(20,45,18,6,1); c.Gem(20,43,15,5,18); c.Gem(20,43,12,4,4);
                c.Gem(20,22,15,21,16); c.Gem(20,22,13,19,18); c.Gem(20,22,11,16,2);
                c.Gem(20,22,6,12,19); c.Gem(20,21,4,8,15); c.Gem(20,21,12,1,19);
            });
            Leaf=Make("Petal",12,16,c=>{
                c.Gem(6,12,5,2,1);
                c.Gem(6,4,5,3,16);
                c.Line(1,6,10,1,18);
                c.Line(4,4,6,1,17);
                c.Dot(8,2,19);
            });
            Debris=Make("Shards",32,12,c=>{
                for(int i=0;i<7;i++)
                {
                    int x=4+i*4,y=4+i*7%5;
                    c.Gem(x,y+1,3,1,2); c.Gem(x,y,2,1,i%3==0 ? 17 : 6); c.Dot(x,y-1,i%3==0 ? 18 : 8);
                }
            });
            Runner=Make("Keeper",48*8,60,c=>{
                for(int frame=0;frame<8;frame++)
                {
                    int x=frame*48+24,y=22+(frame%4==1 ? 1 : 0);
                    int stride=Mathf.RoundToInt(4*Mathf.Sin(frame*Mathf.PI/4));
                    for(int i=-1;i<=1;i+=2)
                    {
                        c.Box(x+i*(5+stride)-3,46,7,12,1); c.Box(x+i*(5+stride)-2,50,4,4,17);
                    }
                    c.Gem(x-4,y+21,17,13,1); c.Gem(x-4,y+20,15,11,11);
                    c.Box(x-9,y+11,20,17,2); c.Box(x-6,y+12,12,14,6); c.Box(x-8,y+22,17,2,18);
                    c.Gem(x+1,y+16,4,6,18); c.Gem(x+1,y+16,2,4,14);
                    c.Oval(x,y,18,17,1); c.Gem(x-6,y-9,10,12,1);
                    c.Oval(x,y-1,16,16,11); c.Oval(x-2,y-4,13,12,12);
                    c.Line(x-13,y-10,x-5,y-16,14); c.Line(x-5,y-16,x+5,y-16,13);
                    c.Oval(x+3,y+4,13,10,18); c.Oval(x+3,y+5,13,10,1);
                    c.Box(x-2,y+4,2,4,23); c.Box(x+8,y+4,2,4,23);
                    c.Gem(x+3,y-7,4,5,17); c.Gem(x+3,y-7,2,3,19);
                    c.Box(x-10,y+12,20,3,20); c.Box(x-6,y+12,12,1,21);
                    c.Line(x+15,y+27,x+19,y+3,18); c.Gem(x+19,y+2,4,6,1); c.Gem(x+19,y+2,2,4,14);
                }
            });
        }

        public Texture2D Door(int width,bool closed,bool front)
        {
            var key=(width,closed,front);
            if(doors.TryGetValue(key,out var cached)) return cached;
            int w=width*24,h=front ? 25 : 106;
            return doors[key]=Make("Threshold",w,h,c=>{
                int color=closed ? 21 : 13;
                for(int i=0;i<w;i++)
                {
                    int d=Math.Min(i,w-1-i);
                    int top=front ? h-6 : Mathf.RoundToInt(3+41*Mathf.Pow(1-2f*d/w,1.45f));
                    c.Box(i,top,1,h-top,1);
                    c.Dot(i,top+1,8); c.Dot(i,top+3,17);
                    if(d>3) c.Dot(i,top+5,color);
                    if(!front && d>5)
                    {
                        c.Box(i,top+8,1,h-top-8,closed ? 16 : 11);
                        if(i%7==0) c.Box(i,top+9,1,h-top-9,closed ? 1 : 12);
                    }
                    c.Box(i,h-3,1,2,color);
                }
                foreach(int x in new[]{0,w-6})
                {
                    c.Box(x,front ? 6 : 40,6,h,1); c.Box(x+1,front ? 7 : 41,4,h-43+(front?34:0),6);
                    c.Box(x+2,front ? 7 : 41,1,h,9); c.Gem(x+3,front ? 5 : 41,3,5,color);
                }
                if(closed)
                {
                    c.Box(0,h-16,w,4,16); c.Box(0,h-15,w,1,18);
                    c.Gem(w/2,h-15,6,8,1); c.Gem(w/2,h-15,4,6,21); c.Box(w/2-1,h-17,3,5,1);
                }
                else if(!front)
                {
                    c.Gem(w/2,18,6,10,1); c.Gem(w/2,18,4,7,14); c.Gem(w/2,18,2,5,15);
                }
            });
        }

        public Texture2D Arrow(Vector2Int normal)
        {
            int index=normal.x+normal.y>0 ? 2 : 0;
            if(normal.y!=0) index++;
            if(arrows[index]) return arrows[index];
            return arrows[index]=Make("Waymark",40,20,c=>{
                int dx=normal.x-normal.y,dy=normal.x+normal.y;
                for(int k=-1;k<=1;k+=2)
                {
                    int x=20+k*dx*5,y=10+k*dy*2;
                    c.Line(x+dx*5,y+dy*2,x-dx*6,y+dy*3,14);
                    c.Line(x+dx*5,y+dy*2,x+dx*3,y-dy*3,14);
                    c.Line(x+dx*4,y+dy*2,x-dx*5,y+dy*3,15);
                }
            });
        }
    }
}
