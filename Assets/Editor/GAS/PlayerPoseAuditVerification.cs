using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RogueLike25D.GAS;
namespace RogueLike25D.Editor
{
    public static class PlayerPoseAuditVerification
    {
        public static void Verify()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var cameraObject=new GameObject("Pose audit camera",typeof(Camera));cameraObject.tag="MainCamera";
            cameraObject.transform.rotation=Quaternion.Euler(55,0,0);
            var actors=new List<PlayerCombatAnimator>();var failures=new List<string>();
            var directions=new[]{Vector3.back,new Vector3(1,0,-1),Vector3.right,new Vector3(1,0,1),Vector3.forward,new Vector3(-1,0,1),Vector3.left,new Vector3(-1,0,-1)};
            string output="Verification/PosePreflight";Directory.CreateDirectory(output);
            try
            {
                for(int i=0;i<8;i++)
                {
                    var root=new GameObject("Pose preflight "+i);
                    var visual=new GameObject("Paper visual").transform;visual.SetParent(root.transform,false);visual.rotation=cameraObject.transform.rotation;
                    var paper=visual.gameObject.AddComponent<SootPaperAnimator>();paper.Configure(Resources.Load<SootAnimationLibrary>(SootPaperAnimator.CleanLibraryResource));paper.animateAutomatically=false;
                    var actor=root.AddComponent<PlayerCombatAnimator>();
                    if(!actor.IsReady)typeof(PlayerCombatAnimator).GetMethod("Awake",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(actor,null);
                    actors.Add(actor);
                }
                PlayerSkillPoseAudit.Run(actors,directions,(passed,message)=>{if(!passed)failures.Add(message);},output);
                if(failures.Count>0)throw new Exception("Pose preflight failed: "+string.Join("; ",failures));
                Debug.Log("[PlayerPoseAudit] 4800 sampled poses pass before building.");
            }
            finally
            {
                foreach(var actor in actors)if(actor)UnityEngine.Object.DestroyImmediate(actor.gameObject);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }
    }
}
