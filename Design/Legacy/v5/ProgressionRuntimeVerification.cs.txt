using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed class ProgressionRuntimeVerification:MonoBehaviour
    {
        [Serializable] private sealed class Report{public bool passed;public int checks;public string[] results,errors;}
        private readonly List<string> results=new List<string>(),errors=new List<string>();
        private string output;private float deadline;private bool finished;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfRequested()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-progression-verify");if(index<0)return;
            var test=new GameObject("Progression integration verification").AddComponent<ProgressionRuntimeVerification>();
            test.output=index+1<args.Length?args[index+1]:Path.Combine(Application.persistentDataPath,"ProgressionVerification");
            test.deadline=Time.realtimeSinceStartup+40;test.StartCoroutine(test.Run());
        }
        private void Check(bool value,string label){results.Add((value?"PASS ":"FAIL ")+label);if(!value)errors.Add(label);Debug.Log("[PROGRESSION VERIFY] "+results[results.Count-1]);}
        private void Update(){if(!finished&&Time.realtimeSinceStartup>deadline){errors.Add("Verification timed out.");Finish();}}
        private IEnumerator Run()
        {
            Directory.CreateDirectory(output);Application.logMessageReceived+=Log;
            yield return null;yield return null;
            SurvivalVerificationSupport.PrepareSandbox();
            var player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);
            var progression=player?player.GetComponent<PlayerProgression>():null;
            var ui=FindAnyObjectByType<UpgradeSelectionUI>();
            Check(player&&progression&&ui,"player progression and upgrade UI installed");if(!player||!progression||!ui){Finish();yield break;}
            var input=player.GetComponent<GASPlayerInput>();input.enabled=false;
            var movement=player.GetComponent<PlayerController25D>();movement.enabled=false;
            var sword=player.GetComponent<SwordCombat>();
            var probes=AbilitySystemComponent.Actors.FindAll(a=>a&&!a.isPlayer);
            foreach(var probe in probes){probe.trainingDummy=true;Place(probe,new Vector3(20,0.8f,20));}
            Check(progression.State.Level==1&&progression.State.Experience==0&&progression.State.PendingChoices==0,"fresh run starts with level one and empty experience");
            Check(Mathf.Abs(Camera.main.orthographicSize-6.4f)<0.001f&&Mathf.Abs(Camera.main.transform.position.y-player.transform.position.y-14)<0.01f,"camera raised and wider orthographic view");
            Check(Mathf.Abs(Camera.main.transform.eulerAngles.x-55)<0.01f,"camera has higher downward viewing angle");
            if(probes.Count<2){Check(false,"two test monsters available");Finish();yield break;}
            var victim=probes[0];victim.experienceReward=20;Place(victim,player.transform.position+new Vector3(6,0.77f,0));Physics.SyncTransforms();
            DamageExecution.Apply(player.Model,victim.Model,1000);
            Check(ExperienceOrb.Active.Count==1,"monster death drops exactly one experience orb");
            var orb=ExperienceOrb.Active[0];Check(orb.Value==20,"drop retains configured experience value");
            victim.Model.Attributes.SetBase("Health",0);
            Check(ExperienceOrb.Active.Count==1,"repeated dead health does not duplicate reward");
            yield return new WaitForSecondsRealtime(0.45f);
            Check(progression.State.TotalExperience==0&&!orb.Collected,"distant drop is not automatically credited");
            Check(!victim.GetComponent<Renderer>().enabled,"dead monster does not obscure dropped experience");
            Capture("experience-drop.png");
            Place(player,new Vector3(orb.transform.position.x,player.transform.position.y,orb.transform.position.z));Physics.SyncTransforms();
            yield return new WaitForSecondsRealtime(0.15f);
            Check(progression.State.TotalExperience==20&&progression.State.Level==2,"approaching orb credits experience and levels up");
            Check(ExperienceOrb.Active.Count==0,"collected orb removed after one credit");
            Check(PlayerProgression.ChoiceOpen&&Time.timeScale==0&&progression.State.PendingChoices==1,"level up pauses world and queues one choice");
            Check(ui.Visible&&ui.GetButton(UpgradeKind.Damage).interactable&&ui.GetButton(UpgradeKind.Range).interactable&&ui.GetButton(UpgradeKind.AttackSpeed).interactable,"three upgrade cards are visible and available");
            var hunter=probes[1];hunter.trainingDummy=false;Place(hunter,player.transform.position+new Vector3(-3,0.77f,0));Physics.SyncTransforms();
            Vector3 hunterPosition=hunter.transform.position;double clock=player.Model.Time;
            Check(!input.ProcessPrimaryInput(true,false,new AbilityTargetData(player.transform.position+Vector3.right,Vector3.right)),"held attack is gated while choosing");
            Check(!player.TryActivate("Dash").Succeeded,"ability activation is gated during modal");
            yield return new WaitForSecondsRealtime(0.12f);
            Check(Vector3.Distance(hunter.transform.position,hunterPosition)<0.001f&&Math.Abs(player.Model.Time-clock)<0.0001,"enemy movement and GAS clock stay paused");
            hunter.trainingDummy=true;Place(hunter,new Vector3(20,0.8f,20));
            Canvas.ForceUpdateCanvases();Capture("level-up-ui.png");
            var pointer=new PointerEventData(EventSystem.current);
            pointer.position=RectTransformUtility.WorldToScreenPoint(Camera.main,ui.GetButton(UpgradeKind.Damage).transform.position);
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
            Check(hits.Exists(hit=>hit.gameObject==ui.GetButton(UpgradeKind.Damage).gameObject||hit.gameObject.transform.IsChildOf(ui.GetButton(UpgradeKind.Damage).transform)),"mouse raycast reaches damage card");
            ui.GetButton(UpgradeKind.Damage).onClick.Invoke();ui.GetButton(UpgradeKind.Damage).onClick.Invoke();
            Check(progression.State.DamageRanks==1&&progression.State.PendingChoices==0,"UI click spends one choice only");
            Check(Mathf.Abs(player.Model.Attributes.Get("DamageMultiplier")-1.2f)<0.001f&&player.Model.Attributes.Get("AttackRangeMultiplier")==1&&player.Model.Attributes.Get("AttackRateMultiplier")==1,"damage choice changes only its selected bonus");
            yield return new WaitForSecondsRealtime(0.04f);
            Check(Time.timeScale==1&&!PlayerProgression.ChoiceOpen&&!ui.Visible,"last choice closes UI and resumes world");
            victim.ResetVitals();Place(victim,player.transform.position+new Vector3(1.5f,0.77f,0));Physics.SyncTransforms();
            Check(player.TryActivate("Claw",victim,new AbilityTargetData(victim.transform.position,Vector3.right)).Succeeded,"combat can resume after upgrade");
            Check(Mathf.Abs(victim.Model.Attributes.Get("Health")-64)<0.01f,"selected damage bonus affects actual sword hit");
            yield return new WaitForSecondsRealtime(0.18f);
            progression.AddExperience(progression.State.ExperienceNeeded);
            float reach=sword.Stats.Reach,interval=sword.Stats.Interval;
            ui.Select(UpgradeKind.Range);
            Check(sword.Stats.Reach>reach&&Mathf.Abs(sword.Stats.Interval-interval)<0.0001f&&Mathf.Abs(player.Model.Attributes.Get("DamageMultiplier")-1.2f)<0.001f,"range choice extends blade without adding speed or damage bonus");
            progression.AddExperience(progression.State.ExperienceNeeded);reach=sword.Stats.Reach;interval=sword.Stats.Interval;
            ui.Select(UpgradeKind.AttackSpeed);
            Check(sword.Stats.Interval<interval&&Mathf.Abs(sword.Stats.Reach-reach)<0.0001f,"attack frequency choice shortens interval without extra length");
            int grant=progression.State.ExperienceNeeded+20+progression.State.Level*10+7;
            progression.AddExperience(grant);
            Check(progression.State.PendingChoices==2&&progression.State.Experience==7,"large experience grant preserves overflow and two choices");
            ui.Select(UpgradeKind.Damage);Check(progression.State.PendingChoices==1&&Time.timeScale==0,"remaining choice keeps world paused");
            ui.Select(UpgradeKind.Range);Check(progression.State.PendingChoices==0&&Time.timeScale==1,"queued choices resolve one at a time");
            victim.ResetVitals();DamageExecution.Apply(player.Model,victim.Model,1000);
            Check(ExperienceOrb.Active.Count==1,"revived monster can drop again on its next death");
            int liveDrops=ExperienceOrb.Active.Count;long earned=progression.State.TotalExperience;
            player.Model.Attributes.SetBase("Health",0);
            Check(ExperienceOrb.Active.Count==liveDrops,"player death does not create experience drops");
            Check(!progression.AddExperience(10)&&progression.State.TotalExperience==earned,"dead player cannot receive pickup credit");
            player.ResetVitals();
            progression.AddExperience(progression.State.ExperienceNeeded-progression.State.Experience);
            Check(Time.timeScale==0,"new pending upgrade owns pause");
            Destroy(progression);yield return new WaitForSecondsRealtime(0.05f);
            Check(Time.timeScale==1&&!PlayerProgression.ChoiceOpen,"destroying progression owner releases pause");
            Finish();
        }
        private void Capture(string filename)
        {
            var rt=new RenderTexture(1440,900,24);var image=new Texture2D(1440,900,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try{rt.Create();Canvas.ForceUpdateCanvases();RenderPipeline.SubmitRenderRequest(Camera.main,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(output,filename),image.EncodeToPNG());}
            catch(Exception error){errors.Add(error.ToString());}
            finally{RenderTexture.active=previous;rt.Release();Destroy(rt);Destroy(image);}
        }
        private static void Place(AbilitySystemComponent actor,Vector3 point){var cc=actor.GetComponent<CharacterController>();if(cc)cc.enabled=false;actor.transform.position=point;if(cc)cc.enabled=true;}
        private void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+trace);}
        private void Finish(){if(finished)return;finished=true;Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(output,"progression-result.json"),JsonUtility.ToJson(new Report{passed=errors.Count==0,checks=results.Count,results=results.ToArray(),errors=errors.ToArray()},true));Application.Quit(errors.Count==0?0:1);}
    }
}
