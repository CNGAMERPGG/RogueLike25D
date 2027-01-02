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
        readonly List<(int room,Vector2 center)> doors=new();
        readonly List<Portal> gates=new();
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
            m.SetFloat("_MistFoot",0);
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
            gates.Clear();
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

        void BuildPortal(EclipseDistrict.Span b)
        {
            var start=District.Corner(b.start);
            var end=District.Corner(b.start+b.step*b.length);
            var p=(start+end)*.5f;
            var across=b.Across;
            if(District.Corner(b.start+across).x<start.x) across=-across;
            var u=District.Corner(b.start+across)-start;
            var normal=new Vector2(-u.y,u.x).normalized;
            var gate=new Portal {span=b,center=p,normal=normal};
            gates.Add(gate);
            var stone=new Rect(.506f,.505f,.081f,.489f);
            var edge=new Rect(.005f,.964f,.113f,.028f);
            var tint=new Color(.91f,.89f,.99f);
            var dark=new Color(.39f,.35f,.52f);
            var ash=new Color(.72f,.72f,.78f);
            var down=Vector2.up*EclipseBorder.FoundationDepth;
            var half=u*(EclipseDistrict.Lane*.5f);
            var depth=(end-start)*(EclipseBorder.Thickness/b.length);
            if(depth.y<0) depth=-depth;
            var face=p+depth*.5f;

            // The two approaches belong to their respective fog regions. Only
            // the single arch on the bridge centreline persists during transit.
            void Approach(int room,Vector2Int vertex,Vector2 at)
            {
                doors.Add((room,at));
                int first=used;
                var d=(p-at)*(2f/b.length);
                var mat=u*1.36f;
                var runnerEnd=at-d*(District.halls[room].role=="首领" ? 8.5f : 7.2f);
                Panel(vesperStone,stone,-199,ash,at-half,at+half,p+half,p-half);
                Panel(vesperStone,new Rect(.503f,.002f,.494f,.495f),-171,tint,
                    p-mat,p+mat,runnerEnd+mat,runnerEnd-mat);
                foreach(int sign in new[]{-1,1})
                {
                    var axis=u*sign;
                    var jamb=vertex+across*(sign*EclipseDistrict.Lane/2);
                    var socket=wallSockets[jamb];
                    var level=Vector2.up*(d.y>0 ? EclipseBorder.ParapetHeight+10 : EclipseBorder.WallHeight+6);
                    var inner=at+axis*6.15f;
                    var outer=inner+d*EclipseBorder.Thickness;
                    var root=p+axis*6.15f;
                    var flank=root+axis*EclipseBorder.Thickness;
                    var shoulder=Panel(vesperStone,edge,-169,ash,inner-level,socket.inner-level,
                        socket.outer-level,outer-level);
                    shoulder.name="Gate shoulder";
                    Panel(vesperStone,stone,-170,ash,inner-level,socket.inner-level,socket.inner,inner);
                    Panel(vesperStone,stone,-170,dark,outer-level,socket.outer-level,socket.outer+down,outer+down);
                    Panel(vesperStone,edge,-168,ash,outer-level,outer+axis*EclipseBorder.Thickness-level,
                        flank-level,root-level);
                    Panel(vesperStone,stone,-170,ash,inner-level,root-level,root+down,inner+down);
                    var side=outer+axis*EclipseBorder.Thickness;
                    Panel(vesperStone,stone,-170,dark,side-level,flank-level,flank+down,side+down);
                    var sill=District.Corner(jamb);
                    var toe=p+axis*(EclipseDistrict.Lane*.5f);
                    Panel(vesperStone,edge,-197,ash,sill,inner,root,toe);
                    Panel(vesperStone,stone,-204,dark,sill,inner,inner+down,sill+down);
                    if(d.y<0)
                        Panel(Texture2D.whiteTexture,Whole,-166,new Color(.037f,.021f,.074f,.36f),
                            sill,inner,inner-d*2,sill-d*2);
                }
                for(int k=first;k<used;k++)
                {
                    var part=scenery[k];
                    part.sharedMaterial.SetVector("_Portal",new Vector4(0,0,room+1,1));
                    architecture.Add((room,part));
                }
            }
            Approach(b.a,b.start,start);
            Approach(b.b,b.start+b.step*b.length,end);

            gate.first=used;
            var rise=Vector2.up*318;
            var surround=u*7.23f;
            Panel(vesperStone,edge,-173,ash,p-half-depth*.5f,p+half-depth*.5f,face+half,face-half);
            foreach(int sign in new[]{-1,1})
            {
                var axis=u*sign;
                var a=face+axis*3;
                var z=face+axis*7.23f;
                Panel(vesperStone,stone,-192,dark,a,z,z+down,a+down);
                Panel(vesperStone,stone,-191,dark,z-depth,z,z+down,z-depth+down);
            }
            gate.frame=used;
            ArchDepth(face,surround,rise,depth);
            var gateHeight=Vector2.up*201;
            var ironWidth=u*2.81f;
            var recess=p;
            gate.shade=Panel(Texture2D.whiteTexture,Whole,-155,new Color(.04f,.024f,.08f,1),
                recess-ironWidth-gateHeight,recess+ironWidth-gateHeight,recess+ironWidth,recess-ironWidth);
            gate.grate=Panel(vesperGate,Iron,-152,tint,recess-ironWidth-gateHeight,recess+ironWidth-gateHeight,recess+ironWidth,recess-ironWidth);
            gate.grate.name="Vesper portcullis";
            var arch=Panel(keep,Arch,-144,tint,face-surround-rise,face+surround-rise,
                face+surround,face-surround);
            arch.name="Shared gate arch";
            foreach(int sign in new[]{-1,1})
            {
                // A two-faced pier continues down into the lower arcade.
                var foot=face+sign*u*4.28f+depth*.52f;
                var ledge=foot+depth*.48f;
                var lip=u*.84f;
                var baseDepth=Vector2.up*288;
                var pier=Panel(vesperStone,stone,-205,ash,ledge-lip,ledge+lip,ledge+lip+baseDepth,ledge-lip+baseDepth);
                pier.name="Gate pier";
                var corner=depth.x>0 ? ledge-lip : ledge+lip;
                var side=Panel(vesperStone,stone,-205,dark,corner-depth,corner,corner+baseDepth,corner-depth+baseDepth);
                pier.sharedMaterial.SetFloat("_MistFoot",.52f);
                side.sharedMaterial.SetFloat("_MistFoot",.52f);
                Panel(vesperStone,stone,-143,ash,ledge-lip,ledge+lip,ledge+lip+Vector2.up*12,ledge-lip+Vector2.up*12);
                Panel(vesperStone,edge,-142,tint,ledge-lip-depth,ledge+lip-depth,ledge+lip,ledge-lip);
                foreach(float h in new[]{12f,102f})
                {
                    var band=ledge+Vector2.up*h;
                    Panel(vesperStone,edge,-204,ash,band-lip,band+lip,band+lip+Vector2.up*9,band-lip+Vector2.up*9);
                }
                Glow(foot,145,54,-168,new Color(.024f,.015f,.04f,.85f));
                Upright(vesperGate,Ruby,foot,58,118,-140,Color.white);
                Glow(foot-Vector2.up*98,93,92,-139,new Color(.97f,.09f,.24f,.18f));
            }
            gate.light=Glow(p,336,149,-165,Color.white);
            gate.end=used;
            for(int k=gate.first;k<gate.end;k++)
            {
                var piece=scenery[k];
                piece.sharedMaterial.SetVector("_Portal",new Vector4(0,0,b.a+1,1));
            }
        }

        void DressCathedral()
        {
            if(District==null) return;
            surfaces[0].sharedMaterial.SetFloat("_Flagstone",1);
            foreach(var surface in surfaces) masonry.Add(surface.sharedMaterial);
            foreach(var piece in new[]{trimLayer,rimLayer,capLayer,edgeRenderer}) masonry.Add(piece.sharedMaterial);
            foreach(var span in District.bridges) BuildPortal(span);
            void Attach(MeshRenderer piece,int owner)
            {
                piece.sharedMaterial.SetVector("_Portal",new Vector4(0,0,owner,1));
                architecture.Add((owner-1,piece));
            }
            PlaceRelics(Attach);
            var anchors=new HashSet<(int,Vector2)>();
            var rock=new Rect(.506f,.505f,.081f,.489f);
            foreach(var bay in lowerArches)
            {
                var a=bay.a+Vector2.up*65;
                var b=bay.b+Vector2.up*65;
                var down=Vector2.up*253;
                bool solid=Mathf.Abs(b.x-a.x)<4*EclipseGrid.Dx ||
                    EclipseMasonry.Variant((int)a.x,(int)a.y,District.seed,0)%5==0;
                var arch=Panel(solid ? vesperStone : keep,solid ? rock : Arcade,-238,
                    solid ? new Color(.34f,.32f,.46f) : new Color(.47f,.45f,.64f),a,b,b+down,a+down);
                arch.name=solid ? "Bridge footing" : "Lower arcade";
                Attach(arch,bay.owner);
                foreach(var anchor in new[]{a,b})
                {
                    if(!anchors.Add((bay.owner,anchor))) continue;
                    var toe=anchor+Vector2.up*389;
                    var dx=Vector2.right*31;
                    var ridge=Vector2.up*13;
                    var left=Panel(vesperStone,rock,-237,new Color(.35f,.32f,.44f),
                        anchor-dx,anchor+ridge,toe+ridge,toe-dx);
                    var right=Panel(vesperStone,rock,-237,new Color(.24f,.22f,.33f),
                        anchor+ridge,anchor+dx,toe+dx,toe+ridge);
                    left.sharedMaterial.SetFloat("_MistFoot",.44f);
                    right.sharedMaterial.SetFloat("_MistFoot",.44f);
                    Attach(left,bay.owner);
                    Attach(right,bay.owner);
                }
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
            cast.sortingOrder=-85;
            foreach(var g in gates)
            {
                bool active=g.span==passage;
                bool here=g.span.a==RoomIndex || g.span.b==RoomIndex;
                bool show=here || (reveal && (g.span.a==destination || g.span.b==destination));
                float distance=Vector2.Dot(feet-g.center,g.normal);
                bool under=active && GateOpening>.98f && distance<=0 && distance>=-78;
                if(under)
                {
                    // Between grille and arch: the open passage reveals the actor, the jamb hides it.
                    hero.sortingOrder=-146;
                    footShadow.sortingOrder=cast.sortingOrder=-147;
                }
                float behind=Mathf.SmoothStep(0,1,(-distance-(active ? GateOpening*78 : 0))/55);
                var portalCut=new Vector4(feet.x,feet.y,behind,1);
                for(int i=g.first;i<g.end;i++)
                {
                    scenery[i].enabled=show;
                    if(!show) continue;
                    var mat=scenery[i].sharedMaterial;
                    // Never dissolve the shared structure with the room being left.
                    if(active) mat.SetVector("_Rooms",Vector4.zero);
                    else
                    {
                        mat.SetVector("_Portal",new Vector4(0,0,(here ? RoomIndex : destination)+1,1));
                        Visibility(mat);
                    }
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
