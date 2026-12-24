using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RogueLike25D.GAS
{
    public sealed class SwordRuntimeVerification : MonoBehaviour
    {
        [Serializable] private sealed class Report {public bool passed;public int checks;public string[] results,errors;}
        private readonly List<string> results=new List<string>(),errors=new List<string>();
        private readonly List<float> swings=new List<float>();
        private AbilitySystemComponent player;
        private GASPlayerInput input;
        private SwordCombat sword;
        private string output;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfRequested()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-sword-verify");if(index<0)return;
            var test=new GameObject("Sword integration verification").AddComponent<SwordRuntimeVerification>();
            test.output=index+1<args.Length?args[index+1]:Path.Combine(Application.persistentDataPath,"SwordVerification");
            test.StartCoroutine(test.Run());
        }
        private void Check(bool condition,string description)
        {results.Add((condition?"PASS ":"FAIL ")+description);if(!condition)errors.Add(description);Debug.Log("[SWORD VERIFY] "+results[results.Count-1]);}
        private AbilityTargetData Aim(Vector3 direction){return new AbilityTargetData(player.transform.position+direction*8,direction);}
        private IEnumerator Hold(float duration,Vector3 direction,bool overHud=false)
        {float until=Time.time+duration;while(Time.time<until){input.ProcessPrimaryInput(true,overHud,Aim(direction));yield return null;}}
        private IEnumerator Run()
        {
            Directory.CreateDirectory(output);Application.logMessageReceived+=OnLog;
            yield return null;yield return null;
            SurvivalVerificationSupport.PrepareSandbox();
            player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);
            Check(player&&player.Model!=null,"player initialized");if(!player||player.Model==null){Finish();yield break;}
            input=player.GetComponent<GASPlayerInput>();input.enabled=false;
            var movement=player.GetComponent<PlayerController25D>();if(movement)movement.enabled=false;
            sword=player.GetComponent<SwordCombat>();
            Check(sword&&player.abilities[0].executionKind==AbilityExecutionKind.SwordSlash,"primary attack is sword slash");
            if(!sword){Finish();yield break;}
            sword.SwingStarted+=(stats,direction)=>swings.Add(Time.time);
            var targets=AbilitySystemComponent.Actors.FindAll(a=>a&&!a.isPlayer);
            foreach(var actor in targets){actor.trainingDummy=true;Place(actor,new Vector3(20,0.8f,20));}
            Check(targets.Count>=4,"four independent damage probes available");if(targets.Count<4){Finish();yield break;}
            var front=targets[0];var back=targets[1];var distant=targets[2];var side=targets[3];
            Place(front,player.transform.position+new Vector3(1.6f,0.77f,0));
            Place(back,player.transform.position+new Vector3(-1.6f,0.77f,0));
            Place(distant,player.transform.position+new Vector3(3,0.77f,0));
            Place(side,player.transform.position+new Vector3(1.6f,0.77f,0.95f));
            Physics.SyncTransforms();sword.SetLevel(1);player.ResetVitals();player.Model.Attributes.SetBase("Energy",0);
            Check(Mathf.Abs(sword.Stats.Reach-2.1f)<0.001f&&Mathf.Abs(sword.Stats.Interval-0.55f)<0.001f,"level one balance values");
            Check(input.ProcessPrimaryInput(true,false,Aim(Vector3.right)),"can swing with zero energy and no selected target");
            Check(player.Model.Tags.Has("State.Attacking"),"swing owns attacking tag");
            Check(front.Model.Attributes.Get("Health")==70,"whole straight cut deals damage instantly");
            Check(side.Model.Attributes.Get("Health")==100,"off-axis victim in old sector is excluded");
            yield return new WaitForSeconds(0.025f);
            var visibleSlash=FindAnyObjectByType<SwordSlashEffect>();bool finite=visibleSlash;
            if(visibleSlash)foreach(var v in visibleSlash.GetComponent<MeshFilter>().sharedMesh.vertices)if(float.IsNaN(v.x)||float.IsNaN(v.y)||float.IsNaN(v.z)||float.IsInfinity(v.x)||float.IsInfinity(v.z))finite=false;
            Check(finite,"slash geometry and bounds contain only finite vertices");
            Capture("sword-lv1.png");
            yield return new WaitForSeconds(0.19f);
            Check(Mathf.Abs(front.Model.Attributes.Get("Health")-70)<0.01f,"front enemy hit exactly once for 30 damage");
            Check(back.Model.Attributes.Get("Health")==100,"enemy behind cursor direction is not hit");
            Check(distant.Model.Attributes.Get("Health")==100,"enemy beyond blade length is not hit");
            Check(!player.Model.Tags.Has("State.Attacking"),"swing tag cleaned at end");
            foreach(var actor in targets){Place(actor,new Vector3(20,0.8f,20));actor.ResetVitals();}
            player.Model.Tick(2);int start=sword.SwingCount;swings.Clear();
            yield return Hold(1.25f,Vector3.right);
            int count=sword.SwingCount-start;
            Check(count==3,"holding left button repeatedly swings on interval");
            bool timing=true;for(int i=1;i<swings.Count;i++)if(swings[i]-swings[i-1]<0.535f)timing=false;
            Check(timing,"hold never fires early or bursts to catch up");
            input.ProcessPrimaryInput(false,false,Aim(Vector3.right));start=sword.SwingCount;
            yield return new WaitForSeconds(0.65f);
            Check(sword.SwingCount==start,"release stops future swings");
            yield return Hold(0.65f,Vector3.right,true);
            Check(sword.SwingCount==start,"held button over HUD does not swing");
            player.Model.Tick(2);input.ProcessPrimaryInput(true,false,Aim(Vector3.back));
            Check(Vector3.Dot(sword.LastAim,Vector3.back)>0.999f,"new swing follows latest cursor aim instead of nearest target");
            yield return new WaitForSeconds(0.25f);
            player.Model.AddLooseTag("State.Stunned");player.Model.Tick(2);start=sword.SwingCount;
            yield return Hold(0.65f,Vector3.right);
            Check(sword.SwingCount==start,"stun blocks held attack");player.Model.RemoveLooseTag("State.Stunned");
            Check(input.ProcessPrimaryInput(true,false,Aim(Vector3.right)),"holding resumes when stun ends");
            player.Model.AddLooseTag("State.Stunned");yield return null;yield return null;
            Check(!player.Model.Tags.Has("State.Attacking"),"stun cancels current blade and clears state");player.Model.RemoveLooseTag("State.Stunned");
            player.Model.Tick(2);player.Model.Attributes.SetBase("Health",0);start=sword.SwingCount;
            Check(!input.ProcessPrimaryInput(true,false,Aim(Vector3.right))&&sword.SwingCount==start,"dead actor cannot swing");player.ResetVitals();
            sword.SetLevel(10);
            Check(Mathf.Abs(sword.Stats.Reach-3.54f)<0.001f&&sword.Stats.Interval<0.29f,"level ten length and faster attack interval");
            Place(distant,player.transform.position+new Vector3(3,0.77f,0));
            Place(front,player.transform.position+new Vector3(1.4f,0.77f,0));
            Place(side,player.transform.position+new Vector3(2,0.77f,0.95f));Physics.SyncTransforms();
            input.ProcessPrimaryInput(true,false,Aim(Vector3.right));
            yield return new WaitForSeconds(0.025f);Capture("sword-lv10.png");
            yield return new WaitForSeconds(0.18f);
            Check(distant.Model.Attributes.Get("Health")==70,"level ten blade damages a target outside level one reach");
            Check(front.Model.Attributes.Get("Health")==70,"one cut pierces multiple aligned victims once each");
            Check(side.Model.Attributes.Get("Health")==100,"level growth extends length without widening into a sector");
            Place(front,new Vector3(20,0.8f,20));Place(side,new Vector3(20,0.8f,20));
            Place(distant,new Vector3(20,0.8f,20));player.Model.Tick(2);start=sword.SwingCount;
            yield return Hold(1.25f,Vector3.right);
            Check(sword.SwingCount-start>count,"same hold duration yields more attacks at higher level");
            yield return new WaitForSeconds(0.25f);player.Model.Tick(2);sword.SetLevel(1);
            front.ResetVitals();Place(front,player.transform.position+new Vector3(1.6f,0.77f,0));
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Sword wall probe";
            wall.transform.position=player.transform.position+new Vector3(0.8f,0.8f,0);wall.transform.localScale=new Vector3(0.15f,1.6f,1);
            Physics.SyncTransforms();input.ProcessPrimaryInput(true,false,Aim(Vector3.right));
            var clipped=FindAnyObjectByType<SwordSlashEffect>();Check(clipped&&clipped.Reach<0.8f,"wall clips visual line as well as hit reach");
            yield return new WaitForSeconds(0.25f);
            Check(front.Model.Attributes.Get("Health")==100,"solid wall blocks damage");Destroy(wall);
            sword.SetLevel(100);Check(sword.Stats.Reach==8&&Mathf.Abs(sword.Stats.Interval-0.12f)<0.001f,"high level respects visual and rate caps");
            yield return new WaitForSeconds(0.3f);
            Check(FindObjectsByType<SwordSlashEffect>().Length==0,"completed slashes release render objects");
            Check(Resources.Load<Material>("Gameplay/SwordSlash")!=null,"slash material included in standalone build");
            Finish();
        }
        private void Capture(string filename)
        {
            var rt=new RenderTexture(1440,900,24);var texture=new Texture2D(1440,900,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try{rt.Create();RenderPipeline.SubmitRenderRequest(Camera.main,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1440,900),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(output,filename),texture.EncodeToPNG());}
            catch(Exception error){errors.Add(error.ToString());}
            finally{RenderTexture.active=previous;rt.Release();Destroy(rt);Destroy(texture);}
        }
        private static void Place(AbilitySystemComponent actor,Vector3 point)
        {var cc=actor.GetComponent<CharacterController>();if(cc)cc.enabled=false;actor.transform.position=point;if(cc)cc.enabled=true;}
        private void OnLog(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+trace);}
        private void Finish()
        {Application.logMessageReceived-=OnLog;File.WriteAllText(Path.Combine(output,"sword-result.json"),JsonUtility.ToJson(new Report{passed=errors.Count==0,checks=results.Count,results=results.ToArray(),errors=errors.ToArray()},true));Application.Quit(errors.Count==0?0:1);}
    }
}
