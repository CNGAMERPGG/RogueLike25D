using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RogueLike25D.Rooms
{
    internal sealed class EclipseStairs
    {
        readonly MeshRenderer[] parts=new MeshRenderer[3], lanterns=new MeshRenderer[4];
        readonly Mesh[] meshes=new Mesh[3];
        public bool Open { get; private set; }
        public MeshRenderer[] Lanterns=>lanterns;
        static readonly float[] Brightness={.94f,.44f,.21f};

        public EclipseStairs(Func<string,Mesh,Texture,int,MeshRenderer> create,Mesh lamp,
            Texture floor,Texture crystal,List<Object> owned)
        {
            string[] labels={"Stone steps","Stone risers","Stair supports"};
            for(int i=0;i<parts.Length;i++)
            {
                meshes[i]=new Mesh { name=labels[i] };
                owned.Add(meshes[i]);
                parts[i]=create(labels[i],meshes[i],floor,1005-i);
            }
            for(int i=0;i<lanterns.Length;i++)
                lanterns[i]=create("Stair beacon",lamp,crystal,i%2==0 ? 1006 : 1012);
        }

        public void Configure(EclipseGrid grid,bool open,EclipseSkin skin)
        {
            if(open) for(int i=0;i<parts.Length;i++) skin.Theme.BindSurface(parts[i],5,Brightness[i]);
            Open=open;
            foreach(var part in parts) part.enabled=open;
            if(open) EclipseMasonry.Stairs(meshes[0],meshes[1],meshes[2],grid);
            for(int i=0;i<lanterns.Length;i++)
            {
                lanterns[i].enabled=open;
                if(!open) continue;
                skin.Bind(lanterns[i],"pillar",0);
                var point=grid.OnSteps(i<2 ? 0 : EclipseGrid.Steps*.5f+1.85f,
                    (i%2==0 ? -1 : 1)*EclipseGrid.HalfOpening);
                Vector2 display=grid.Display(point);
                lanterns[i].transform.localPosition=new Vector3(display.x,-display.y);
            }
        }

        public void UpdateDepth(EclipseGrid grid,Vector2 feet,MeshRenderer hero,MeshRenderer shadow,float power)
        {
            bool approach=Open && grid.Progress(feet)>-1.8f && Mathf.Abs(grid.Side(feet))<EclipseGrid.HalfOpening;
            hero.sortingOrder=approach ? 1010 : 0;
            shadow.sortingOrder=approach ? 1009 : -10;
            if(!Open) return;
            for(int i=0;i<lanterns.Length;i++)
            {
                var relative=lanterns[i].transform.localPosition-hero.transform.localPosition;
                float alpha=i%2==1 && relative.y<0 && relative.y>-126 && Mathf.Abs(relative.x)<69 ? .38f : 1;
                float glow=.78f+power*.55f*Mathf.Clamp01(1-relative.magnitude/260);
                lanterns[i].sharedMaterial.color=new Color(glow,glow,glow,alpha);
            }
        }
    }
}
