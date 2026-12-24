using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed class SurvivalRuntimeVerification:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public int checks;public string[] results,errors;}
        private readonly List<string> results=new List<string>(),errors=new List<string>();
        private string output;private bool finished;private float deadline;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-survival-verify");if(index<0)return;
            var test=new GameObject("Survival verification").AddComponent<SurvivalRuntimeVerification>();
            test.output=index+1<args.Length?args[index+1]:Path.Combine(Application.persistentDataPath,"SurvivalVerification");test.deadline=Time.realtimeSinceStartup+60;test.StartCoroutine(test.Run());
        }
        private void Check(bool condition,string text){results.Add((condition?"PASS ":"FAIL ")+text);if(!condition)errors.Add(text);Debug.Log("[SURVIVAL VERIFY] "+results[results.Count-1]);}
        private void Update(){if(!finished&&Time.realtimeSinceStartup>deadline){errors.Add("Verification timed out.");Finish();}}
        private IEnumerator Run()
        {
            Directory.CreateDirectory(output);Application.logMessageReceived+=Log;yield return null;yield return null;
            var waves=FindAnyObjectByType<EnemyWaveDirector>();var player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);
            Check(waves&&player&&player.GetComponent<ArcSlashCombat>(),"survival director and active arc installed");if(!waves||!player){Finish();yield break;}
            waves.autoTick=false;waves.ClearEnemies();yield return null;
            var input=player.GetComponent<GASPlayerInput>();input.enabled=false;player.GetComponent<PlayerController25D>().enabled=false;
            var arc=player.GetComponent<ArcSlashCombat>();var progress=player.GetComponent<PlayerProgression>();var paper=player.GetComponentInChildren<SootPaperAnimator>();
            Check(player.Model.Abilities.Count==7&&Array.Exists(player.abilities,a=>a&&a.abilityId=="CrescentSlash"),"new active is granted to existing scene player");
            Check(waves.SpawnBatch()==2&&waves.AliveCount==2,"opening batch spawns two enemies");
            bool outside=true;var planes=GeometryUtility.CalculateFrustumPlanes(Camera.main);var distinct=new HashSet<Vector3>();
            foreach(var enemy in waves.Enemies){outside&=!GeometryUtility.TestPlanesAABB(planes,enemy.GetComponent<Renderer>().bounds);distinct.Add(enemy.transform.position);}
            Check(outside&&distinct.Count==2,"whole enemy bounds start off-screen at distinct random positions");
            var first=waves.Enemies[0];float distance=Vector3.Distance(first.transform.position,player.transform.position);
            yield return new WaitForSecondsRealtime(0.4f);
            Check(Vector3.Distance(first.transform.position,player.transform.position)<distance-0.1f,"off-screen enemies immediately chase beyond legacy aggro distance");
            first.transform.position=player.transform.position+Vector3.right*80;waves.Tick(0);yield return null;
            Check(!first,"far enemies are cleaned up");
            waves.ClearEnemies();yield return null;waves.maximumAlive=3;
            waves.SpawnBatch();waves.SpawnBatch();Check(waves.AliveCount==3&&waves.SpawnBatch()==0,"alive cap bounds population");
            waves.ClearEnemies();yield return null;waves.maximumAlive=90;
            float beforeAdvance=waves.Elapsed;waves.Tick(60);
            Check(Mathf.Abs(waves.Elapsed-beforeAdvance-60)<0.001f&&waves.Difficulty.Batch==4&&waves.AliveCount==4,"elapsed time increases batch size without catch-up burst");
            var stronger=waves.Enemies[0].actor;
            Check(Mathf.Abs(stronger.Model.Attributes.Get("MaxHealth")-100*waves.Difficulty.HealthMultiplier)<0.01f&&Mathf.Abs(stronger.Model.Attributes.Get("DamageMultiplier")-waves.Difficulty.DamageMultiplier)<0.001f,"later enemies have stronger health and damage");
            Check(stronger.Model.Attributes.Get("MoveSpeed")>1.35f&&stronger.experienceReward==24,"later enemies gain movement speed and scaled experience");
            progress.AddExperience(20);float clock=waves.Elapsed;int count=waves.AliveCount;
            waves.Tick(60);
            Check(waves.Elapsed==clock&&waves.AliveCount==count,"upgrade pause freezes difficulty and spawning");
            Check(!input.ActivateArc(),"active cannot be cast while choosing upgrade");
            progress.SetDebugLevel(1);
            player.Model.Attributes.SetBase("Health",0);waves.Tick(60);
            Check(waves.Elapsed==clock,"death pauses survival difficulty");player.ResetVitals();
            waves.ClearEnemies();yield return null;
            FindAnyObjectByType<GASDemoBootstrap>().CreateTrainingTargets();
            var targets=AbilitySystemComponent.Actors.FindAll(a=>a&&!a.isPlayer);
            foreach(var target in targets){target.trainingDummy=true;target.experienceReward=0;target.Model.Attributes.SetBase("MaxHealth",1000);target.Model.Attributes.SetBase("Health",1000);Place(target,new Vector3(30,0.8f,30));}
            Check(targets.Count>=4,"four active-skill damage probes ready");if(targets.Count<4){Finish();yield break;}
            var front=targets[0];var flank=targets[1];var rear=targets[2];var far=targets[3];
            Place(front,player.transform.position+new Vector3(2,0.77f,0));Place(flank,player.transform.position+new Vector3(1.4f,0.77f,1.7f));Place(rear,player.transform.position+new Vector3(-2,0.77f,0));Place(far,player.transform.position+new Vector3(6,0.77f,0));Physics.SyncTransforms();
            paper.SetDirection(2,false);
            Check(player.TryActivate("CrescentSlash",null,new AbilityTargetData(player.transform.position+Vector3.left,Vector3.left)).Succeeded,"arc casts when ready without selected target");
            Check(Vector3.Dot(arc.LastDirection,Vector3.right)>0.999f,"active follows visible facing instead of supplied mouse direction");
            Check(Mathf.Abs(front.Model.Attributes.Get("Health")-886)<0.01f&&Mathf.Abs(flank.Model.Attributes.Get("Health")-886)<0.01f,"high damage arc hits front and flank exactly once");
            Check(rear.Model.Attributes.Get("Health")==1000&&far.Model.Attributes.Get("Health")==1000,"active excludes rear and out-of-range targets");
            Check(!input.ActivateArc()&&Math.Abs(player.Model.CooldownRemaining("CrescentSlash")-6)<0.01,"committed cooldown gates repeated active cast");
            yield return new WaitForSecondsRealtime(0.045f);Capture("arc-slash.png");
            yield return new WaitForSecondsRealtime(0.27f);
            Check(Mathf.Abs(front.Model.Attributes.Get("Health")-886)<0.01f,"arc residual light does not apply repeat damage");
            progress.AddExperience(progress.State.ExperienceNeeded);yield return new WaitForSecondsRealtime(0.04f);Capture("shared-upgrade-ui.png");progress.Choose(UpgradeKind.Damage);
            Check(Mathf.Abs(arc.Damage-136.8f)<0.01f,"damage upgrade affects active damage");
            player.Model.Tick(10);front.ResetVitals();paper.SetDirection(2,false);input.ActivateArc();
            Check(Mathf.Abs(front.Model.Attributes.Get("Health")-(1000-136.8f))<0.02f,"upgraded active deals actual increased hit damage");
            yield return new WaitForSecondsRealtime(0.3f);
            progress.AddExperience(progress.State.ExperienceNeeded);float oldReach=arc.Stats.Reach;progress.Choose(UpgradeKind.Range);
            Check(arc.Stats.Reach>oldReach*1.14f,"range upgrade extends active arc");
            Place(far,player.transform.position+Vector3.right*(oldReach+0.45f)+Vector3.up*0.77f);far.ResetVitals();Physics.SyncTransforms();player.Model.Tick(10);paper.SetDirection(2,false);input.ActivateArc();
            Check(far.Model.Attributes.Get("Health")<1000,"range-upgraded active hits beyond its previous reach");
            yield return new WaitForSecondsRealtime(0.3f);
            progress.AddExperience(progress.State.ExperienceNeeded);float oldCooldown=arc.Stats.Cooldown;progress.Choose(UpgradeKind.AttackSpeed);
            Check(arc.Stats.Cooldown<oldCooldown&&player.GetComponent<SwordCombat>().Stats.Interval<0.4f,"frequency upgrade benefits both primary and active");
            player.Model.Tick(10);paper.SetDirection(1,true);input.ActivateArc();
            Check(Vector3.Dot(arc.LastDirection,new Vector3(-1,0,-1).normalized)>0.999f,"mirrored diagonal facing resolves correctly");
            Check(Math.Abs(player.Model.CooldownRemaining("CrescentSlash")-arc.Stats.Cooldown)<0.01,"active commits the reduced cooldown");
            yield return new WaitForSecondsRealtime(0.3f);
            player.Model.Tick(10);front.ResetVitals();paper.SetDirection(2,false);
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=player.transform.position+new Vector3(1,0.8f,0);wall.transform.localScale=new Vector3(0.2f,1.6f,1);
            Physics.SyncTransforms();input.ActivateArc();Check(front.Model.Attributes.Get("Health")==1000,"solid cover blocks active damage");Destroy(wall);
            yield return new WaitForSecondsRealtime(0.35f);
            Check(FindObjectsByType<ArcSlashEffect>().Length==0,"active render objects clean up");
            foreach(var target in targets)if(target)Destroy(target.gameObject);yield return null;
            waves.SpawnBatch();var doomed=waves.Enemies[0].actor;doomed.experienceReward=20;
            DamageExecution.Apply(player.Model,doomed.Model,10000);
            Check(ExperienceOrb.Active.Count==1,"spawned enemies retain experience drop behavior");
            yield return new WaitForSecondsRealtime(1.15f);
            Check(!doomed,"spawned enemies despawn after death instead of reviving in place");
            Finish();
        }
        private void Capture(string name)
        {
            var rt=new RenderTexture(1440,900,24);var texture=new Texture2D(1440,900,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try{rt.Create();Canvas.ForceUpdateCanvases();RenderPipeline.SubmitRenderRequest(Camera.main,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1440,900),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(output,name),texture.EncodeToPNG());}
            catch(Exception error){errors.Add(error.ToString());}finally{RenderTexture.active=previous;rt.Release();Destroy(rt);Destroy(texture);}
        }
        private static void Place(AbilitySystemComponent actor,Vector3 point){var cc=actor.GetComponent<CharacterController>();if(cc)cc.enabled=false;actor.transform.position=point;if(cc)cc.enabled=true;}
        private void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+trace);}
        private void Finish(){if(finished)return;finished=true;Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(output,"survival-result.json"),JsonUtility.ToJson(new Report{passed=errors.Count==0,checks=results.Count,results=results.ToArray(),errors=errors.ToArray()},true));Application.Quit(errors.Count==0?0:1);}
    }
}
