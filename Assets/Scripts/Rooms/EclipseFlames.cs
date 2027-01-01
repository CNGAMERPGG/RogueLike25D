using System;
using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    // Flame and halo use a single unit quad. The stone, its collision and its
    // sorting pivot stay put while only the flame's atlas rectangle advances.
    internal sealed class EclipseFlames
    {
        sealed class Lamp
        {
            public MeshRenderer post,fire,halo;
            public int frame=-1;
        }
        readonly List<Lamp> lamps=new();
        readonly Func<string,Mesh,Texture,int,MeshRenderer> create;
        readonly Mesh quad;
        EclipseTheme theme;
        int count;
        float elapsed;

        public EclipseFlames(Func<string,Mesh,Texture,int,MeshRenderer> create,Mesh quad)
        {
            this.create=create;
            this.quad=quad;
        }

        public void Configure(EclipseTheme next,List<MeshRenderer> posts,MeshRenderer[] stairs,bool usePosts)
        {
            theme=next;
            elapsed=0;
            count=0;
            foreach(var lamp in lamps) lamp.fire.enabled=lamp.halo.enabled=false;
            if(!theme.Flame) return;
            if(usePosts) foreach(var post in posts) Attach(post);
            foreach(var post in stairs) Attach(post);
        }

        void Attach(MeshRenderer post)
        {
            if(!post.enabled) return;
            if(count==lamps.Count)
            {
                var halo=create("Lamp aura",quad,Texture2D.whiteTexture,0);
                halo.sharedMaterial.SetFloat("_Soft",2);
                lamps.Add(new Lamp{halo=halo,fire=create("Lamp flame",quad,theme.Flame,0)});
            }
            Lamp lamp=lamps[count++];
            lamp.post=post;
            lamp.frame=-1;
            var mat=lamp.fire.sharedMaterial;
            mat.mainTexture=theme.Flame;
            mat.mainTextureScale=theme.Frame(0).size;
            var bounds=post.GetComponent<MeshFilter>().sharedMesh.bounds;
            var offset=post.sharedMaterial.GetVector("_AtlasAdjust");
            Vector3 scale=post.transform.localScale;
            float h=theme.火焰尺寸*bounds.size.y/178;
            float w=h*theme.Flame.width/theme.列数*theme.行数/theme.Flame.height;
            var origin=post.transform.localPosition;
            origin.x+=offset.x*scale.x;
            origin.y+=(bounds.max.y+offset.y)*scale.y+theme.高度偏移;
            lamp.fire.transform.localPosition=origin+Vector3.up*(h*.37f);
            lamp.halo.transform.localPosition=origin+Vector3.up*(h*.22f);
            lamp.fire.transform.localScale=new Vector3(w,h,1);
            lamp.halo.transform.localScale=new Vector3(h*1.6f,h*1.6f,1);
        }

        public void Tick(float seconds,float power)
        {
            if(count==0) return;
            elapsed=(elapsed+seconds)%(theme.帧数/theme.每秒帧数);
            for(int i=0;i<count;i++)
            {
                var lamp=lamps[i];
                bool lit=power>0 && lamp.post.enabled;
                lamp.fire.enabled=lit;
                lamp.halo.enabled=lit && theme.光晕>0;
                if(!lit) continue;
                lamp.halo.sortingOrder=lamp.post.sortingOrder+1;
                lamp.fire.sortingOrder=lamp.post.sortingOrder+2;
                int frame=(Mathf.FloorToInt(elapsed*theme.每秒帧数)+i)%theme.帧数;
                if(frame!=lamp.frame)
                {
                    lamp.fire.sharedMaterial.mainTextureOffset=theme.Frame(frame).min;
                    lamp.frame=frame;
                }
                float strength=lamp.post.sharedMaterial.color.a*power;
                lamp.fire.sharedMaterial.color=new Color(1,1,1,Mathf.Sqrt(strength));
                var light=theme.Light;
                light.a=strength*theme.光晕*(.83f+.17f*Mathf.Sin(elapsed*6.283185f*theme.每秒帧数/theme.帧数+i));
                lamp.halo.sharedMaterial.color=light;
            }
        }
    }
}
