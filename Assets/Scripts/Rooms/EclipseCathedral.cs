using System.Collections.Generic;
using UnityEngine;


namespace RogueLike25D.Rooms
{
    public sealed partial class EclipseRoom
    {
        Texture2D nocturne,vesperStone,vesperGate;
        List<(Vector2 point,int owner)> wallLamps;
        readonly List<(int owner,MeshRenderer pillar,MeshRenderer halo,MeshRenderer shadow)> lightsOnWall=new();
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
            vesperStone=Resources.Load<Texture2D>("EclipseRoom/VesperStone");
            vesperGate=Resources.Load<Texture2D>("EclipseRoom/VesperGate");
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
            lightsOnWall.Clear();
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
            r.name="Sanctuary";
            r.sharedMaterial.SetVector("_Grille",Vector4.zero);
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
            public MeshRenderer grate,shade,light;
            public int first,end;
        }

        // Source rectangles in the transparent 1278 x 1230 sprite sheet, from top left.
        static Rect SpriteArea(int x,int y,int w,int h)=>new(x/1278f,1-(y+h)/1230f,w/1278f,h/1230f);
        static readonly Rect Arch=SpriteArea(6,2,626,557);
        static readonly Rect Iron=SpriteArea(742,78,445,443);
        static readonly Rect Ruby=SpriteArea(219,760,201,407);
        static readonly Rect Lantern=SpriteArea(848,635,224,586);

        MeshRenderer Glow(Vector2 center,float w,float h,int order,Color color)
        {
            var glow=Upright(Texture2D.whiteTexture,Whole,center+Vector2.up*h*.5f,w,h,order,color);
            glow.sharedMaterial.SetFloat("_Soft",3);
            return glow;
        }

        void BuildPortal(EclipseDistrict.Span b,bool forward)
        {
            var p=District.Corner(forward ? b.start : b.start+b.step*b.length);
            var u=District.Corner(b.start+b.Across)-District.Corner(b.start);
            if(u.x<0) u=-u;
            var d=(District.Corner(b.start+b.step)-District.Corner(b.start))*(forward ? 1 : -1);
            var gate=new Portal {room=forward ? b.a : b.b,span=b,first=used};
            doors.Add(gate);
            var half=u*(EclipseDistrict.Lane*.5f);
            var front=d.y>0 ? d*.56f : -d*.56f;
            var rise=Vector2.up*306;
            var surround=u*6.3f;
            var tint=new Color(.91f,.89f,.99f);
            var dark=new Color(.34f,.30f,.47f);
            var edge=new Rect(.005f,.964f,.113f,.028f);
            var block=new Rect(.506f,.505f,.081f,.489f);
            // Continuous threshold and exposed foundation stay behind the deck.
            if(d.y>0)
            {
                var bottom=p+Vector2.up*EclipseBorder.FoundationDepth;
                Panel(vesperStone,block,-204,dark,p-half,p+half,bottom+half,bottom-half);
            }
            Panel(vesperStone,edge,-174,tint,p-half-d*.72f,p+half-d*.72f,p+half+d*.72f,p-half+d*.72f);
            var runnerEnd=p-d*6;
            var mat=u*1.58f;
            Panel(vesperStone,new Rect(.503f,.002f,.494f,.495f),-171,tint,p-mat,p+mat,runnerEnd+mat,runnerEnd-mat);
            // Multiple depth slices share the keystone profile and expose the recessed inner arch.
            for(int i=-4;i<4;i++)
            {
                var center=p+front*(i/4f);
                Panel(vesperGate,Arch,-159+i,dark,
                    center-surround-rise,center+surround-rise,center+surround,center-surround);
            }
            var gateHeight=Vector2.up*230;
            gate.shade=Panel(Texture2D.whiteTexture,Whole,-155,new Color(.04f,.024f,.08f,1),
                p-half-gateHeight,p+half-gateHeight,p+half,p-half);
            gate.grate=Panel(vesperGate,Iron,-152,tint,p-half-gateHeight,p+half-gateHeight,p+half,p-half);
            gate.grate.name="Vesper portcullis";
            Panel(vesperGate,Arch,-144,tint,p+front-surround-rise,p+front+surround-rise,
                p+front+surround,p+front-surround);
            foreach(int sign in new[]{-1,1})
            {
                var foot=p+sign*u*4.14f-d*1.33f;
                Glow(foot,145,54,-168,new Color(.024f,.015f,.04f,.85f));
                Upright(vesperGate,Ruby,foot,58,118,-140,Color.white);
                Glow(foot-Vector2.up*98,93,92,-139,new Color(.97f,.09f,.24f,.18f));
            }
            gate.light=Glow(p,336,149,-165,Color.white);
            gate.end=used;
            for(int k=gate.first;k<gate.end;k++)
                scenery[k].sharedMaterial.SetVector("_Portal",new Vector4(0,0,gate.room+1,1));
        }

        void DressCathedral()
        {
            if(District==null) return;
            foreach(var surface in surfaces) masonry.Add(surface.sharedMaterial);
            foreach(var piece in new[]{trimLayer,rimLayer,capLayer,edgeRenderer}) masonry.Add(piece.sharedMaterial);
            foreach(var lamp in wallLamps)
            {
                var at=lamp.point+Vector2.up*10;
                var pillar=Upright(vesperGate,Lantern,at,89,232,-149,Color.white);
                pillar.name="Vesper lamp";
                var dx=Vector2.right*42;
                var tail=at+new Vector2(-114,-65);
                var shadow=Panel(vesperGate,Lantern,-197,new Color(.08f,.04f,.15f,.55f),
                    tail-dx,tail+dx,at+dx,at-dx);
                var halo=Glow(at-Vector2.up*204,152,149,-148,new Color(.42f,.56f,1,.27f));
                var id=new Vector4(0,0,lamp.owner,1);
                pillar.sharedMaterial.SetVector("_Portal",id);
                halo.sharedMaterial.SetVector("_Portal",id);
                shadow.sharedMaterial.SetVector("_Portal",id);
                lightsOnWall.Add((lamp.owner-1,pillar,halo,shadow));
            }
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
            foreach(var lamp in lightsOnWall)
            {
                bool lit=lamp.owner==RoomIndex || (reveal && lamp.owner==destination);
                lamp.shadow.enabled=lamp.pillar.enabled=lamp.halo.enabled=lit;
                if(!lit) continue;
                Visibility(lamp.shadow.sharedMaterial);
                Visibility(lamp.pillar.sharedMaterial);
                Visibility(lamp.halo.sharedMaterial);
                lamp.halo.sharedMaterial.color=new Color(.41f,.54f,1,.24f+.049f*Mathf.Sin(Time.time*2+lamp.owner));
            }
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
                bool locked=Blocked(g.span);
                g.grate.sharedMaterial.SetVector("_Grille",new Vector4(1,opened*.84f,Iron.y,Iron.height));
                g.grate.sharedMaterial.color=locked  ? new Color(1,.48f,.53f) : new Color(.92f,.93f,1);
                g.shade.sharedMaterial.color=new Color(.035f,.018f,.063f,1-opened);
                g.light.sharedMaterial.color=locked ? new Color(.85f,.08f,.12f,.36f) :
                    new Color(.41f,.47f,.96f,.08f+.31f*opened);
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
