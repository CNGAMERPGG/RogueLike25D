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
    // Opt-in executable integration checks; inert in normal gameplay.
    public sealed class GASRuntimeVerification : MonoBehaviour
    {
        [Serializable] private sealed class Result {public bool passed;public int checks;public string[] results;public string[] errors;}
        private readonly List<string> results=new List<string>();
        private readonly List<string> errors=new List<string>();
        private string output;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfRequested()
        {
            var args=Environment.GetCommandLineArgs();
            for(int i=0;i<args.Length;i++) if(args[i]=="-gas-verify")
            {
                var verifier=new GameObject("GAS Runtime Verification").AddComponent<GASRuntimeVerification>();
                verifier.output=i+1<args.Length?args[i+1]:Path.Combine(Application.persistentDataPath,"GASVerification");
                verifier.StartCoroutine(verifier.Run());return;
            }
        }
        private void Check(bool condition,string name)
        {results.Add((condition?"PASS ":"FAIL ")+name);if(!condition)errors.Add(name);Debug.Log("[GAS VERIFY] "+results[results.Count-1]);}
        private IEnumerator Run()
        {
            Application.logMessageReceived+=OnLog;
            Directory.CreateDirectory(output);
            yield return null;yield return null;
            SurvivalVerificationSupport.PrepareSandbox();
            var player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);
            Check(player&&player.Model!=null,"player initialized");
            if(!player||player.Model==null){Finish();yield break;}
            var input=player.GetComponent<GASPlayerInput>();if(input)input.enabled=false;
            var movement=player.GetComponent<PlayerController25D>();if(movement)movement.enabled=false;
            var targets=AbilitySystemComponent.Actors.FindAll(a=>a&&!a.isPlayer);
            foreach(var actor in targets)actor.trainingDummy=true;
            Check(player.Model.Abilities.Count==7,"seven granted abilities including event passive and arc");
            var catalog=Resources.Load<GASDemoCatalog>("Gameplay/DemoCatalog");
            Check(catalog&&catalog.playerAbilities.Length==7,"ScriptableObject catalog resolved");
            var animator=player.GetComponentInChildren<SootPaperAnimator>();
            Check(animator&&animator.enabled&&Resources.Load<SootAnimationLibrary>("Characters/Soot/Clean/SootLibrary"),"clean directional character ready");
            if(targets.Count==0){Check(false,"training targets exist");Finish();yield break;}
            var target=targets[0];
            foreach(var other in targets)other.transform.position=new Vector3(20,0.8f,20);
            Place(target,player.transform.position+new Vector3(1.3f,0.77f,0));
            Physics.SyncTransforms();
            player.ResetVitals();target.ResetVitals();
            float hp=target.Model.Attributes.Get("Health");
            var claw=player.TryActivate("Claw",target,new AbilityTargetData(target.transform.position,Vector3.right));
            Check(claw.Succeeded&&player.Model.Tags.Has("State.Attacking"),"sword starts swing and commits");
            Check(player.TryActivate("Claw",target).Failure!=ActivationFailure.None,"repeated activation gated");
            yield return new WaitForSeconds(0.23f);
            Check(target.Model.Attributes.Get("Health")<hp,"melee damages target after cast");
            Check(!player.Model.Tags.Has("State.Attacking"),"sword state released");
            player.ResetVitals();target.ResetVitals();
            Place(target,player.transform.position+new Vector3(3.4f,0.77f,0));Physics.SyncTransforms();
            var ember=player.TryActivate("Ember",target);
            Check(ember.Succeeded,"projectile ability starts");
            yield return new WaitForSeconds(0.85f);
            Check(target.Model.Attributes.Get("Health")<100,"projectile collision deals damage");
            Check(target.Model.Tags.Has("Debuff.Burning"),"projectile applies burning effect");
            float burned=target.Model.Attributes.Get("Health");yield return new WaitForSeconds(0.6f);
            Check(target.Model.Attributes.Get("Health")<burned,"burning periodic tick damages");
            player.ResetVitals();
            Vector3 before=player.transform.position;
            var dash=player.TryActivate("Dash",null,new AbilityTargetData(before+Vector3.back,Vector3.back));
            Check(dash.Succeeded&&player.Model.Tags.Has("State.Invulnerable"),"dash grants temporary invulnerability");
            yield return new WaitForSeconds(0.35f);
            Check(Vector3.Distance(before,player.transform.position)>2.7f,"dash moves CharacterController");
            Check(!player.Model.Tags.Has("State.Dashing")&&!player.Model.Tags.Has("State.Invulnerable"),"dash tags expire");
            player.ResetVitals();player.Model.Attributes.SetBase("Health",40);
            Check(player.TryActivate("Mend").Succeeded,"healing starts");
            yield return new WaitForSeconds(0.45f);
            Check(player.Model.Attributes.Get("Health")==75,"healing restores clamped health");
            float attack=player.Model.Attributes.Get("Attack"),speed=player.Model.Attributes.Get("MoveSpeed");
            Check(player.TryActivate("Focus").Succeeded,"focus activates");
            Check(player.Model.Tags.Has("Buff.Focus")&&player.Model.Attributes.Get("Attack")==attack+10&&player.Model.Attributes.Get("MoveSpeed")>speed,"focus modifies attributes");
            Check(player.Model.Attributes.Get("Shield")==25,"focus grants shield");
            GASHud.ShowDebug=true;
            yield return new WaitForEndOfFrame();
            CaptureWorld();
            yield return new WaitForSeconds(5.1f);
            Check(!player.Model.Tags.Has("Buff.Focus")&&player.Model.Attributes.Get("Attack")==attack,"focus expiry reverses modifiers");
            Place(target,player.transform.position+new Vector3(1.3f,0.77f,0));target.ResetVitals();Physics.SyncTransforms();
            player.ResetVitals();
            Check(player.TryActivate("Ember",target).Succeeded,"interruptible cast starts");
            var stun=Resources.Load<GameplayEffectAsset>("Gameplay/Effects/Stun");
            player.Model.ApplyEffect(stun.Build(),target.Model);
            Check(!player.Model.Tags.Has("State.Casting")&&player.Model.Tags.Has("State.Stunned"),"stun interrupts cast in Unity");
            player.Model.Attributes.SetBase("Health",0);
            Check(player.Model.Tags.Has("State.Dead")&&!player.TryActivate("Dash").Succeeded,"death gates abilities");
            player.ResetVitals();Check(!player.Model.Tags.Has("State.Dead"),"test revive restores life");
            yield return null;
            Finish();
        }
        private static void Place(AbilitySystemComponent actor,Vector3 point)
        {var cc=actor.GetComponent<CharacterController>();if(cc)cc.enabled=false;actor.transform.position=point;if(cc)cc.enabled=true;}
        private void CaptureWorld()
        {
            var camera=Camera.main;
            var target=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32);
            var texture=new Texture2D(1440,900,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try
            {
                target.Create();
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest {destination=target});
                RenderTexture.active=target;
                texture.ReadPixels(new Rect(0,0,1440,900),0,0);texture.Apply();
                File.WriteAllBytes(Path.Combine(output,"gas-world.png"),texture.EncodeToPNG());
                Check(File.Exists(Path.Combine(output,"gas-world.png")),"rendered scene capture saved");
            }
            catch(Exception error){errors.Add(error.ToString());}
            finally{RenderTexture.active=previous;target.Release();Destroy(target);Destroy(texture);}
        }
        private void OnLog(string message,string trace,LogType type)
        {if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)errors.Add(message+"\n"+trace);}
        private void Finish()
        {
            Application.logMessageReceived-=OnLog;
            File.WriteAllText(Path.Combine(output,"runtime-result.json"),JsonUtility.ToJson(new Result{passed=errors.Count==0,checks=results.Count,results=results.ToArray(),errors=errors.ToArray()},true));
            Application.Quit(errors.Count==0?0:1);
        }
    }
}
