using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RogueLike25D.Rooms
{
    // One dynamic mesh for all the loose leaves, with a flattened shadow under each.
    internal sealed class EclipseLeaves
    {
        struct Leaf
        {
            public Vector2 home, impulse;
            public float age;
            public bool near;
        }
        readonly Mesh mesh=new Mesh {name="Loose leaves"};
        readonly MeshRenderer renderer;
        readonly Texture2D original;
        EclipseGrid grid;
        Leaf[] leaves=Array.Empty<Leaf>();
        Vector3[] vertices=Array.Empty<Vector3>();
        bool moving;

        public EclipseLeaves(Func<string,Mesh,Texture,int,MeshRenderer> create,List<Object> owned)
        {
            mesh.MarkDynamic();
            owned.Add(mesh);
            var atlas=new Texture2D(12,16,TextureFormat.RGBA32,false) {
                name="Copper leaf", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
            };
            original=atlas;
            owned.Add(atlas);
            string[] rows={"........111.",".....112331.","...11234421.","..12334321..",
                           ".12344221...",".1442211....","141111......","1..........."};
            Color32[] ink={new(0,0,0,0),new(49,30,49,255),new(107,50,64,255),
                           new(161,77,76,255),new(218,142,98,255)};
            for(int y=0;y<8;y++)
            for(int x=0;x<12;x++)
            {
                int index=rows[y][x]=='.' ? 0 : rows[y][x]-'0';
                atlas.SetPixel(x,15-y,ink[index]);
                atlas.SetPixel(x,7-y,index==0 ? Color.clear : new Color(.05f,.02f,.09f,.52f));
            }
            atlas.Apply(false,true);
            renderer=create(mesh.name,mesh,atlas,-182);
        }

        bool custom;
        public void Scatter(EclipseGrid next,List<Vector3> debris,Texture2D petal=null)
        {
            bool area=petal!=null;
            renderer.sharedMaterial.mainTexture=area ? petal : original;
            grid=next;
            custom=area;
            int perCell=area ? 1 : 3;
            leaves=new Leaf[debris.Count/4*perCell];
            vertices=new Vector3[leaves.Length*8];
            var uv=new Vector2[vertices.Length];
            var indices=new int[leaves.Length*12];
            for(int i=0;i<leaves.Length;i++)
            {
                int k=i/perCell*4;
                Vector2 p=(debris[k]+debris[k+2])*.5f;
                p.y=-p.y;
                int slot=i%3-1;
                leaves[i].home=area ? p : grid.Clamp(p+new Vector2(slot*24,Mathf.Sin(p.x+i%3)*10),18);
                for(int layer=0;layer<2;layer++)
                {
                    int q=i+layer*leaves.Length, v=q*4, j=q*6;
                    float y=layer*.5f;
                    uv[v]=new(0,y); uv[v+1]=new(1,y);
                    uv[v+2]=new(1,y+.5f); uv[v+3]=new(0,y+.5f);
                    indices[j]=indices[j+3]=v; indices[j+1]=v+1;
                    indices[j+2]=indices[j+4]=v+2; indices[j+5]=v+3;
                }
            }
            mesh.Clear();
            if(vertices.Length>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            Reset();
            mesh.uv=uv;
            mesh.triangles=indices;
            renderer.enabled=leaves.Length>0;
        }

        public void Reset()
        {
            for(int i=0;i<leaves.Length;i++)
            {
                leaves[i].age=1;
                leaves[i].near=false;
                Pose(i);
            }
            mesh.vertices=vertices;
            moving=false;
        }

        public void Tick(Vector2 feet,Vector2 delta,float seconds)
        {
            bool walking=delta.sqrMagnitude>.001f;
            if(!walking && !moving) return;
            bool upload=moving;
            moving=false;
            for(int i=0;i<leaves.Length;i++)
            {
                ref Leaf leaf=ref leaves[i];
                Vector2 away=leaf.home-feet;
                float range=away.x*away.x+away.y*away.y*2.25f;
                if(range>125*125) leaf.near=false;
                if(walking && !leaf.near && range<90*90)
                {
                    leaf.near=true;
                    if(leaf.age>=1)
                    {
                        leaf.age=0;
                        leaf.impulse=away.normalized*35+delta.normalized*22;
                    }
                }
                if(leaf.age>=1) continue;
                leaf.age=Mathf.Clamp01(leaf.age+seconds/(.65f+.1f*(i%3)));
                moving|=leaf.age<1;
                upload=true;
                Pose(i);
            }
            if(upload) mesh.vertices=vertices;
        }

        void Pose(int i)
        {
            var leaf=leaves[i];
            float t=leaf.age, lift=4*t*(1-t);
            float phase=Mathf.Sin(leaf.home.x);
            Vector2 wind=lift*(leaf.impulse+new Vector2(12*Mathf.Sin(9*t+phase),0));
            Vector2 p=custom ? leaf.home+Vector2.ClampMagnitude(wind,6) : grid.Clamp(leaf.home+wind,18);
            p=new Vector2(Mathf.Round(p.x),-Mathf.Round(p.y));
            float size=8+phase*2;
            Quad(i,p-new Vector2(0,2),new(size,0),new(0,2));
            float angle=phase+lift*Mathf.Sin(7*t+phase);
            Vector2 axis=new(Mathf.Cos(angle),Mathf.Sin(angle));
            float fold=1-lift*.88f*Mathf.Abs(Mathf.Sin(t*12));
            Quad(i+leaves.Length,p+Vector2.up*Mathf.Round(lift*(45+phase*14)),
                axis*size,Vector2.Perpendicular(axis)*(size*.62f*fold));
        }

        void Quad(int index,Vector2 p,Vector2 x,Vector2 y)
        {
            int v=index*4;
            vertices[v]=p-x-y; vertices[v+1]=p+x-y;
            vertices[v+2]=p+x+y; vertices[v+3]=p-x+y;
        }
    }
}
