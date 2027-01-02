using System.Collections.Generic;
using UnityEngine;


namespace RogueLike25D.Rooms
{
    public sealed partial class EclipseRoom
    {
        Texture2D nocturne,vesperStone,vesperGate,keep;
        List<(Vector2 a,Vector2 b,int owner)> lowerArches;
        List<(Vector2 point,int owner)> wallNiches;
        readonly List<(int owner,MeshRenderer piece)> architecture=new();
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
            relics=Resources.Load<Texture2D>("EclipseRoom/VesperRelics");
            keep=Resources.Load<Texture2D>("EclipseRoom/VesperKeep");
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
            for(int i=0;i<used;i++)
            {
                scenery[i].enabled=false;
                scenery[i].name="Unused sanctuary slot";
            }
            used=0;
            doors.Clear();
            lightsOnWall.Clear();
            architecture.Clear();
            glimmers.Clear();
            surfaces[0].sharedMaterial.SetFloat("_Flagstone",0);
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
            r.sharedMaterial.SetVector("_Cutaway",Vector4.zero);
            r.transform.localPosition=Vector3.zero;
            r.transform.localScale=Vector3.one;
            var mesh=r.GetComponent<MeshFilter>().sharedMesh;
            if(mesh.vertexCount!=4)
            {
                mesh.Clear();
                mesh.vertices=new Vector3[4];
                mesh.uv=new[]{Vector2.up,Vector2.one,Vector2.right,Vector2.zero};
                mesh.triangles=new[]{0,1,2,0,2,3};
            }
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
            public Vector2 center,normal;
            public int frame;
        }

        // Source rectangles in the transparent 1278 x 1230 sprite sheet, from top left.
        static Rect SpriteArea(int x,int y,int w,int h)=>new(x/1278f,1-(y+h)/1230f,w/1278f,h/1230f);
        static Rect KeepArea(int x,int y,int w,int h)=>new(x/1254f,1-(y+h)/1254f,w/1254f,h/1254f);
        static readonly Rect Arch=KeepArea(7,23,630,501);
        static readonly Rect Arcade=KeepArea(699,48,516,478);
        static readonly Rect Statue=KeepArea(763,564,319,646);
        static readonly Rect Iron=SpriteArea(742,78,445,443);
        static readonly Rect Ruby=SpriteArea(219,760,201,407);
        static readonly Rect Lantern=KeepArea(178,555,285,675);

        MeshRenderer Glow(Vector2 center,float w,float h,int order,Color color)
        {
            var glow=Upright(Texture2D.whiteTexture,Whole,center+Vector2.up*h*.5f,w,h,order,color);
            glow.sharedMaterial.SetFloat("_Soft",3);
            return glow;
        }

        // Upper silhouette and inner opening in VesperKeep source pixels.
        static readonly Vector2[] Roof={
            new(14,101),new(43,98),new(45,68),new(76,67),new(78,35),new(175,35),
            new(177,67),new(214,69),new(215,98),new(238,99),new(239,118),new(288,118),
            new(322,87),new(357,118),new(405,118),new(406,99),new(430,98),new(431,68),
            new(466,67),new(467,35),new(565,35),new(566,68),new(601,68),new(602,99),new(630,101)
        };
        static readonly Vector2[] Vault={
            new(231,518),new(230,474),new(208,458),new(208,310),new(221,267),
            new(252,232),new(286,214),new(322,206),new(358,214),new(393,234),
            new(423,270),new(435,312),new(435,458),new(414,474),new(413,518)
        };

        void ArchDepth(Vector2 origin,Vector2 width,Vector2 rise,Vector2 depth)
        {
            var shell=Panel(vesperStone,Whole,-148,new Color(.87f,.85f,.97f),
                origin,origin+width,origin+width-rise,origin-rise);
            shell.name="Vault returns";
            var strip=new EclipseMasonry.Strip(Roof.Length+Vault.Length+3);
            Vector2 At(Vector2 px)=>origin+width*((px.x-7)/315f-1)-rise*((524-px.y)/501f);
            void Face(Vector2 a,Vector2 b,bool cap)
            {
                var start=At(a);
                var end=At(b);
                float top=cap ? .991f : .841f;
                float bottom=cap ? .964f : .65f;
                strip.Add(start,end,end-depth,start-depth,new(.503f,top),new(.591f,top),
                    new(.591f,bottom),new(.503f,bottom));
            }
            for(int i=1;i<Roof.Length;i++) Face(Roof[i-1],Roof[i],true);
            for(int i=1;i<Vault.Length;i++) Face(Vault[i-1],Vault[i],false);
            float x=depth.x>0 ? 38 : 605;
            float edgeX=depth.x>0 ? 16 : 628;
            Face(new Vector2(edgeX,101),new Vector2(edgeX,131),false);
            Face(new Vector2(edgeX,131),new Vector2(x,127),false);
            Face(new Vector2(x,127),new Vector2(x,450),false);
            Face(new Vector2(x,450),new Vector2(edgeX,483),false);
            Face(new Vector2(edgeX,483),new Vector2(edgeX,520),false);
            strip.Write(shell.GetComponent<MeshFilter>().sharedMesh);
        }

        Dictionary<Vector2Int,(Vector2 inner,Vector2 outer)> wallSockets;

        void BuildPortal(EclipseDistrict.Span b,bool forward)
        {
            var vertex=forward ? b.start : b.start+b.step*b.length;
            var p=District.Corner(vertex);
            var u=District.Corner(b.start+b.Across)-District.Corner(b.start);
            var across=u.x<0 ? -b.Across : b.Across;
            if(u.x<0) u=-u;
            var d=(District.Corner(b.start+b.step)-District.Corner(b.start))*(forward ? 1 : -1);
            var gate=new Portal {room=forward ? b.a : b.b,span=b,first=used,center=p,normal=new Vector2(-u.y,u.x).normalized};
            doors.Add(gate);
            var half=u*(EclipseDistrict.Lane*.5f);
            var outward=d*EclipseBorder.Thickness;
            var depth=d.y>0 ? outward : -outward;
            var front=d.y>0 ? depth : Vector2.zero;
            var rise=Vector2.up*318;
            var surround=u*7.23f;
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
            var runnerEnd=p-d*(District.halls[gate.room].role=="首领" ? 8.5f : 7.2f);
            var mat=u*1.36f;
            Panel(vesperStone,new Rect(.503f,.002f,.494f,.495f),-171,tint,p-mat,p+mat,runnerEnd+mat,runnerEnd-mat);
            var face=p+front;
            gate.frame=used;
            ArchDepth(face,surround,rise,depth);
            var gateHeight=Vector2.up*201;
            var recess=face-depth*.48f;
            var ironWidth=u*2.81f;
            // Carved shoulders step down into a parapet or continue the full-height rear wall.
            foreach(int sign in new[]{-1,1})
            {
                var axis=u*sign;
                if(d.y<0)
                {
                    var a=p+axis*2.55f;
                    var outer=p+axis*6.7f;
                    var offset=-d*2.3f+u*.8f;
                    Panel(Texture2D.whiteTexture,Whole,-166,new Color(.037f,.021f,.074f,.39f),a,outer,outer+offset,a+offset);
                }
                var start=p+axis*5.6f;
                var jamb=vertex+across*(sign*EclipseDistrict.Lane/2);
                var socket=wallSockets[jamb];
                var end=socket.inner;
                float level=d.y>0 ? EclipseBorder.ParapetHeight+10 : EclipseBorder.WallHeight+6;
                var top=start-Vector2.up*220;
                var landing=end-Vector2.up*level;
                var back=socket.outer-Vector2.up*level;
                // The load-bearing wall stops at the reveal. It never spans the clear opening.
                var sill=District.Corner(jamb);
                var head=sill-Vector2.up*220;
                Panel(vesperStone,block,-171,dark,head,top,start,sill);
                Panel(vesperStone,edge,-169,tint,head,top,top+outward,head+outward);
                if(d.y>0) Panel(vesperStone,block,-170,dark,head+outward,top+outward,start+outward,sill+outward);
                Panel(vesperStone,block,-170,new Color(.77f,.75f,.87f),top,landing,end,start);
                // Both lip edges land on the same cap plane and thickness as the wall.
                var shoulder=Panel(vesperStone,edge,-169,new Color(.72f,.72f,.72f),top,landing,back,top+outward);
                shoulder.name="Gate shoulder";
                if(d.y>0)
                {
                    Panel(vesperStone,block,-170,new Color(.62f,.59f,.75f),
                        top+outward,back,socket.outer,start+outward);
                    Panel(vesperStone,edge,-168,tint,top+outward,back,
                        back+Vector2.up*10,top+outward+Vector2.up*10);
                }
                var band=Vector2.up*(d.y>0 ? 20 : 12);
                Panel(vesperStone,edge,-168,tint,top,landing,landing+band,top+band);
                if(d.y>0)
                {
                    var baseAt=start+front;
                    var down=Vector2.up*EclipseBorder.FoundationDepth;
                    Panel(vesperStone,block,-190,dark,baseAt,socket.outer,socket.outer+down,baseAt+down);
                    Panel(vesperStone,block,-189,dark,p+front+half*sign,baseAt,baseAt+down,p+front+half*sign+down);
                }
            }
            gate.shade=Panel(Texture2D.whiteTexture,Whole,-155,new Color(.04f,.024f,.08f,1),
                recess-ironWidth-gateHeight,recess+ironWidth-gateHeight,recess+ironWidth,recess-ironWidth);
            gate.grate=Panel(vesperGate,Iron,-152,tint,recess-ironWidth-gateHeight,recess+ironWidth-gateHeight,recess+ironWidth,recess-ironWidth);
            gate.grate.name="Vesper portcullis";
            Panel(keep,Arch,-144,tint,p+front-surround-rise,p+front+surround-rise,
                p+front+surround,p+front-surround);
            foreach(int sign in new[]{-1,1})
            {
                var foot=face+sign*u*4.28f+depth*.76f;
                // A projecting plinth under each crystal returns to the facade instead of hanging over the void.
                var ledge=foot+depth*.42f;
                var lip=u*.76f;
                var drop=Vector2.up*(d.y>0 ? EclipseBorder.FoundationDepth : 16);
                Panel(vesperStone,block,-143,tint,ledge-lip,ledge+lip,ledge+lip+drop,ledge-lip+drop);
                var corner=depth.x>0 ? ledge-lip : ledge+lip;
                Panel(vesperStone,block,-143,dark,corner-depth*1.2f,corner,corner+drop,corner-depth*1.2f+drop);
                Panel(vesperStone,edge,-142,tint,ledge-lip-depth*1.2f,ledge+lip-depth*1.2f,ledge+lip,ledge-lip);
                Glow(foot,145,54,-168,new Color(.024f,.015f,.04f,.85f));
                Upright(vesperGate,Ruby,foot,58,118,-140,Color.white);
                Glow(foot-Vector2.up*98,93,92,-139,new Color(.97f,.09f,.24f,.18f));
            }
            gate.light=Glow(p,336,149,-165,Color.white);
            gate.end=used;
            for(int k=gate.first;k<gate.end;k++)
            {
                var piece=scenery[k];
                // Near endpoint renders as a whole above the far endpoint, regardless of travel direction.
                if(piece.sortingOrder>=-155) piece.sortingOrder+=d.y<0 ? 13 : -5;
                piece.sharedMaterial.SetVector("_Portal",new Vector4(0,0,gate.room+1,1));
            }
        }

        void DressCathedral()
        {
            if(District==null) return;
            surfaces[0].sharedMaterial.SetFloat("_Flagstone",1);
            foreach(var surface in surfaces) masonry.Add(surface.sharedMaterial);
            foreach(var piece in new[]{trimLayer,rimLayer,capLayer,edgeRenderer}) masonry.Add(piece.sharedMaterial);
            foreach(var span in District.bridges)
            {
                BuildPortal(span,true);
                BuildPortal(span,false);
            }
            void Attach(MeshRenderer piece,int owner)
            {
                piece.sharedMaterial.SetVector("_Portal",new Vector4(0,0,owner,1));
                architecture.Add((owner-1,piece));
            }
            PlaceRelics(Attach);
            foreach(var bay in lowerArches)
            {
                var a=bay.a+Vector2.up*65;
                var b=bay.b+Vector2.up*65;
                var down=Vector2.up*253;
                var arch=Panel(keep,Arcade,-238,new Color(.47f,.45f,.64f),a,b,b+down,a+down);
                arch.name="Lower arcade";
                Attach(arch,bay.owner);
            }
            var placed=new HashSet<int>();
            foreach(var niche in wallNiches)
            {
                var at=niche.point;
                if(placed.Contains(niche.owner) || windows.Exists(w=>w.owner==niche.owner && Vector2.Distance((w.a+w.b)*.5f,at)<235) || doors.Exists(g=>g.room==niche.owner-1 &&
                    Mathf.Abs(at.x-g.center.x)<426 && Mathf.Abs(at.y-g.center.y)<388)) continue;
                placed.Add(niche.owner);
                Attach(Glow(at,218,75,-196,new Color(.025f,.016f,.04f,.86f)),niche.owner);
                Attach(Upright(keep,Statue,at+Vector2.up*12,123,249,-153,new Color(.76f,.75f,.85f)),niche.owner);
                Attach(Glow(at-Vector2.up*124,94,89,-152,new Color(.98f,.22f,.12f,.22f)),niche.owner);
            }
            foreach(var lamp in wallLamps)
            {
                var at=lamp.point+Vector2.up*10;
                if(doors.Exists(g=>g.room==lamp.owner-1 && Mathf.Abs(at.x-g.center.x)<415 &&
                    at.y-g.center.y>-455 && at.y-g.center.y<405)) continue;
                var pillar=Upright(keep,Lantern,at,101,239,-149,Color.white);
                pillar.name="Vesper lamp";
                var dx=Vector2.right*42;
                var tail=at+new Vector2(-114,-65);
                var shadow=Panel(keep,Lantern,-197,new Color(.08f,.04f,.15f,.55f),
                    tail-dx,tail+dx,at+dx,at-dx);
                var halo=Glow(at-Vector2.up*204,152,149,-148,new Color(.42f,.56f,1,.27f));
                var id=new Vector4(0,0,lamp.owner,1);
                pillar.sharedMaterial.SetVector("_Portal",id);
                halo.sharedMaterial.SetVector("_Portal",id);
                shadow.sharedMaterial.SetVector("_Portal",id);
                lightsOnWall.Add((lamp.owner-1,pillar,halo,shadow));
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
            // Direct starts and resets must not inherit the last passage's reveal centre.
            var origin=Crossing ? threshold : District.Center(RoomIndex);
            var from=new Vector4(origin.x,origin.y,3200*(1-coverOut)-100,0);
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
            foreach(var item in architecture)
            {
                item.piece.enabled=item.owner==RoomIndex || (reveal && item.owner==destination);
                if(item.piece.enabled) Visibility(item.piece.sharedMaterial);
            }
            foreach(var glint in glimmers)
            {
                if(!glint.light.enabled) continue;
                var color=glint.tint;
                color.a*=.88f+.12f*Mathf.Sin(Time.time*1.6f+glint.phase);
                glint.light.sharedMaterial.color=color;
            }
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
                float behind=Mathf.SmoothStep(0,1,-Vector2.Dot(feet-g.center,g.normal)/55);
                var portalCut=new Vector4(feet.x,feet.y,behind,1);
                for(int i=g.first;i<g.end;i++)
                {
                    scenery[i].enabled=show;
                    if(!show) continue;
                    var mat=scenery[i].sharedMaterial;
                    Visibility(mat);
                    if(i>=g.frame && scenery[i]!=g.grate && scenery[i]!=g.shade && scenery[i]!=g.light)
                        mat.SetVector("_Cutaway",portalCut);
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
