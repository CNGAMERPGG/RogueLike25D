using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D.Rooms
{
    // Layout coordinates are in artwork pixels, positive Y down. The actor position is its feet.
    public sealed partial class EclipseRoom : MonoBehaviour
    {
        EclipseGrid grid;
        int seed, accents;
        string decorationId;
        string configuredAtlas;
        bool configuredJade;
        EclipseLayout.Set set;
        readonly Mesh[] shell = new Mesh[5];
        readonly MeshRenderer[] surfaces=new MeshRenderer[5];
        EclipseFlames flames;
        Color lightTint;
        EclipseAtmosphere air;
        EclipseSound sound;
        EclipseDecor decor;
        EclipseLayout layout;
        EclipseStairs stairs;
        MeshRenderer footShadow;
        EclipseLayout.Pattern? preview;
        EclipseLayout.Pattern lastPattern;
        Vector2[] posts;
        Vector2 spawn;
        // Approved Moonwell run sheet, source bounds and foot pivots.
        static readonly int[,] Frames = {
            {14,0,435,424,272,400}, {448,0,862,424,708,395},
            {888,0,1289,424,1145,395}, {1346,0,1748,424,1580,411},
            {13,460,435,865,269,837}, {448,460,855,868,704,833},
            {892,460,1292,867,1148,833}, {1344,460,1745,865,1582,845}
        };
        readonly List<Object> owned = new();
        readonly List<MeshRenderer> pillars = new();
        readonly List<MeshRenderer> lights = new();
        readonly List<MeshRenderer> bases = new();
        readonly Mesh[] poses = new Mesh[8];
        Camera view;
        Shader shader;
        MeshRenderer hero;
        MeshRenderer cast;
        MeshFilter silhouette;
        MeshFilter body;
        Texture2D sheet;
        Transform shadow;
        Vector2 feet;
        float stride, zoom = 1;
        bool left;

        public Vector2 Feet => feet;
        public Vector2 DisplayFeet => stairs.Open ? grid.Display(feet) : feet;
        public int Pose { get; private set; }
        public int PieceCount => transform.childCount;
        public bool TryingLayout { get; private set; }

        static Vector3 World(Vector2 point) => new(point.x,-point.y,0);

        Mesh Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Rect uv)
        {
            var m = new Mesh {
                vertices = new[] { World(a), World(b), World(c), World(d) },
                uv = new Vector2[] {new(uv.xMin,uv.yMax),new(uv.xMax,uv.yMax),
                                    new(uv.xMax,uv.yMin),new(uv.xMin,uv.yMin)},
                triangles = new[] {0,1,2,0,2,3}
            };
            owned.Add(m);
            return m;
        }

        Mesh Box(float x,float y,float w,float h) =>
            Quad(new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h),new Rect(0,0,1,1));

        MeshRenderer Piece(string label, Mesh mesh, Texture texture, int order)
        {
            if (!texture || !shader) throw new System.InvalidOperationException("Missing room art: " + label);
            var obj = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            if(editorPreview) obj.hideFlags=HideFlags.HideAndDontSave;
            obj.transform.SetParent(transform,false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.GetComponent<MeshRenderer>();
            var mat = new Material(shader) { mainTexture = texture };
            owned.Add(mat);
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = order;
            return renderer;
        }

        MeshRenderer Shade(Vector2 center,float w,float h,Color color,int order)
        {
            var r = Piece("Pool of light or shadow",Box(-w/2,-h/2,w,h),Texture2D.whiteTexture,order);
            r.transform.localPosition = World(center);
            r.sharedMaterial.color = color;
            r.sharedMaterial.SetFloat("_Soft", 2);
            return r;
        }

        void Surface(int index,string asset,int order)
        {
            shell[index]=new Mesh { name=asset };
            owned.Add(shell[index]);
            surfaces[index]=Piece(asset,shell[index],Texture2D.whiteTexture,order);
        }

        EclipsePixels pixels;
        readonly Mesh[] pixelPoses=new Mesh[8];
        Mesh borderRim,borderCaps,relief;
        MeshRenderer rimLayer,capLayer,medallion,trimLayer;
        static readonly int[] StandardOrders={-200,-150,-149,1000,1001};

        static void PixelMaterial(MeshRenderer r,Texture2D texture,float brightness=1)
        {
            var mat=r.sharedMaterial;
            mat.mainTexture=texture;
            mat.mainTextureScale=Vector2.one;
            mat.mainTextureOffset=Vector2.zero;
            mat.color=new Color(brightness,brightness,brightness,1);
            mat.SetVector("_AtlasAdjust",Vector4.zero);
            mat.SetFloat("_Mortar",0);
        }

        void BuildBorder(EclipsePlan shape)
        {
            if(!rimLayer)
            {
                borderRim=new Mesh {name="Wall coping"};
                borderCaps=new Mesh {name="Corner and door posts"};
                relief=new Mesh {name="Stepped cornice and buttresses"};
                owned.Add(relief);
                trimLayer=Piece(relief.name,relief,vesperStone,-181);
                owned.Add(borderRim);
                owned.Add(borderCaps);
                rimLayer=Piece(borderRim.name,borderRim,pixels.Stone,-180);
                capLayer=Piece(borderCaps.name,borderCaps,pixels.Stone,-179);
            }
            PixelMaterial(rimLayer,vesperStone,.72f);
            PixelMaterial(trimLayer,vesperStone,.83f);
            PixelMaterial(capLayer,vesperStone,.83f);
            PixelMaterial(surfaces[0],vesperStone,.92f);
            for(int i=1;i<=4;i++) PixelMaterial(surfaces[i],vesperStone,i%2==1 ? .78f : .68f);
            rimLayer.enabled=trimLayer.enabled=capLayer.enabled=true;
            // Adjacent floors overlap the projected walls during traversal. Keep faces and trim together.
            for(int i=1;i<=4;i++) surfaces[i].sortingOrder=-195+i;
            var border=new EclipseBorder(shape);
            border.Build(grid,shell,borderRim,borderCaps,relief);
            wallSockets=border.Sockets;
            windows=border.Windows;
            wallLamps=border.Lamps;
            lowerArches=border.Arcades;
            wallNiches=border.Niches;
        }

        void Resize(EclipseLayout data,EclipseSkin skin)
        {
            var next=data.Grid;
            bool resize=plan!=null || grid.Columns!=next.Columns || grid.Rows!=next.Rows;
            if(rimLayer) rimLayer.enabled=trimLayer.enabled=capLayer.enabled=false;
            for(int i=1;i<surfaces.Length;i++) surfaces[i].sortingOrder=StandardOrders[i];
            if(edgeRenderer) edgeRenderer.enabled=data.Custom;
            if(data.Custom)
            {
                if(!edgeRenderer)
                {
                    edges=new Mesh();
                    owned.Add(edges);
                    edgeRenderer=Piece("Foundation",edges,pixels.Stone,-210);
                }
                PixelMaterial(edgeRenderer,vesperStone,.53f);
                grid=next;
                seed=data.pavingSeed;
                accents=data.accents;
                EclipseMasonry.Floor(shell[0],grid,seed,accents,data.plan,edges);
                BuildBorder(data.plan);
                stairs.Configure(grid,false,skin);
                return;
            }
            if (resize || seed!=data.pavingSeed || accents!=data.accents)
            {
                seed=data.pavingSeed;
                accents=data.accents;
                EclipseMasonry.Floor(shell[0],next,seed,accents);
            }
            if (!resize && data.stairs==stairs.Open)
            {
                if(decorationId!=data.DecorationId) stairs.Configure(grid,data.stairs,skin);
                return;
            }
            grid=next;
            var n=grid.North;
            var e=grid.East;
            EclipseMasonry.Wall(shell[1],grid.Rows,-e+new Vector2(-20,8),n+new Vector2(32,0),.018f,.986f,.95f,.63f,417);
            EclipseMasonry.Wall(shell[2],grid.Columns,n-new Vector2(30,0),e+new Vector2(20,0),.03f,.973f,.74f,.95f,418);
            EclipseMasonry.Wall(shell[3],grid.Columns,-e,-n+new Vector2(18,0),.034f,.948f,.175f,.635f,615);
            EclipseMasonry.Wall(shell[4],grid.Rows,e,-n-new Vector2(18,0),.034f,.948f,.175f,.635f,615,data.stairs);
            stairs.Configure(grid,data.stairs,skin);
            feet=grid.Clamp(feet,EclipseLayout.Inset);
        }

        bool editorPreview;

        void Awake()
        {
            if(editorPreview) return;
            Initialize(Camera.main,false);
            if(!StartJourney(MoonForge.Routes.Playable().Generate(FirstRun())))
                throw new System.InvalidOperationException("月蚀圣堂起点无效");
        }

#if UNITY_EDITOR
        public void InitializePreview(Camera camera)
        {
            if(view || !camera || camera.gameObject.scene!=gameObject.scene ||
                !UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(gameObject.scene))
                throw new System.InvalidOperationException("编辑预览需要独立预览场景");
            enabled=false;
            Initialize(camera,true);
        }
#endif
        void Initialize(Camera camera,bool previewOnly)
        {
            editorPreview=previewOnly;
            view=camera;
            shader = Resources.Load<Shader>("EclipseRoom/Layer");
            pixels=new EclipsePixels(owned);
            LoadCathedral();
            Surface(0,"floor",-200);
            Surface(1,"gate",-150);
            Surface(2,"moon",-149);
            Surface(3,"rail",1000);
            Surface(4,"rail",1001);
            stairs=new EclipseStairs(Piece,Box(-63,-120,126,129),pixels.Stone,pixels.Post,owned);
            decor=new EclipseDecor(Piece,owned);
            air=new EclipseAtmosphere(transform,owned);
            if(!editorPreview) sound=new EclipseSound(gameObject,owned);
            flames=new EclipseFlames(Piece,Box(-.5f,-.5f,1,1));
            layout=Resources.Load<EclipseLayout>("EclipseRoom/Layout");
            for (int i=0;i<8;i++)
            {
                pixelPoses[i]=Box(-48,-114,96,120);
                float u0=i/8f,u2=(i+1)/8f;
                pixelPoses[i].uv=new Vector2[]{new(u0,1),new(u2,1),new(u2,0),new(u0,0)};
            }
            hero = Piece("Moonwell runner",pixelPoses[0],pixels.Runner,0);
            cast=Piece("Moonwell cast",pixelPoses[0],pixels.Runner,-85);
            silhouette=cast.GetComponent<MeshFilter>();
            body = hero.GetComponent<MeshFilter>();
            footShadow=Shade(default,118,38,new Color(.07f,.03f,.12f,.88f),-10);
            shadow=footShadow.transform;
            medallion=Piece("Eclipse inlay",Box(-240,-100,480,200),pixels.Medallion,-191);
            medallion.enabled=false;
        }

        void LoadLegacyRunner()
        {
            if(sheet) return;
            sheet=Resources.Load<Texture2D>("Moonwell/run");
            for(int i=0;i<8;i++)
            {
                float x=Frames[i,0],y=Frames[i,1],right=Frames[i,2],bottom=Frames[i,3];
                const float scale=.405f;
                poses[i]=Box((x-Frames[i,4])*scale,(y-Frames[i,5])*scale,(right-x)*scale,(bottom-y)*scale);
                float u=x/sheet.width,v=1-y/sheet.height,u1=right/sheet.width,v1=1-bottom/sheet.height;
                poses[i].uv=new Vector2[]{new(u,v),new(u1,v),new(u1,v1),new(u,v1)};
            }
        }

        public void ResetRunner()
        {
            CancelPassage();
            feet=spawn;
            District?.Reset(RoomIndex,HasKey);
            RestartEncounter();
            zoom=1;
            stride=0;
            air.ClearTrails();
            sound?.ResetStep();
            decor.ResetLeaves();
            Advance(Vector2.zero,0,0);
        }

        public bool ApplyLayout(EclipseLayout source=null)
        {
            if (!source) source=layout;
            return source && ApplyPattern(source,source.pattern);
        }

        bool ApplyPattern(EclipseLayout source,EclipseLayout.Pattern choice,EclipseDistrict generated=null)
        {
            if(generated==null && !source.Validate(choice,out _)) return false;
            District=generated;
            ClearScenery();
            medallion.enabled=false;
            Journey=null;
            HasKey=false;
            lastPattern=source.pattern;
            var skin=new EclipseSkin(source);
            if(!source.Custom)
            {
                LoadLegacyRunner();
                for(int i=0;i<surfaces.Length;i++) skin.Theme.BindSurface(surfaces[i],i);
            }
            lightTint=skin.Theme.Light;
            Resize(source,skin);
            decorationId=source.DecorationId;
            configuredAtlas=source.atlas;
            configuredJade=source.jade;
            set=source.set;
            decor.Configure(source,skin,source.Positions(choice),pixels);
            air.Configure(source);
            sound?.Configure(source.SoundLevels);
            spawn=source.spawn;
            posts=(Vector2[])source.Positions(choice).Clone();
            while (pillars.Count<posts.Length)
            {
                bases.Add(Shade(default,150,52,new Color(.08f,.04f,.15f,.8f),-105));
                lights.Add(Shade(default,266,128,Color.white,-110));
                pillars.Add(Piece("Moon pedestal",Box(-87,-166,174,178),pixels.Post,10));
            }
            for (int i=0;i<pillars.Count;i++)
            {
                bool active=i<posts.Length;
                pillars[i].enabled=bases[i].enabled=lights[i].enabled=active;
                if (!active) continue;
                if(source.Custom)
                {
                    BindFurniture(pillars[i],i,source);
                }
                else
                {
                    pillars[i].transform.localScale=Vector3.one;
                    skin.Bind(pillars[i],"pillar",0,set==EclipseLayout.Set.Default ? -1 : ((int)set-1)*4+i%4);
                }
                pillars[i].transform.localPosition=bases[i].transform.localPosition=
                    lights[i].transform.localPosition=World(posts[i]);
                if (Vector2.Distance(feet,posts[i])<EclipseLayout.Clearance) feet=spawn;
            }
            ConfigureEncounter(source);
            if(source.Custom) DressCathedral();
            flames.Configure(skin.Theme,pillars,stairs.Lanterns,!source.Custom && set==EclipseLayout.Set.Default);
            flames.Tick(0,air.Settings.y);
            return true;
        }

        // All runtime modules copy the values they use. The editor can release the
        // temporary input immediately and keep the saved asset untouched.
        public bool TryLayout(EclipseLayout candidate,int seat=0)
        {
            if(!candidate || candidate.teammates==null || seat<0 || seat>=candidate.PlayerCount || !ApplyLayout(candidate)) return false;
            spawn=candidate.StartAt(seat);
            preview=null;
            TryingLayout=true;
            ResetRunner();
            return true;
        }

        public bool Preview(EclipseLayout.Pattern? pattern)
        {
            if (!layout) return false;
            if (!ApplyPattern(layout,pattern ?? layout.pattern))
            {
                Debug.LogWarning("预览与当前出生点或尺寸冲突，已保留当前房间");
                return false;
            }
            preview=pattern;
            TryingLayout=false;
            ResetRunner();
            return true;
        }

        void Update()
        {
#if UNITY_EDITOR
            if(layout && layout.pattern!=lastPattern) preview=null;
            if (!TryingLayout && layout && (layout.pattern!=lastPattern || layout.spawn!=spawn || stairs.Open!=(!layout.Custom && layout.stairs) ||
                layout.Custom!=(plan!=null) || grid.Columns!=layout.Grid.Columns || grid.Rows!=layout.Grid.Rows ||
                seed!=layout.pavingSeed || accents!=layout.accents || configuredAtlas!=layout.atlas || configuredJade!=layout.jade ||
                set!=layout.set || air.Settings!=layout.Environment ||
                sound.Levels!=layout.SoundLevels || decor.Changed(layout) ||
                !System.MemoryExtensions.SequenceEqual<Vector2>(layout.Positions(preview ?? layout.pattern),posts)))
                ApplyPattern(layout,preview ?? layout.pattern);
#endif
            var k=Keyboard.current;
            var dir=Vector2.zero;
            if (k!=null)
            {
                if (k.digit1Key.wasPressedThisFrame) StartJourney(MoonForge.Routes.Playable().Generate(FirstRun()));
                if (plan==null && k.digit2Key.wasPressedThisFrame) Preview(EclipseLayout.Pattern.Open);
                if (plan==null && k.digit3Key.wasPressedThisFrame) Preview(EclipseLayout.Pattern.Aisle);
                if (plan==null && k.digit4Key.wasPressedThisFrame) Preview(EclipseLayout.Pattern.Ring);
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) dir.x--;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) dir.x++;
                if (k.wKey.isPressed || k.upArrowKey.isPressed) dir.y--;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) dir.y++;
                if(k.eKey.wasPressedThisFrame) TryExit();
                if(k.spaceKey.wasPressedThisFrame) Fire(dir==Vector2.zero ? aim : dir);
                if (k.rKey.wasPressedThisFrame) ResetRunner();
            }
            float scroll=Mouse.current?.scroll.y.ReadValue() ?? 0;
            if (scroll!=0) zoom=Mathf.Clamp(zoom-Mathf.Sign(scroll)*.08f,.74f,1.55f);
            Advance(dir.normalized,Mathf.Min(Time.deltaTime,.08f)*(k!=null && k.leftShiftKey.isPressed ? 490 : 300));
        }

        public void Advance(Vector2 direction, float travel) => Advance(direction,travel,Time.deltaTime);

        public void Advance(Vector2 direction, float travel,float seconds)
        {
            if(District!=null) Guide(ref direction,ref travel,seconds);
            if(ExitId!=null) travel=0;
            if(direction!=Vector2.zero) aim=direction.normalized;
            var old=feet;
            // Substeps also cover fast movement at low frame rates.
            int count=Mathf.Max(1,Mathf.CeilToInt(travel/8));
            for(int j=0;j<count;j++)
            {
                var previous=feet;
                feet += direction*(travel/count);
                if(plan!=null)
                {
                    if(District!=null && !Crossing)
                    {
                        var candidate=feet;
                        feet=previous;
                        if(BeginPassage(previous,candidate)) break;
                        if(plan.Owner(plan.Cell(candidate))!=RoomIndex+1) continue;
                        feet=candidate;
                    }
                    feet=Slide(previous,feet);
                    Touch();
                    continue;
                }
                feet=grid.Move(previous,feet,stairs.Open);
                foreach(var p in posts)
                {
                    var delta=feet-p;
                    if (delta.sqrMagnitude < EclipseLayout.Clearance*EclipseLayout.Clearance)
                    {
                        var edge=p+delta.normalized*EclipseLayout.Clearance;
                        feet=grid.Inside(edge,EclipseLayout.Inset) ? edge : previous;
                    }
                }
            }
            FinishPassage();
            TickEncounter(seconds);
            float moved=(feet-old).magnitude;
            if (direction.x!=0) left=direction.x<0;
            Vector2 visible=DisplayFeet;
            // Two contacts per eight-frame cycle, on frames 2 and 6.
            const float frameLength=24, interval=4*frameLength;
            int before=(int)((stride+interval*.5f)/interval);
            stride+=moved;
            int after=(int)((stride+interval*.5f)/interval);
            int foot=before==after ? -1 : 1-after%2;
            stride%=2*interval;
            bool carpet=District!=null ? plan.rails.Contains(plan.Cell(feet)) : decor.OnCarpet(feet);
            air.Tick(visible,carpet ? -1 : foot);
            decor.Animate(Time.time);
            decor.Disturb(feet,feet-old,seconds);
            sound?.Tick(feet,grid,foot,carpet);
            Pose=moved>.01f ? (int)(stride/frameLength)%8 : 0;
            body.sharedMesh=plan==null ? poses[Pose] : pixelPoses[Pose];
            var sprite=plan==null ? sheet : pixels.Runner;
            if(hero.sharedMaterial.mainTexture!=sprite)
                hero.sharedMaterial.mainTexture=cast.sharedMaterial.mainTexture=sprite;
            hero.transform.localScale=new Vector3(left ? -1 : 1,1,1);
            hero.transform.localPosition=shadow.localPosition=World(visible);
            stairs.UpdateDepth(grid,feet,hero,footShadow,air.Settings.y);
            // Foreshortened moonlight, bent away from nearby crystals. Fade before
            // the edge so the flat silhouette never bridges a vertical drop.
            Vector2 ray=new(-.24f,-.25f);
            for(int i=0;i<posts.Length;i++)
            {
                var delta=posts[i]-feet;
                float weight=Mathf.Clamp01(1-delta.magnitude/350);
                ray+=new Vector2(-delta.x,delta.y*.5f).normalized*(weight*.74f);
                pillars[i].sortingOrder=delta.y>0 ? 10 : -20;
                pillars[i].sharedMaterial.color = new Color(.96f,.94f,1,
                    delta.y>0 && delta.y<158 && Mathf.Abs(delta.x)<83 ? .38f : 1);
                lights[i].sharedMaterial.color=new Color(lightTint.r,lightTint.g,lightTint.b,air.Brightness(delta,i));
            }
            flames.Tick(seconds,air.Settings.y);
            AnimateScenery(seconds);
            float clearance=Mathf.Min(-grid.Progress(feet),grid.Rows*.5f-Mathf.Abs(grid.Side(feet)));
            clearance=Mathf.Min(clearance,grid.Progress(feet)+grid.Columns)*2*EclipseGrid.Dy;
            float opacity=air.Settings.y*.53f*Mathf.InverseLerp(66,158,clearance);
            cast.enabled=opacity>.001f;
            if(cast.enabled)
            {
                silhouette.sharedMesh=body.sharedMesh;
                cast.transform.localPosition=hero.transform.localPosition;
                cast.transform.localScale=hero.transform.localScale;
                cast.sharedMaterial.SetVector("_Cast",new Vector4(left ? -ray.x : ray.x,ray.y,1,0));
                cast.sharedMaterial.color=new Color(.038f,.019f,.083f,opacity);
            }
            if(plan!=null)
            {
                view.orthographicSize=District==null ? plan.镜头半高*zoom : Mathf.Min(410f,740f/Mathf.Max(1,view.aspect))*zoom;
                view.transform.position=plan.固定镜头 ? new Vector3(0,0,-10) : new Vector3(visible.x,45-visible.y,-10);
                return;
            }
            view.orthographicSize=470*zoom;
            view.transform.position=new Vector3(visible.x*.62f,70-visible.y*.65f,-10);
        }

        void OnDestroy()
        {
            foreach(var item in owned) if(item)
            {
                if(editorPreview) DestroyImmediate(item);
                else Destroy(item);
            }
            owned.Clear();
        }
    }
}
