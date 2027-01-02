using System.Collections.Generic;
using UnityEngine;


namespace RogueLike25D.Rooms
{
    public sealed partial class EclipseRoom
    {
        Texture2D nocturne,transept,portico;
        EclipseAtlas chambers;
        readonly List<MeshRenderer> scenery=new();
        readonly List<Portal> doors=new();
        readonly List<Material> masonry=new();
        int used;
        static readonly Rect Whole=new(0,0,1,1);
        static Rect Icon(int i)=>new((i%4)*.25f+.001f,.75f-i/4*.25f+.002f,.248f,.246f);
        static Rect Cut(EclipseAtlas a,int i)=>a.切片[i].UV(a.图宽,a.图高);

        void LoadCathedral()
        {
            nocturne=Resources.Load<Texture2D>("EclipseRoom/Nocturne");
            transept=Resources.Load<Texture2D>("EclipseRoom/Transept");
            portico=Resources.Load<Texture2D>("EclipseRoom/Portico");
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
            int k=(i*7+(source.pavingSeed&15))%24;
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
            doors.Clear();
            CancelPassage();
            foreach(var mat in masonry)
            {
                mat.SetVector("_Rooms",Vector4.zero);
                mat.SetVector("_Cutaway",Vector4.zero);
            }
            masonry.Clear();
        }

        // Each slot owns a reusable quad, including sloping bridge decks.
        MeshRenderer Panel(Texture2D tex,Rect uv,int order,Color shade,Vector2 a,Vector2 b,Vector2 c,Vector2 d)
        {
            if(used==scenery.Count) scenery.Add(Piece("Sanctuary",Box(0,0,1,1),tex,order));
            var r=scenery[used++];
            r.sharedMaterial.SetVector("_Slide",Vector4.zero);
            r.transform.localPosition=Vector3.zero;
            r.transform.localScale=Vector3.one;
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

        sealed class Portal
        {
            public int room;
            public EclipseDistrict.Span span;
            public MeshRenderer left,right,light;
            public Vector2 center;
            public int first,end;
            public Vector2 tangent;
        }

        void BuildPortal(EclipseDistrict.Span b,bool forward)
        {
            var p=District.Corner(forward ? b.start : b.start+b.step*b.length);
            var u=District.Corner(b.start+b.Across)-District.Corner(b.start);
            if(u.x<0) u=-u;
            var d=(District.Corner(b.start+b.step)-District.Corner(b.start))*(forward ? 1 : -1);
            var gate=new Portal {room=forward ? b.a : b.b,span=b,first=used,tangent=u*(EclipseDistrict.Lane*.5f),center=p};
            doors.Add(gate);
            Vector2 high=Vector2.up*218;
            var half=gate.tangent;
            var tint=new Color(.9f,.89f,1);
            // Each leaf slides behind a stone jamb. Clip its UVs at the jamb instead of squeezing the art.
            gate.left=Panel(portico,Whole,-40,tint,-high,half-high,half,Vector2.zero);
            gate.right=Panel(portico,Whole,-40,tint,-half-high,-high,Vector2.zero,-half);
            gate.left.transform.localPosition=World(p-half);
            gate.right.transform.localPosition=World(p+half);
            var stone=new Rect(.504f,.436f,.49f,.06f);
            var dark=new Color(.44f,.4f,.56f);
            // Project the visible jamb face towards the viewer in both travel directions.
            var front=d.y>0 ? d*.92f : -d*.6f;
            var back=front-(d.y>0 ? d : -d)*1.52f;
            foreach(int sign in new[]{-1,1})
            {
                var edge=p+sign*half;
                var a=edge+front;
                var e=a+u*sign*1.22f;
                var h=high+Vector2.up*22;
                var side=back-front;
                Panel(portico,new Rect(.504f,.503f,.075f,.494f),-35,tint,a-h,e-h,e,a);
                var lip=sign*side.x>0 ? e : a;
                Panel(portico,new Rect(.505f,.504f,.071f,.49f),-36,new Color(.55f,.54f,.69f),
                    lip-h,lip+side-h,lip+side,lip);
                Panel(portico,stone,-34,tint,a-h,e-h,e+side-h,a+side-h);
                // Step down from the lintel onto the exact wall coping, including the front parapet.
                var axis=sign*u;
                var join=edge+axis;
                var run=axis*1.9f;
                var outer=d*1.08f;
                var foot=join+run;
                var low=Vector2.up*EclipseBorder.CopingHeight;
                var tall=Vector2.up*228;
                Panel(portico,new Rect(.503f,.51f,.17f,.488f),-174,tint,join-tall,foot-low,foot,join);
                Panel(portico,stone,-173,tint,join-tall,foot-low,foot-low+outer,join-tall+outer);
                Panel(portico,new Rect(.503f,.912f,.22f,.08f),-172,tint,
                    join-tall,foot-low,foot-low+Vector2.up*18,join-tall+Vector2.up*18);
                // Return the base to the wall plane so the pier never ends in midair.
                var drop=Vector2.up*(d.y>0 ? EclipseBorder.FoundationDepth : 32);
                Panel(portico,new Rect(.503f,.502f,.09f,.1f),-202,dark,a,e,e+drop,a+drop);
                Panel(portico,stone,-201,dark,lip,lip+side,lip+side+drop,lip+drop);
            }
            // A recessed opening with a continuous load-bearing lintel, soffit and cap.
            var left=p-half-u*1.22f-d*.6f-high;
            var right=p+half+u*1.22f-d*.6f-high;
            var depth=d*1.52f;
            if(depth.y>0) { left+=depth; right+=depth; depth=-depth; }
            var crown=Vector2.up*39;
            Panel(portico,stone,-38,dark,left,right,right+depth,left+depth);
            Panel(portico,new Rect(.503f,.916f,.494f,.081f),-33,tint,left-crown,right-crown,right,left);
            Panel(portico,stone,-32,tint,left-crown,right-crown,right+depth-crown,left+depth-crown);
            var end=depth.x>0 ? right : left;
            Panel(portico,new Rect(.504f,.92f,.074f,.078f),-31,dark,end-crown,end+depth-crown,end+depth,end);
            // The bridge deck covers the foundation. Keep the support in place through the whole transition.
            var bottom=p+Vector2.up*EclipseBorder.FoundationDepth;
            if(d.y>0)
                Panel(portico,new Rect(.502f,.502f,.496f,.496f),-204,dark,
                    p-half,p+half,bottom+half,bottom-half);
            Panel(portico,stone,-42,tint,p-half-d*.56f,p+half-d*.56f,p+half+d*.56f,p-half+d*.56f);
            var mat=u*1.95f;
            var runnerEnd=p-d*2.8f;
            Panel(transept,new Rect(.003f,.003f,.494f,.494f),-175,new Color(.78f,.72f,.83f),
                runnerEnd-mat,runnerEnd+mat,p+mat,p-mat);
            gate.light=Upright(Texture2D.whiteTexture,Whole,p+Vector2.up*68,270,95,-32,Color.white);
            gate.light.sharedMaterial.SetFloat("_Soft",2);
            gate.end=used;
            for(int k=gate.first;k<gate.end;k++)
            {
                var piece=scenery[k];
                // The fog veil must cover doors and stonework together.
                if(piece.sortingOrder>-125) piece.sortingOrder-=100;
                piece.sharedMaterial.SetVector("_Portal",new Vector4(0,0,gate.room+1,1));
            }
        }

        void DressCathedral()
        {
            if(District==null) return;
            foreach(var surface in surfaces) masonry.Add(surface.sharedMaterial);
            foreach(var piece in new[]{trimLayer,rimLayer,capLayer,edgeRenderer}) masonry.Add(piece.sharedMaterial);
            foreach(var span in District.bridges)
            {
                BuildPortal(span,true);
                BuildPortal(span,false);
            }
        }

        Vector4 BoundsOf(int id)
        {
            var h=District.halls[id];
            var p=District.Center(id);
            return new Vector4(p.x,p.y,h.w*EclipseGrid.Dy,h.h*EclipseGrid.Dy);
        }

        void AnimateScenery(float dt)
        {
            if(District==null) return;
            bool reveal=Crossing && Progress>0;
            float revealIn=Mathf.SmoothStep(0,1,Progress*1.28f);
            float coverOut=Mathf.SmoothStep(0,1,(Progress-.22f)*1.28f);
            var from=new Vector4(threshold.x,threshold.y,3200*(1-coverOut)-100,0);
            var to=new Vector4(exit.x,exit.y,3200*revealIn-100,0);
            var rooms=new Vector4(RoomIndex+1,reveal ? destination+1 : 0,Crossing ? passageId : 0,GateOpening);
            void Visibility(Material m)
            {
                m.SetVector("_Rooms",rooms);
                m.SetVector("_Source",from);
                m.SetVector("_Target",to);
            }
            foreach(var m in masonry) Visibility(m);
            // Keep the stone silhouette intact, only exposing floor immediately behind the runner.
            var cut=new Vector4(feet.x,feet.y,1,0);
            for(int i=1;i<=4;i++) surfaces[i].sharedMaterial.SetVector("_Cutaway",cut);
            trimLayer.sharedMaterial.SetVector("_Cutaway",cut);
            capLayer.sharedMaterial.SetVector("_Cutaway",cut);
            rimLayer.sharedMaterial.SetVector("_Cutaway",cut);
            air.Fog(BoundsOf(RoomIndex),reveal ? BoundsOf(destination) : default,from,to);
            foreach(var g in doors)
            {
                bool active=g.span==passage;
                bool show=g.room==RoomIndex || (reveal && g.room==destination);
                for(int i=g.first;i<g.end;i++)
                {
                    scenery[i].enabled=show;
                    if(show) Visibility(scenery[i].sharedMaterial);
                }
                if(!show) continue;
                float opened=active ? GateOpening : 0;
                float w=1-opened;
                bool locked=Blocked(g.span);
                var shade=locked ? new Color(.94f,.41f,.49f) : new Color(.92f,.91f,1);
                g.left.enabled=g.right.enabled=w>.001f;
                g.left.transform.localScale=g.right.transform.localScale=new Vector3(w,1,1);
                var left=g.center-g.tangent;
                var right=g.center+g.tangent;
                g.left.sharedMaterial.SetVector("_Portal",new Vector4(left.x,left.y,g.room+1,w));
                g.right.sharedMaterial.SetVector("_Portal",new Vector4(right.x,right.y,g.room+1,w));
                float dy=g.tangent.y*opened;
                g.left.sharedMaterial.SetVector("_Slide",new Vector4(1,dy,0,0));
                g.right.sharedMaterial.SetVector("_Slide",new Vector4(-1,dy,0,0));
                Sample(g.left,portico,new Rect(.002f+.248f*opened,.502f,.248f*w,.496f),shade);
                Sample(g.right,portico,new Rect(.25f,.502f,.248f*w,.496f),shade);
                g.light.sharedMaterial.color=locked ? new Color(.97f,.12f,.19f,.39f) :
                    new Color(.25f,.78f,1,.08f+.22f*opened+.025f*Mathf.Sin(Time.time*3));
            }
            for(int i=0;i<plan.标记.Length;i++)
            {
                var m=plan.标记[i];
                int owner=plan.Owner(m.Cell);
                icons[i].enabled=pools[i].enabled=!HasKey && owner==(Progress<.7f ? RoomIndex : destination)+1;
            }
        }
    }
}
