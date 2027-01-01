using System;
using System.IO;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RogueLike25D.Editor
{
    public static class EclipseRoomCheck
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
                Require(room && room.PieceCount == 19,"Missing pieces");
                var camera = Camera.main;
                var rt = RenderTexture.GetTemporary(1672,940,24);
                var previous = RenderTexture.active;
                var shot = new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                camera.targetTexture=rt;
                camera.Render();
                RenderTexture.active=rt;
                shot.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                shot.Apply();
                RenderTexture.active=previous;
                camera.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
                Directory.CreateDirectory("Build");
                File.WriteAllBytes("Build/EclipseView.png",shot.EncodeToPNG());
                int lit=0, pink=0;
                foreach (var pixel in shot.GetPixels32())
                {
                    if (pixel.g>50) lit++;
                    if (pixel.r>240 && pixel.b>240 && pixel.g<10) pink++;
                }
                Debug.Log($"ECLIPSE FRAME lit={lit} pink={pink}");
                Require(lit>250000 && pink<1000,"Blank or shader error");
                room.Advance(Vector2.right,90);
                Require(room.Feet.x>89 && room.Pose!=0 && camera.transform.position.x>40,"Movement");
                // Approach the centre line. A grazing approach is allowed to slide past.
                // In layout coordinates positive Y points towards the foreground.
                room.Advance(new Vector2(0,1),46);
                room.Advance(Vector2.right,640);
                Require(Mathf.Abs(room.Feet.x-695)<.5f,"Post collision: " + room.Feet);
                var post=room.transform.Find("Moon pedestal").GetComponent<MeshRenderer>();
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
                var layout=ScriptableObject.CreateInstance<EclipseLayout>();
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
                UnityEngine.Object.Destroy(layout);
                Debug.Log("ECLIPSE LAYOUT OK move shadow light collision occlusion spawn reject disable");
                Debug.Log("ECLIPSE PLAY OK pieces=19 movement camera pose pillar fade walls");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
