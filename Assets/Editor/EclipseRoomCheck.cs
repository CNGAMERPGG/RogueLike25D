using System;
using System.IO;
using System.Linq;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RogueLike25D.Editor
{
    public static partial class EclipseRoomCheck
    {
        const string Scene = "Assets/Scenes/EclipseRoom.unity";
        const string Key = "EclipseRoom.PlayCheck";

        [MenuItem("MoonForge/Build Sanctuary Preview")]
        public static void Build()
        {
            var report = BuildPipeline.BuildPlayer(new[] { Scene },
                "Build/EclipseRoom/EclipseRoom.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception(report.summary.result.ToString());
            Debug.Log("ECLIPSE BUILD OK " + report.summary.totalSize);
        }

        // Only run in a separate batch project with graphics enabled, without -quit.
        public static void Run()
        {
            if (!Application.isBatchMode) throw new Exception("Batch editor required");
            EditorSceneManager.OpenScene(Scene);
            SessionState.SetBool(Key,true);
            Resume(); // The project normally enters Play without a domain reload.
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Resume()
        {
            if (Application.isBatchMode && SessionState.GetBool(Key,false))
                EditorApplication.update += Verify;
        }

        static void Require(bool ok,string reason)
        {
            if (!ok) throw new Exception(reason);
        }

        static void Verify()
        {
            if (!EditorApplication.isPlaying || Time.frameCount<8) return;
            EditorApplication.update -= Verify;
            SessionState.SetBool(Key,false);
            try
            {
                var room = UnityEngine.Object.FindAnyObjectByType<EclipseRoom>();
                Require(room && room.PieceCount >= 9,"Missing pieces");
                var camera = Camera.main;
                Require(room.Journey!=null && room.RoomIndex==0 && room.Journey.房间[0].出口.Length==4,"Pixel cold start");
                CheckPixelArt(room);
                Require(room.Preview(null),"Legacy layout for compatibility checks");
                if(SessionState.GetBool(WorkspaceKey,false))
                {
                    SessionState.SetBool(WorkspaceKey,false);
                    if(SessionState.GetBool(AtlasKey,false))
                    {
                        SessionState.SetBool(AtlasKey,false);
                        CheckAtlas(room,camera);
                    }
                    CheckWorkspace(room);
                    CheckLayoutFile(room,camera);
                    EditorApplication.Exit(0);
                    return;
                }
                Capture(camera,"EclipseView");
                CheckLayoutFile(room,camera);
                CheckPatterns(room);
                var layout=ScriptableObject.CreateInstance<EclipseLayout>();
                Require(room.ApplyLayout(layout),"Reference layout");
                room.ResetRunner();
                var post=room.transform.Find("Moon pedestal").GetComponent<MeshRenderer>();
                var veil=room.transform.Find("Moonlight and dust").GetComponent<MeshRenderer>().sharedMaterial;
                Require(!ShaderUtil.ShaderHasError(veil.shader),"Atmosphere shader");
                var pixels=Capture(camera);
                int lit=0, pink=0;
                foreach (var pixel in pixels)
                {
                    if (pixel.g>50) lit++;
                    if (pixel.r>240 && pixel.b>240 && pixel.g<10) pink++;
                }
                Debug.Log($"ECLIPSE FRAME lit={lit} pink={pink}");
                Require(lit>250000 && pink<1000,"Blank or shader error");
                CheckDecor(room,camera,layout,pixels);
                CheckLeaves(room,camera,layout);
                CheckFootfalls(room,veil,layout);
                var sources=room.GetComponents<AudioSource>();
                var wind=sources.Single(s=>s.loop);
                var samples=new float[wind.clip.samples];
                Require(wind.clip.GetData(samples,0) && samples.Any(s=>Math.Abs(s)>.03f) &&
                    samples.All(s=>Math.Abs(s)<1) && Math.Abs(samples[0]-samples[samples.Length-1])<.25f,"Wind loop");
                var centerVolume=wind.volume;
                room.Advance(Vector2.right,850);
                Require(wind.volume>centerVolume,"Wind increases near the edge");
                layout.windVolume=layout.stepVolume=0;
                Require(room.ApplyLayout(layout) && sources.All(s=>!s.isPlaying),"Local audio mute");
                Debug.Log("ECLIPSE AUDIO OK wind loop, edge response and independent mute");
                room.ResetRunner();
                CheckEffects(room,camera);
                room.ApplyLayout(layout);
                room.ResetRunner();
                room.Advance(Vector2.right,90);
                Require(room.Feet.x>89 && room.Pose!=0 && camera.transform.position.x>40,"Movement");
                // Approach the centre line. A grazing approach is allowed to slide past.
                // In layout coordinates positive Y points towards the foreground.
                room.Advance(new Vector2(0,1),46);
                room.Advance(Vector2.right,640);
                Require(Mathf.Abs(room.Feet.x-695)<.5f,"Post collision: " + room.Feet);
                room.Advance(Vector2.left, room.Feet.x);
                room.Advance(new Vector2(0,-1),106);
                room.Advance(Vector2.left,760);
                Require(post.sharedMaterial.color.a < .5f,"Occlusion");
                room.Advance(Vector2.right,760);
                room.Advance(new Vector2(0,-1),1800);
                Require(room.Feet.y>=-385 && room.Feet.y< -380,"Wall collision");
                Require(post.sharedMaterial.color.a>.9f,"Occlusion reset");
                room.Advance(new Vector2(0,1),1800);
                Require(room.Feet.y<=385 && room.Feet.y>380,"Railing collision");
                layout.spawn=new Vector2(100,0);
                layout.posts=new[]{new Vector2(0,350)};
                Require(room.ApplyLayout(layout) && room.Feet==layout.spawn,"Move player out of new obstacle");
                layout.posts[0]=new Vector2(300,0);
                Require(room.ApplyLayout(layout) && post.transform.localPosition.x==300,"Move pedestal");
                int effects=0;
                foreach(Transform t in room.transform)
                    if(t.localPosition.x==300 && t.GetComponent<MeshRenderer>().enabled) effects++;
                Require(effects==3,"Pedestal, light and shadow must move together");
                layout.posts[0]=layout.spawn;
                Require(!room.ApplyLayout(layout),"Reject blocked spawn");
                room.Advance(Vector2.right,280);
                Require(Mathf.Abs(room.Feet.x-240)<.5f,"Preserve previous collision");
                room.Advance(Vector2.left,100);
                room.Advance(new Vector2(0,-1),80);
                room.Advance(Vector2.right,160);
                Require(post.sharedMaterial.color.a<.5f,"Moved pedestal occlusion");
                layout.posts=Array.Empty<Vector2>();
                Require(room.ApplyLayout(layout) && !post.enabled,"Disable pedestal");
                room.Advance(new Vector2(0,1),80);
                Require(Mathf.Abs(room.Feet.y)<.5f,"Remove collision");
                CheckMasonry(room,layout,veil);
                CheckStairs(room,layout,camera,veil);
                CheckMilestone(room,camera);
                UnityEngine.Object.Destroy(layout);
                Debug.Log("ECLIPSE LAYOUT OK move shadow light collision occlusion spawn reject disable");
                Debug.Log("ECLIPSE PLAY OK movement camera pose pillar fade walls");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static Color32[] Capture(Camera camera,string name=null)
        {
            var rt=RenderTexture.GetTemporary(1672,940,24);
            var previous=RenderTexture.active;
            var target=camera.targetTexture;
            var shot=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=rt;
                camera.Render();
                RenderTexture.active=rt;
                shot.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                shot.Apply();
                if(name!=null)
                {
                    Directory.CreateDirectory("Build");
                    File.WriteAllBytes("Build/"+name+".png",shot.EncodeToPNG());
                }
                return shot.GetPixels32();
            }
            finally
            {
                RenderTexture.active=previous;
                camera.targetTexture=target;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(shot);
            }
        }

        static void CheckLayoutFile(EclipseRoom room,Camera camera)
        {
            var original=ScriptableObject.CreateInstance<EclipseLayout>();
            var copy=ScriptableObject.CreateInstance<EclipseLayout>();
            original.columns=EclipseLayout.Span.Large;
            original.pattern=EclipseLayout.Pattern.Aisle;
            original.spawn=new Vector2(12.25f,-3);
            original.mist=.7f;
            original.posts[0]=new Vector2(-420,62);
            original.banners=false;
            original.stairs=false;
            original.disturbLeaves=false;
            original.jade=true;
            original.set=EclipseLayout.Set.Corners;
            string json=EclipseLayoutFile.Export(original);
            EclipseLayoutFile.Import(json,copy);
            Require(json==EclipseLayoutFile.Export(copy) && !copy.stairs && !copy.disturbLeaves &&
                copy.jade && copy.set==original.set && original.mist==copy.mist &&
                original.spawn==copy.spawn && json.Contains("\"云雾\": 0.7,"),"JSON round trip");
            var changed=JsonUtility.FromJson<EclipseLayoutFile>(json);
            changed.版本=8;
            var unknown=JsonUtility.ToJson(changed);
            changed.版本=1;
            changed.云雾=5;
            foreach(string broken in new[]{ "{}",unknown,JsonUtility.ToJson(changed),json.Substring(0,30) })
            {
                bool rejected=false;
                try { EclipseLayoutFile.Import(broken,copy); }
                catch(Exception) { rejected=true; }
                Require(rejected && json==EclipseLayoutFile.Export(copy),"Invalid JSON must preserve layout: "+broken);
            }
            File.WriteAllText("Build/EclipseLayout.json",json);
            var saved=Resources.Load<EclipseLayout>("EclipseRoom/Layout");
            string snapshot=JsonUtility.ToJson(saved);
            var floor=room.transform.Find("floor").GetComponent<MeshFilter>().sharedMesh;
            var stone=floor.uv;
            var originalFeet=room.Feet;
            foreach(string name in new[]{"01-QuietNave","02-Moonwalk","03-RitualRing"})
            {
                var path=Path.Combine(Application.dataPath,"../Design/MapEditor/Rooms",name+".json");
                string data=File.ReadAllText(path);
                EclipseLayoutFile.Import(data,copy);
                Require(!copy.jade && copy.set==EclipseLayout.Set.Default && copy.disturbLeaves && copy.stairs &&
                    copy.Validate(out _) && copy.Validate(EclipseLayout.Pattern.Manual,out _),name);
                EclipseLayoutFile.Import(data,saved,room);
                Require(room.TryingLayout && room.Feet==copy.spawn &&
                    floor.vertexCount==4*copy.Grid.Columns*copy.Grid.Rows,"Preview data "+name);
                Require(Capture(camera,name).Count(c=>c.g>50)>200000,"Preview render "+name);
                Require(JsonUtility.ToJson(saved)==snapshot,"Preview modified layout asset");
            }
            Require(room.Preview(null) && !room.TryingLayout && room.Feet==originalFeet &&
                stone.SequenceEqual(floor.uv),"Exit preview");
            Debug.Log("ECLIPSE PREVIEW OK camera, floor, spawn, source unchanged and restored");
            UnityEngine.Object.Destroy(original);
            UnityEngine.Object.Destroy(copy);
            Debug.Log("ECLIPSE JSON OK roundtrip, 4 invalid inputs, 3 templates");
        }

        static void CheckPatterns(EclipseRoom room)
        {
            var source=Resources.Load<EclipseLayout>("EclipseRoom/Layout");
            string before=JsonUtility.ToJson(source);
            int ActivePosts() => room.GetComponentsInChildren<MeshRenderer>()
                .Count(r=>r.enabled && r.name=="Moon pedestal");
            foreach(var pattern in new[]{EclipseLayout.Pattern.Open,EclipseLayout.Pattern.Aisle,EclipseLayout.Pattern.Ring})
            {
                if(!source.Validate(pattern,out _)) continue;
                Require(room.Preview(pattern) && ActivePosts()==source.Positions(pattern).Length,"Preview "+pattern);
            }
            Require(room.Preview(null) && ActivePosts()==source.Positions(source.pattern).Length &&
                JsonUtility.ToJson(source)==before,"Manual layout changed");
            var sample=ScriptableObject.CreateInstance<EclipseLayout>();
            var original=sample.posts.ToArray();
            int cases=0;
            foreach(EclipseLayout.Span cols in Enum.GetValues(typeof(EclipseLayout.Span)))
            foreach(EclipseLayout.Span rows in Enum.GetValues(typeof(EclipseLayout.Span)))
            foreach(var pattern in new[]{EclipseLayout.Pattern.Open,EclipseLayout.Pattern.Aisle,EclipseLayout.Pattern.Ring})
            {
                sample.columns=cols;
                sample.rows=rows;
                sample.pattern=pattern;
                Require(room.ApplyLayout(sample),"Pattern rejected: "+pattern);
                room.ResetRunner();
                var count=pattern==EclipseLayout.Pattern.Ring ? 8 : pattern==EclipseLayout.Pattern.Open ? 0 : 6;
                Require(ActivePosts()==count,"Stale posts");
                var first=sample.Positions(pattern).FirstOrDefault();
                room.Advance(count==0 ? Vector2.right : first.normalized,count==0 ? 200 : first.magnitude);
                Require(count==0 ? room.Feet.x>199 : Mathf.Abs(Vector2.Distance(room.Feet,first)-60)<.1f,
                    "Incorrect pattern collision "+pattern);
                room.ResetRunner();
                var g=sample.Grid;
                room.Advance(g.Threshold.normalized,1500);
                Require(Mathf.Abs(g.Progress(room.Feet)-5.25f)<.01f,"Blocked approach "+pattern);
                room.Advance(-g.Threshold.normalized,room.Feet.magnitude);
                Require(room.Feet.magnitude<.1f,"Blocked return "+pattern);
                cases++;
            }
            Require(original.SequenceEqual(sample.posts),"Authored positions changed");
            UnityEngine.Object.Destroy(sample);
            Debug.Log($"ECLIPSE PATTERNS OK cases={cases} preview restore collision count");
        }

        static void CheckDecor(EclipseRoom room,Camera camera,EclipseLayout layout,Color32[] original)
        {
            Mesh MeshOf(string name) => room.transform.Find(name).GetComponent<MeshFilter>().sharedMesh;
            var floor=MeshOf("floor").uv;
            var litter=MeshOf("Debris").vertices;
            var cloth=MeshOf("Pennant").vertices;
            var start=room.Feet;
            foreach(string name in new[]{"Runner","Pennant","Debris"})
            {
                var renderer=room.transform.Find(name).GetComponent<MeshRenderer>();
                Require(renderer.enabled && renderer.sharedMaterial.mainTexture!=null,"Missing "+name);
                renderer.enabled=false;
                var hidden=Capture(camera);
                renderer.enabled=true;
                int changed=0;
                for(int i=0;i<hidden.Length;i++)
                    if(Math.Abs(hidden[i].r-original[i].r)+Math.Abs(hidden[i].b-original[i].b)>8) changed++;
                Debug.Log($"ECLIPSE DECOR {name} visiblePixels={changed}");
                Require(changed>30,"Decoration not rendered: "+name);
            }
            var sample=UnityEngine.Object.Instantiate(layout);
            sample.breeze=0;
            sample.decorSeed++;
            Require(room.ApplyLayout(sample),"Change decoration");
            var still=MeshOf("Pennant").vertices;
            Require(still[0]==cloth[0] && !cloth.SequenceEqual(still),"Fixed mount and moving cloth");
            Require(!MeshOf("Debris").vertices.SequenceEqual(litter) && floor.SequenceEqual(MeshOf("floor").uv) &&
                start==room.Feet,"Independent decoration seed");
            sample.litter=0;
            sample.banners=sample.carpet=false;
            Require(room.ApplyLayout(sample) && MeshOf("Debris").vertexCount==0 &&
                !room.transform.Find("Runner").GetComponent<MeshRenderer>().enabled &&
                !room.transform.Find("Pennant").GetComponent<MeshRenderer>().enabled,"Disable decorations");
            Require(room.ApplyLayout(layout) && MeshOf("Debris").vertices.SequenceEqual(litter),"Restore decoration");
            UnityEngine.Object.Destroy(sample);
        }

        static void CheckLeaves(EclipseRoom room,Camera camera,EclipseLayout original)
        {
            var layout=UnityEngine.Object.Instantiate(original);
            layout.litter=100;
            layout.pattern=EclipseLayout.Pattern.Open;
            layout.spawn=Vector2.zero;
            Require(room.ApplyLayout(layout),"Leaf layout");
            room.ResetRunner();
            Mesh MeshOf(string name)=>room.transform.Find(name).GetComponent<MeshFilter>().sharedMesh;
            var mesh=MeshOf("Loose leaves");
            var rest=mesh.vertices;
            var debris=MeshOf("Debris").vertices;
            Require(rest.Length==debris.Length*6 && rest.Length>0,"Leaf count");
            Vector2 center=(debris[8]+debris[10])*.5f;
            var target=layout.Grid.Clamp(new Vector2(center.x,-center.y),EclipseLayout.Inset+2);
            room.Advance(target.normalized,target.magnitude,.016f);
            room.Advance(Vector2.zero,0,.26f);
            var position=room.Feet;
            var flying=mesh.vertices;
            Require(flying.Zip(rest,(a,b)=>a.y-b.y).Max()>25 &&
                debris.SequenceEqual(MeshOf("Debris").vertices),"Leaves rise without moving rubble");
            var raised=Capture(camera,"EclipseLeaves");
            room.Advance(Vector2.zero,0,1);
            var settled=Capture(camera);
            int changed=raised.Zip(settled,(a,b)=>Math.Abs(a.r-b.r)>5).Count(v=>v);
            Require(changed>10 && rest.SequenceEqual(mesh.vertices),"Leaf landing and pixel change "+changed);
            room.ResetRunner();
            room.Advance(target.normalized,target.magnitude,.25f);
            Require(!rest.SequenceEqual(mesh.vertices),"Leaf retrigger");
            layout.disturbLeaves=false;
            Require(room.ApplyLayout(layout) && rest.SequenceEqual(mesh.vertices),"Freeze mid flight");
            room.ResetRunner();
            room.Advance(target.normalized,target.magnitude,.25f);
            Require(room.Feet==position && rest.SequenceEqual(mesh.vertices),"Fixed leaves and identical travel");
            layout.litter=0;
            Require(room.ApplyLayout(layout) && mesh.vertexCount==0,"Remove loose leaves");
            Require(room.ApplyLayout(original),"Restore leaves");
            room.ResetRunner();
            UnityEngine.Object.Destroy(layout);
            Debug.Log($"ECLIPSE LEAVES OK count={rest.Length/8} changed={changed}");
        }

        static void CheckFootfalls(EclipseRoom room,Material veil,EclipseLayout original)
        {
            var layout=ScriptableObject.CreateInstance<EclipseLayout>();
            layout.pattern=EclipseLayout.Pattern.Open;
            layout.carpet=layout.stairs=true;
            layout.footsteps=layout.stepVolume=1;
            var g=layout.Grid;
            var down=g.Threshold.normalized;
            var boots=room.GetComponents<AudioSource>().Single(s=>!s.loop);
            int Marks()=>veil.GetVectorArray("_Trails").Count(v=>v.z>=0);
            double Energy(Vector2 spawn,string surface)
            {
                layout.spawn=spawn;
                Require(room.ApplyLayout(layout),"Step layout");
                room.ResetRunner();
                room.Advance(down,47);
                Require(!boots.clip && Marks()==0,"Early step or stale trails");
                // Start inside the safe spawn boundary and cross the threshold on the third beat.
                if(surface=="Stair")
                {
                    room.Advance(down,1.1f);
                    room.Advance(down,96);
                    room.Advance(down,96);
                }
                else room.Advance(down,1.1f);
                Require(room.Pose==2 && boots.clip && boots.clip.name==surface+" step 0" &&
                    Marks()==(surface=="Carpet" ? 0 : surface=="Stair" ? 3 : 1),"Contact "+surface);
                var samples=new float[boots.clip.samples];
                Require(boots.clip.GetData(samples,0) && samples.All(s=>Math.Abs(s)<1),"Step samples "+surface);
                return samples.Average(s=>s*s);
            }
            var runner=g.OnSteps(-g.Columns+3,0);
            double cloth=Energy(runner,"Carpet");
            layout.carpet=false;
            double stone=Energy(runner,"Stone");
            room.Advance(down,96);
            Require(room.Pose==6 && boots.clip.name=="Stone step 1" && Marks()==2,"Alternating feet");
            double stair=Energy(g.Threshold-down*(EclipseLayout.Inset*1.4f),"Stair");
            Require(cloth>0 && cloth<stone && stair>stone,"Surface dynamics");
            Debug.Log($"ECLIPSE CONTACT OK carpet={cloth:F6} stone={stone:F6} stair={stair:F6}");
            Require(room.ApplyLayout(original),"Restore step layout");
            room.ResetRunner();
            UnityEngine.Object.Destroy(layout);
        }

        static void CheckEffects(EclipseRoom room,Camera camera)
        {
            // Same frame, pose and camera. Change a single channel at a time.
            var settings=ScriptableObject.CreateInstance<EclipseLayout>();
            room.Advance(Vector2.right,45);
            room.Advance(Vector2.right,37);
            Color32[] Sample(int channel)
            {
                settings.mist=channel==0 ? 1 : 0;
                settings.lightPower=channel==1 ? 1 : 0;
                settings.motes=channel==2 ? 1 : 0;
                settings.footsteps=channel==3 ? 1 : 0;
                Require(room.ApplyLayout(settings),"Effect layout");
                room.Advance(Vector2.zero,0);
                return Capture(camera);
            }
            var baseline=Sample(-1);
            foreach(int channel in new[]{0,1,2,3})
            {
                var result=Sample(channel);
                int changed=0;
                for(int i=0;i<result.Length;i++)
                    if(Math.Abs(result[i].b-baseline[i].b)>3) changed++;
                Debug.Log($"ECLIPSE EFFECT channel={channel} changed={changed}");
                Require(changed>5,"Effect did not render: "+channel);
            }
            UnityEngine.Object.Destroy(settings);
        }

        static void CheckStairs(EclipseRoom room,EclipseLayout layout,Camera camera,Material veil)
        {
            layout.pattern=EclipseLayout.Pattern.Open;
            layout.spawn=Vector2.zero;
            layout.lightPower=.8f;
            var side=new Vector2(-EclipseGrid.Dx,EclipseGrid.Dy).normalized;
            var mesh=room.transform.Find("Stone steps").GetComponent<MeshFilter>().sharedMesh;
            int cases=0;
            foreach(EclipseLayout.Span cols in Enum.GetValues(typeof(EclipseLayout.Span)))
            foreach(EclipseLayout.Span rows in Enum.GetValues(typeof(EclipseLayout.Span)))
            {
                layout.columns=cols;
                layout.rows=rows;
                layout.stairs=true;
                Require(room.ApplyLayout(layout),"Stair setup");
                room.ResetRunner();
                var g=layout.Grid;
                var down=g.Threshold.normalized;
                Require(mesh.vertexCount==144,"Stair strips");
                room.Advance(down,g.Threshold.magnitude);
                Require(Vector2.Distance(room.Feet,g.Threshold)<.1f,"Reach threshold");
                float run=new Vector2(EclipseGrid.Dx,EclipseGrid.Dy).magnitude;
                for(int i=1;i<=EclipseGrid.Steps;i++)
                {
                    room.Advance(down,run*.5f);
                    Require(Mathf.Abs(room.DisplayFeet.y-room.Feet.y-i*EclipseGrid.StepRise)<.1f,"Step "+i);
                }
                room.Advance(down,240);
                Require(Mathf.Abs(g.Progress(room.Feet)-5.25f)<.01f,"Landing boundary");
                if(cols==EclipseLayout.Span.Standard && rows==cols) Capture(camera,"EclipseStairs");
                room.Advance(side,280);
                Require(Mathf.Abs(g.Side(room.Feet)-EclipseGrid.Lane)<.01f,"Stair side");
                room.Advance(-side,480);
                Require(Mathf.Abs(g.Side(room.Feet)+EclipseGrid.Lane)<.01f,"Other stair side");
                room.Advance(side,run*EclipseGrid.Lane);
                room.Advance(-down,run*5.25f+g.Threshold.magnitude);
                Require(room.Feet.magnitude<.1f,"Return from landing");
                room.Advance(down,g.Threshold.magnitude+run*2);
                layout.stairs=false;
                Require(room.ApplyLayout(layout),"Close stairs");
                room.Advance(down,200);
                Require(!room.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled &&
                    (r.name=="Stair beacon" || r.name=="Stone steps" || r.name=="Stone risers" || r.name=="Stair supports")),
                    "Part left after closing");
                Require(g.Inside(room.Feet,EclipseLayout.Inset-.01f) && room.DisplayFeet==room.Feet,
                    "Closed rail collision");
                cases++;
            }
            room.ResetRunner();
            room.Advance(-layout.Grid.Threshold.normalized,2000);
            var lit=Capture(camera);
            var travel=veil.GetVector("_Travel");
            veil.SetVector("_Travel",Vector4.zero);
            var dark=Capture(camera);
            veil.SetVector("_Travel",travel);
            int delta=0;
            for(int i=0;i<lit.Length;i++) if(Math.Abs(lit[i].b-dark[i].b)>5) delta++;
            Require(delta>100,"Gate did not respond");
            Debug.Log($"ECLIPSE STAIRS OK sizes={cases} gatePixels={delta}");
        }

        static void CheckMasonry(EclipseRoom room,EclipseLayout layout,Material veil)
        {
            Mesh MeshOf(string name) => room.transform.Find(name).GetComponent<MeshFilter>().sharedMesh;
            var floor=MeshOf("floor");
            var original=floor.uv;
            var corners=floor.vertices;
            layout.pavingSeed++;
            Require(room.ApplyLayout(layout) && !original.SequenceEqual(floor.uv) &&
                corners.SequenceEqual(floor.vertices),"Seed should change only UVs");
            layout.pavingSeed--;
            Require(room.ApplyLayout(layout) && original.SequenceEqual(floor.uv),"Seed repeatability");
            var strength=veil.GetVector("_Strength");
            layout.mist=layout.lightPower=layout.motes=layout.footsteps=0;
            Require(strength!=Vector4.zero && room.ApplyLayout(layout) &&
                veil.GetVector("_Strength")==Vector4.zero,"Atmosphere controls");
            int joins=0;
            foreach(EclipseLayout.Span cols in Enum.GetValues(typeof(EclipseLayout.Span)))
            foreach(EclipseLayout.Span rows in Enum.GetValues(typeof(EclipseLayout.Span)))
            {
                layout.columns=cols;
                layout.rows=rows;
                Require(room.ApplyLayout(layout),"Resize");
                var g=layout.Grid;
                var runner=MeshOf("Runner").vertices;
                var gate=(g.North-g.East)*.5f;
                Require(((runner[0]+runner[1])*.5f-new Vector3(gate.x,-gate.y)).sqrMagnitude<.01f,"Runner threshold");
                foreach(var v in MeshOf("Debris").vertices)
                    Require(g.Inside(new Vector2(v.x,-v.y),0),"Debris outside platform");
                var pts=floor.vertices;
                Require(pts.Length==g.Columns*g.Rows*4,"Tile count");
                for(int i=0;i<g.Columns;i++)
                for(int j=0;j<g.Rows;j++)
                {
                    int p=(i*g.Rows+j)*4;
                    void Join(int a,int b,int c,int d)
                    {
                        Require(pts[a]==pts[b] && pts[c]==pts[d],"Gap between tiles");
                        joins++;
                    }
                    if(i+1<g.Columns) Join(p+1,p+4*g.Rows,p+2,p+4*g.Rows+3);
                    if(j+1<g.Rows) Join(p+3,p+4,p+2,p+5);
                }
                foreach(var name in new[]{"gate","moon","rail"})
                {
                    var wall=MeshOf(name).vertices;
                    for(int i=4;i<wall.Length;i+=4)
                        Require(Mathf.Abs(wall[i].x-wall[i-3].x)<.001f,"Wall gap");
                }
                room.Advance(Vector2.right,2800);
                Require(g.Inside(room.Feet,65.98f) && !g.Inside(room.Feet,67),"Moving boundary");
            }
            Debug.Log($"ECLIPSE MASONRY OK sizes=16 sharedEdges={joins} seed walls environment bounds");
        }
    }
}
