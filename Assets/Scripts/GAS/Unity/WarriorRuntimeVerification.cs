using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed class WarriorRuntimeVerification:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public int checks;public string[] results,errors;}
        private readonly List<string> results=new List<string>(),errors=new List<string>();
        private string output;private bool finished;private float deadline;
        private AbilitySystemComponent actor;private WarriorCombatController combat;private PlayerProgression progress;private List<AbilitySystemComponent> targets;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-warrior-verify");if(index<0)return;
            var test=new GameObject("Warrior integration verification").AddComponent<WarriorRuntimeVerification>();test.output=index+1<args.Length?args[index+1]:Path.Combine(Application.persistentDataPath,"WarriorVerification");test.deadline=Time.realtimeSinceStartup+360;test.StartCoroutine(test.Run());
        }
        private void Check(bool value,string text){results.Add((value?"PASS ":"FAIL ")+text);if(!value)errors.Add(text);Debug.Log("[WARRIOR VERIFY] "+results[results.Count-1]);}
        private void Update(){if(!finished&&Time.realtimeSinceStartup>deadline){errors.Add("Timed out");Finish();}}
        private void Ready()
        {
            foreach(WarriorAction action in Enum.GetValues(typeof(WarriorAction)))actor.Model.SetCooldownRemaining(WarriorRules.Id(action),0);
            actor.Model.Attributes.SetBase("CritChance",0);actor.Model.Attributes.SetBase("HealthRegen",0);
        }
        private void ResetBuild()
        {
            combat.CancelCharge();progress.SetDebugLevel(1);actor.Model.RemoveEffectsWithTag("Buff");actor.ResetVitals();Ready();
            actor.Model.Attributes.SetBase("AttackSpeed",1);var animation=actor.GetComponent<PlayerCombatAnimator>();if(animation)animation.ClearAll();
        }
        private void Rank(WarriorCard card,int rank=-1){if(rank<0)rank=WarriorCards.MaxRank(card);for(int i=0;i<rank;i++)Check(progress.DebugUpgrade(card),"upgrade "+card+" rank "+(i+1));Ready();}
        private void Probes()
        {foreach(var target in targets){target.trainingDummy=true;target.experienceReward=0;target.Model.Attributes.SetBase("MaxHealth",10000);target.Model.Attributes.SetBase("Health",10000);Place(target,new Vector3(30,0.8f,30));}}
        private IEnumerator Run()
        {
            Directory.CreateDirectory(output);Application.logMessageReceived+=Log;yield return null;yield return null;
            actor=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);combat=actor?actor.GetComponent<WarriorCombatController>():null;progress=actor?actor.GetComponent<PlayerProgression>():null;
            Check(actor&&combat&&progress,"warrior and capped progression installed");if(!actor||!combat||!progress){Finish();yield break;}
            actor.GetComponent<GASPlayerInput>().enabled=false;actor.GetComponent<PlayerController25D>().enabled=false;
            var waves=FindAnyObjectByType<EnemyWaveDirector>();waves.autoTick=false;waves.specialEncounters=false;waves.ClearEnemies();
            var woodland=FindAnyObjectByType<WoodlandEnvironment>();if(woodland){woodland.streaming=false;woodland.SetFixtureHidden(true);}yield return null;
            FindAnyObjectByType<GASDemoBootstrap>().CreateTrainingTargets();targets=AbilitySystemComponent.Actors.FindAll(a=>a&&!a.isPlayer);Probes();Ready();
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-elite-combat-verify-only")>=0){yield return EliteCombatVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));Finish();yield break;}
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-elite-pair-verify-only")>=0){yield return ElitePairVerification.Run(actor,progress,waves,Check,name=>Capture(name));Finish();yield break;}if(Array.IndexOf(Environment.GetCommandLineArgs(),"-encounter-balance-verify-only")>=0){yield return EncounterBalanceVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));Finish();yield break;}if(Array.IndexOf(Environment.GetCommandLineArgs(),"-pacing-verify-only")>=0){yield return TimePacingRuntimeVerification.Run(actor,progress,waves,Check);yield return GrowthRevisionVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));Finish();yield break;}if(Array.IndexOf(Environment.GetCommandLineArgs(),"-screen-ring-verify-only")>=0){yield return ScreenRingVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));Finish();yield break;}if(Array.IndexOf(Environment.GetCommandLineArgs(),"-buff-verify-only")>=0){yield return CrossSkillBuffVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));Finish();yield break;}if(Array.IndexOf(Environment.GetCommandLineArgs(),"-growth-verify-only")>=0){yield return GrowthRevisionVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return HudRuntimeVerification.Run(actor,combat,progress,Check,(name,w,h)=>{Capture(name,false,w,h);});Finish();yield break;}if(Array.IndexOf(Environment.GetCommandLineArgs(),"-barrier-verify-only")>=0){yield return BarrierPresentationVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));Finish();yield break;}if(Array.IndexOf(Environment.GetCommandLineArgs(),"-guard-verify-only")>=0){yield return WindGuardRuntimeVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));Finish();yield break;}if(Array.IndexOf(Environment.GetCommandLineArgs(),"-special-verify-only")>=0){yield return SpecialRuntimeVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));Finish();yield break;}if(Array.IndexOf(Environment.GetCommandLineArgs(),"-boss-flow-verify-only")>=0)
            {yield return BossFlowVerification.Run(actor,progress,waves,Check,name=>Capture(name));Finish();yield break;}
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-siege-verify-only")>=0)
            {yield return SiegeRuntimeVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));Finish();yield break;}
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-encounter-verify-only")>=0)
            {yield return EncounterRuntimeVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));Finish();yield break;}
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-presentation-verify-only")>=0)
            {
                if(woodland)woodland.SetFixtureHidden(false);
                yield return EncounterRuntimeVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return SiegeRuntimeVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return BossFlowVerification.Run(actor,progress,waves,Check,name=>Capture(name));yield return InkVFXVerification.Run(actor,combat,progress,waves,Check,name=>{Capture(name);});
                yield return PresentationVerification.Run(actor,Check,name=>Capture(name,true));
                yield return AudioPlaybackVerification.Run(actor,Check);
                yield return HudRuntimeVerification.Run(actor,combat,progress,Check,(name,w,h)=>{Capture(name,false,w,h);});yield return SpecialRuntimeVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return WindGuardRuntimeVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return BarrierPresentationVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return CrossSkillBuffVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return ScreenRingVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return GrowthRevisionVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return TimePacingRuntimeVerification.Run(actor,progress,waves,Check);yield return EncounterBalanceVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return ElitePairVerification.Run(actor,progress,waves,Check,name=>Capture(name));yield return EliteCombatVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));
                Finish();yield break;
            }
            Check(actor.Model.Abilities.Count==7&&Array.TrueForAll(actor.abilities,a=>a.executionKind==AbilityExecutionKind.Warrior),"exactly seven new actions granted without old passive heal");
            Check(combat.SelectedSkill==1,"starts in skill one");
            actor.Model.Attributes.SetBase("Health",100);
            Check(combat.TrySpecial(Vector3.right),"skill one special activates");
            Check(Mathf.Abs(actor.Model.Attributes.Get("Health")-50)<0.01f,"rage costs half current health");
            Check(actor.Model.Attributes.Get("MoveSpeed")>=6.7f&&actor.Model.Attributes.Get("AttackSpeed")>=2&&actor.Model.Attributes.Get("Lifesteal")>=0.3f,"rage grants large speed attack-speed and lifesteal bonuses");
            Place(targets[0],actor.transform.position+new Vector3(1.4f,0.77f,0));Physics.SyncTransforms();
            Check(combat.TryPrimary(Vector3.right),"left attack available during special cooldown");
            Check(Mathf.Abs(actor.Model.Attributes.Get("Health")-59)<0.1f,"actual dealt damage restores life through lifesteal");
            Check(!combat.TryPrimary(Vector3.right)&&!combat.TrySpecial(Vector3.right),"both mouse actions respect independent cooldowns");
            combat.SelectSkill(2);
            Check(actor.Model.Tags.Has("Buff.Warrior.Rage")&&actor.Model.Attributes.Get("AttackSpeed")>=2,"rage persists after switching mode");
            Check(combat.Remaining(WarriorAction.Rage)>0,"switch does not reset right cooldown");
            actor.Model.RemoveEffectsWithTag("Buff");Ready();combat.SelectSkill(1);Probes();Place(targets[0],actor.transform.position+new Vector3(3.5f,0.77f,0));Physics.SyncTransforms();
            int winds=combat.TornadoCount;
            for(int i=0;i<3;i++){actor.Model.SetCooldownRemaining(WarriorRules.Id(WarriorAction.Blade),0);combat.TryPrimary(Vector3.right);}
            Check(combat.TornadoCount==winds+1,"each third successful slash creates one forward whirlwind");
            yield return new WaitForSecondsRealtime(0.4f);
            Check(targets[0].Model.Attributes.Get("Health")<10000&&targets[0].Model.Tags.Has("State.Airborne"),"whirlwind damages and applies airborne control");
            Check(targets[0].transform.position.y>0.95f,"knockup visibly lifts AI");
            Capture("whirlwind.png");yield return new WaitForSecondsRealtime(0.6f);
            ResetBuild();Rank(WarriorCard.BladeDirections);combat.SelectSkill(1);Probes();
            Place(targets[0],actor.transform.position+new Vector3(1.4f,0.77f,0));Place(targets[1],actor.transform.position+new Vector3(-1.4f,0.77f,0));Physics.SyncTransforms();
            combat.TryPrimary(Vector3.right);
            Check(targets[0].Model.Attributes.Get("Health")<10000&&targets[1].Model.Attributes.Get("Health")<10000,"multi-direction card covers additional directions");
            Check(Mathf.Abs(targets[0].Model.Attributes.Get("Health")-9970)<0.1f,"multi-direction cast deduplicates each target");
            yield return new WaitForSecondsRealtime(0.16f);
            ResetBuild();Rank(WarriorCard.ArcDamage);Rank(WarriorCard.Charge);Probes();combat.SelectSkill(2);
            Place(targets[0],actor.transform.position+new Vector3(2,0.77f,0));Place(targets[1],actor.transform.position+new Vector3(2,0.77f,0.7f));Physics.SyncTransforms();
            float move=actor.Model.Attributes.Get("MoveSpeed");
            Check(combat.TrySpecial(Vector3.right)&&combat.IsCharging,"skill two right starts charging");
            Check(actor.Model.Attributes.Get("MoveSpeed")<move*0.5f,"charge slows movement");
            Check(!combat.TryPrimary(Vector3.right),"normal cast blocked while charging");
            yield return new WaitForSecondsRealtime(WarriorRules.ChargeTime(progress.Book)+0.06f);
            Check(combat.ChargeFraction>=0.999f,"charge card reaches full faster");
            Check(combat.ReleaseCharge(),"releasing right fires charged slash");
            Check(targets[0].Model.Tags.Has("Debuff.Bleeding")&&targets[1].Model.Tags.Has("Debuff.Bleeding"),"full charge applies persistent bleed to hit enemies");
            Check(targets[0].Model.Attributes.Get("Health")<9500,"charged damage includes arc and charge upgrade ranks");
            Check(combat.Remaining(WarriorAction.ChargedArc)<combat.Cooldown(WarriorAction.ChargedArc)-0.8f,"multiple hit enemies refund charged cooldown");
            Check(Mathf.Abs(actor.Model.Attributes.Get("MoveSpeed")-move)<0.01f,"release restores charge movement");
            Capture("charged-arc.png");
            combat.SelectSkill(3);float bleedingHealth=targets[0].Model.Attributes.Get("Health");
            yield return new WaitForSecondsRealtime(0.56f);
            Check(targets[0].Model.Attributes.Get("Health")<bleedingHealth&&targets[0].Model.Tags.Has("Debuff.Bleeding"),"bleed continues after switching to another mode");
            Ready();combat.SelectSkill(2);combat.TrySpecial(Vector3.right);combat.SelectSkill(1);
            Check(!combat.IsCharging&&!actor.Model.Tags.Has("State.Charging")&&Mathf.Abs(actor.Model.Attributes.Get("MoveSpeed")-4)<0.01f,"switch cancels unfinished charge without leaving movement penalty");
            foreach(var bleed in FindObjectsByType<WarriorBleed>())Destroy(bleed);yield return null;
            ResetBuild();Rank(WarriorCard.DashCooldown);Rank(WarriorCard.Invulnerability);Probes();Place(actor,new Vector3(0,0.03f,0));combat.SelectSkill(3);
            Check(Mathf.Abs(combat.Cooldown(WarriorAction.Dash)-.825f)<0.01f,"max dash cooldown card reduces displacement cooldown by a quarter");
            Check(combat.TrySpecial(Vector3.right)&&actor.Model.Tags.Has("State.Invulnerable"),"skill three right grants invulnerability");
            Check(actor.GetComponent<UnitPhasing>()&&actor.GetComponent<UnitPhasing>().Active,"skill three special also grants brief unit phasing");
            combat.SelectSkill(1);float hp=actor.Model.Attributes.Get("Health");
            DamageExecution.Apply(targets[0].Model,actor.Model,100);
            Check(actor.Model.Attributes.Get("Health")==hp&&actor.Model.Tags.Has("State.Invulnerable"),"invulnerability persists across mode switch and blocks actual damage");
            actor.Model.Tick(5);Check(!actor.Model.Tags.Has("State.Invulnerable"),"upgraded invulnerability expires cleanly");
            combat.SelectSkill(3);Ready();actor.Model.Attributes.SetBase("Shield",0);
            Place(targets[0],new Vector3(3.5f,0.8f,0));Place(targets[1],new Vector3(3.5f,0.8f,0.9f));Physics.SyncTransforms();var before=actor.transform.position;
            Check(combat.TryPrimary(Vector3.right),"skill three left starts displacement");
            yield return new WaitForSecondsRealtime(0.25f);
            Check(Vector3.Distance(before,actor.transform.position)>2,"displacement moves character controller");
            Check(targets[0].Model.Attributes.Get("Health")<9900&&targets[0].Model.Tags.Has("State.Airborne"),"landing AOE damages and knocks up units");
            Check(actor.Model.Attributes.Get("Shield")==0&&combat.WindGuardReduction>=.159f,"max dash card grants short damage reduction per hit without creating a shield");
            Capture("dash-blast.png");yield return new WaitForSecondsRealtime(0.8f);
            ResetBuild();Rank(WarriorCard.UltimateDamage);Rank(WarriorCard.UltimateBuff);Probes();Place(actor,new Vector3(0,0.03f,0));combat.SelectSkill(2);
            Place(targets[0],new Vector3(2,0.8f,0));Place(targets[1],new Vector3(-2,0.8f,0));Physics.SyncTransforms();
            combat.TrySpecial(Vector3.right);float attack=actor.Model.Attributes.Get("Attack"),armor=actor.Model.Attributes.Get("Armor"),max=actor.Model.Attributes.Get("MaxHealth");
            int count=combat.UltimateWaves;
            Check(combat.TryUltimate()&&combat.IsCharging,"ultimate is independent of selected mode and charging");
            Check(actor.Model.Attributes.Get("Attack")>attack&&actor.Model.Attributes.Get("Armor")>armor&&actor.Model.Attributes.Get("MaxHealth")>max,"ultimate card buffs multiple real attributes");
            yield return new WaitForSecondsRealtime(0.27f);
            Check(combat.UltimateWaves==count+2,"max ultimate damage card releases two rings");
            Check(targets[0].Model.Attributes.Get("Health")<9000&&targets[1].Model.Attributes.Get("Health")<9000,"ultimate deals massive 360-degree damage");
            Capture("ultimate.png");combat.CancelCharge();
            for(int mode=1;mode<=3;mode++){combat.SelectSkill(mode);actor.Model.SetCooldownRemaining(WarriorRules.Id(WarriorAction.Ultimate),0);Check(combat.TryUltimate(),"ultimate available from mode "+mode);}
            yield return new WaitForSecondsRealtime(0.4f);
            ResetBuild();Rank(WarriorCard.MoveSpeed,1);Rank(WarriorCard.Regeneration,1);Rank(WarriorCard.MaxHealth,1);Rank(WarriorCard.Armor,1);Rank(WarriorCard.Attack,1);
            Check(!progress.DebugUpgrade(WarriorCard.Lifesteal)&&progress.Book.BasicSlots==5,"runtime rejects sixth basic stat slot");
            Check(actor.Model.Attributes.Get("MaxHealth")==145&&actor.Model.Attributes.Get("Armor")==14&&actor.Model.Attributes.Get("Attack")==20,"basic cards modify actual max-health defense and attack");
            progress.ApplyBuild();actor.Model.Attributes.SetBase("CritChance",0);actor.Model.Attributes.SetBase("Health",50);yield return new WaitForSecondsRealtime(0.56f);
            Check(actor.Model.Attributes.Get("Health")>50.8f,"health regeneration restores health over time");
            ResetBuild();Probes();actor.Model.Attributes.SetBase("Lifesteal",0.2f);actor.Model.Attributes.SetBase("CritChance",0.5f);actor.Model.Attributes.SetBase("CritDamage",2);actor.Model.Attributes.SetBase("Health",50);
            WarriorDamage.Deal(actor,targets[0],20,true,0);
            Check(Mathf.Abs(targets[0].Model.Attributes.Get("Health")-9960)<0.1f&&Mathf.Abs(actor.Model.Attributes.Get("Health")-58)<0.1f,"critical damage and lifesteal use effective dealt health");
            ResetBuild();progress.AddExperience(progress.State.ExperienceNeeded);yield return new WaitForSecondsRealtime(0.08f);
            var ui=FindAnyObjectByType<UpgradeSelectionUI>();
            Check(PlayerProgression.ChoiceOpen&&Time.timeScale==0&&ui.Visible,"experience opens redesigned choice UI");
            Check(progress.Offers.Length==3&&Array.TrueForAll(progress.Offers,progress.Book.CanUpgrade),"UI offers valid new stat and skill cards");
            Check(!combat.TryUltimate(),"upgrade modal gates combat");
            Capture("warrior-upgrades.png");
            var pointer=new PointerEventData(EventSystem.current);pointer.position=RectTransformUtility.WorldToScreenPoint(Camera.main,ui.GetButton(0).transform.position);
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
            Check(hits.Exists(hit=>hit.gameObject==ui.GetButton(0).gameObject||hit.gameObject.transform.IsChildOf(ui.GetButton(0).transform)),"new cards have working UI raycasts");
            int pending=progress.State.PendingChoices;
            Check(ui.Select(0)&&progress.State.PendingChoices==pending-1,"selecting an offer spends exactly one point");
            while(progress.State.PendingChoices>0)ui.Select(0);
            Check(!PlayerProgression.ChoiceOpen&&Time.timeScale==1,"queued selections resume world");
            yield return VerifyFeedbackAndPhasing();
            yield return VerifyInjuryAndBalance();
            foreach(var target in targets)if(target)Destroy(target.gameObject);yield return null;
            waves.SpawnBatch();bool outside=true;var planes=GeometryUtility.CalculateFrustumPlanes(Camera.main);foreach(var enemy in waves.Enemies)outside&=!GeometryUtility.TestPlanesAABB(planes,enemy.GetComponent<Renderer>().bounds);
            Check(outside&&waves.AliveCount==3,"off-screen survival spawning retained");
            waves.ClearEnemies();yield return null;float clock=waves.Elapsed;waves.Tick(60);
            Check(waves.Elapsed>=clock+59.99f&&waves.Difficulty.Batch==5&&waves.AliveCount==5,"survival difficulty and growing batch retained");
            var monster=waves.Enemies[0].actor;DamageExecution.Apply(actor.Model,monster.Model,100000);
            Check(ExperienceOrb.Active.Count>0,"new skill system retains monster experience drops");
            yield return VerifyEnemyFeedbackAndRanged(waves);
            yield return VerifySelectedEnemyAnimation(waves);
            yield return VerifyPlayerSkillActions(waves);
            yield return VerifyWoodland(waves);
            yield return EncounterRuntimeVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return SiegeRuntimeVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return BossFlowVerification.Run(actor,progress,waves,Check,name=>Capture(name));yield return InkVFXVerification.Run(actor,combat,progress,waves,Check,name=>{Capture(name);});
            yield return PresentationVerification.Run(actor,Check,name=>Capture(name,true));
                yield return AudioPlaybackVerification.Run(actor,Check);
                yield return HudRuntimeVerification.Run(actor,combat,progress,Check,(name,w,h)=>{Capture(name,false,w,h);});yield return SpecialRuntimeVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return WindGuardRuntimeVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return BarrierPresentationVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return CrossSkillBuffVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return ScreenRingVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return GrowthRevisionVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return TimePacingRuntimeVerification.Run(actor,progress,waves,Check);yield return EncounterBalanceVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));yield return ElitePairVerification.Run(actor,progress,waves,Check,name=>Capture(name));yield return EliteCombatVerification.Run(actor,combat,progress,waves,Check,name=>Capture(name));
            Finish();
        }

        private IEnumerator VerifyFeedbackAndPhasing()
        {
            ResetBuild(); Probes();
            foreach(var wind in FindObjectsByType<WarriorTornado>()) Destroy(wind.gameObject);
            yield return new WaitForSecondsRealtime(1.1f);
            Place(actor,new Vector3(0,0.03f,0));
            Place(targets[0],new Vector3(2,0.8f,0));
            Physics.SyncTransforms();
            WarriorDamage.Deal(actor,targets[0],20,true,1);
            var numbers=FindAnyObjectByType<CombatTextPresenter>();
            Check(numbers&&numbers.LastLabel&&numbers.LastLabel.fontSize>=30,"normal damage has a readable screen-space font");
            var normal=numbers.LastLabel;
            Check(normal.GetComponent<UnityEngine.UI.Outline>()&&normal.fontStyle==FontStyle.Bold&&!normal.raycastTarget,"damage text is bold outlined and cannot intercept clicks");
            var textCanvas=numbers.GetComponent<Canvas>();
            Check(textCanvas.renderMode==RenderMode.ScreenSpaceCamera&&!numbers.GetComponent<UnityEngine.UI.GraphicRaycaster>(),"combat glyphs use camera-space UI without raycast input");
            var shake=Camera.main.GetComponent<CombatCameraShake>();
            Check(!shake||shake.Remaining==0,"ordinary hits do not shake the camera");
            actor.Model.Attributes.SetBase("CritChance",1);actor.Model.Attributes.SetBase("CritDamage",2);
            int before=numbers.TotalSpawned;
            Vector3 cameraRest=Camera.main.transform.position;
            WarriorDamage.Deal(actor,targets[0],20,true,0);
            shake=Camera.main.GetComponent<CombatCameraShake>();
            Check(numbers.TotalSpawned==before+1&&numbers.LastLabel.text=="-40!","critical hit emits one actual damage number instead of a duplicate CRIT label");
            Check(numbers.LastLabel.fontSize>=normal.fontSize*1.5f&&numbers.LastLabel.transform.localScale.x>1.5f,"critical damage is larger and starts an exaggerated pop animation");
            Check(numbers.LastLabel.color.r>0.9f&&numbers.LastLabel.color.g>0.7f&&numbers.LastLabel.color.b<0.3f,"critical damage has a high-contrast gold color");
            Check(shake&&shake.Remaining>0,"player critical hit triggers a camera impulse");
            yield return new WaitForSecondsRealtime(0.04f);
            yield return new WaitForEndOfFrame();
            Check(shake.AppliedOffset.sqrMagnitude>0.000001f&&shake.AppliedOffset.magnitude<0.23f,"critical camera shake produces a bounded visible offset");
            Capture("clear-critical-numbers.png");
            for(int i=0;i<6;i++)WarriorDamage.Deal(actor,targets[0],1,true,0);
            Check(shake.Remaining<=0.21f,"many simultaneous criticals cannot stack unbounded shake duration");
            Time.timeScale=0;
            yield return new WaitForSecondsRealtime(0.05f);
            Check(shake.AppliedOffset==Vector3.zero,"pausing removes active camera jitter");
            Time.timeScale=1;
            yield return new WaitForSecondsRealtime(0.3f);
            Check(shake.AppliedOffset==Vector3.zero&&Vector3.Distance(cameraRest,Camera.main.transform.position)<0.0001f,"shake restores the exact follow-camera position without drift");

            ResetBuild();Probes();Place(actor,new Vector3(0,0.03f,0));
            Place(targets[0],new Vector3(1.2f,0.8f,0));Physics.SyncTransforms();
            var body=actor.GetComponent<CharacterController>();
            var enemyBody=targets[0].GetComponent<CharacterController>();
            body.Move(Vector3.right*3);
            Check(actor.transform.position.x<1.1f,"enemy unit body blocks ordinary movement before phasing");
            Place(actor,new Vector3(0,0.03f,0));Physics.SyncTransforms();
            var previouslyIgnored=targets[1].GetComponent<CharacterController>();
            bool prior=Physics.GetIgnoreCollision(body,previouslyIgnored);
            Physics.IgnoreCollision(body,previouslyIgnored,true);
            combat.SelectSkill(3);Ready();actor.Model.Attributes.SetBase("Shield",0);
            Check(combat.TryPrimary(Vector3.right),"skill three starts the collision-phasing dash");
            var phase=actor.GetComponent<UnitPhasing>();
            Check(phase&&phase.Active&&body.enabled&&Physics.GetIgnoreCollision(body,enemyBody),"dash ignores enemy-body pairs immediately while keeping its controller enabled");
            combat.SelectSkill(1);
            Check(phase.Active,"unit phasing survives skill-mode switching");
            float health=actor.Model.Attributes.Get("Health");
            DamageExecution.Apply(targets[0].Model,actor.Model,10);
            Check(actor.Model.Attributes.Get("Health")<health&&!actor.Model.Tags.Has("State.Invulnerable"),"unit phasing does not grant unintended damage immunity");
            var newcomer=GameObject.CreatePrimitive(PrimitiveType.Capsule);newcomer.name="Phase spawn probe";
            newcomer.transform.position=new Vector3(12,1,12);
            var newcomerActor=newcomer.AddComponent<AbilitySystemComponent>();
            newcomerActor.Initialize(actor.attributeSet,Array.Empty<GameplayAbilityAsset>(),false,true);
            newcomerActor.experienceReward=0;
            Check(Physics.GetIgnoreCollision(body,newcomer.GetComponent<Collider>()),"newly spawned units are phased before their first movement");
            yield return new WaitForSecondsRealtime(0.25f);
            Check(actor.transform.position.x>3.1f&&phase.Active,"dash passes through an actual enemy and retains phasing briefly after landing");

            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Phase wall probe";
            wall.transform.position=new Vector3(5,1,0);wall.transform.localScale=new Vector3(1,2,4);
            Physics.SyncTransforms();
            Check(!Physics.GetIgnoreCollision(body,wall.GetComponent<Collider>()),"unit phasing never ignores the world-wall collider");
            body.Move(Vector3.right*5);
            Check(actor.transform.position.x<4.3f,"actual movement still collides with walls during unit phasing");
            yield return new WaitForSecondsRealtime(0.6f);
            Check(!phase.Active&&!Physics.GetIgnoreCollision(body,enemyBody)&&!Physics.GetIgnoreCollision(body,newcomer.GetComponent<Collider>()),"expiry restores old and newly spawned enemy collisions");
            Check(Physics.GetIgnoreCollision(body,previouslyIgnored),"expiry preserves a pair that was already ignored before the skill");
            Physics.IgnoreCollision(body,previouslyIgnored,prior);
            var oldLift=targets[0].GetComponent<WarriorAirborne>();if(oldLift)Destroy(oldLift);yield return null;
            Place(targets[0],new Vector3(1.2f,0.8f,0));Place(actor,new Vector3(0,0.03f,0));Physics.SyncTransforms();body.Move(Vector3.right*3);
            Check(actor.transform.position.x<1.1f,"enemy bodies physically block movement again after expiry");
            UnitPhasing.Begin(actor);phase.enabled=false;
            Check(!Physics.GetIgnoreCollision(body,enemyBody)&&!actor.Model.Tags.Has("State.UnitPhasing"),"disabling phasing restores collision and removes its state");
            UnitPhasing.Begin(actor);DamageExecution.Apply(targets[0].Model,actor.Model,100000);
            yield return null;yield return null;
            Check(!phase.Active&&!Physics.GetIgnoreCollision(body,enemyBody),"death restores ignored collisions without waiting for duration");
            actor.ResetVitals();Destroy(wall);Destroy(newcomer);yield return null;

            ResetBuild();Rank(WarriorCard.BladeDirections);combat.SelectSkill(1);Probes();
            Place(actor,new Vector3(0,0.03f,0));Place(targets[0],new Vector3(4,0.8f,0));Place(targets[1],new Vector3(-4,0.8f,0));Physics.SyncTransforms();
            int winds=combat.TornadoCount;
            for(int i=0;i<3;i++){actor.Model.SetCooldownRemaining(WarriorRules.Id(WarriorAction.Blade),0);combat.TryPrimary(Vector3.right);}
            Check(combat.TornadoCount==winds+8,"third slash emits one whirlwind for each of all eight merged-route directions");
            yield return new WaitForSecondsRealtime(0.36f);
            Check(targets[0].Model.Attributes.Get("Health")<10000&&targets[1].Model.Attributes.Get("Health")<10000,"multi-direction whirlwinds damage both front and rear enemies");
            Check(targets[0].Model.Tags.Has("State.Airborne")&&targets[1].Model.Tags.Has("State.Airborne"),"each directional whirlwind also applies real airborne control");
            Capture("multi-direction-whirlwinds.png");
            yield return new WaitForSecondsRealtime(0.8f);
        }


        private IEnumerator VerifyInjuryAndBalance()
        {
            foreach(var lift in FindObjectsByType<WarriorAirborne>())Destroy(lift);
            yield return null;
            ResetBuild();Probes();Place(actor,new Vector3(0,0.03f,0));actor.Model.Attributes.SetBase("Shield",0);
            yield return new WaitForSecondsRealtime(0.6f);
            var feedback=actor.GetComponent<PlayerDamageFeedback>();
            Check(feedback&&feedback.Border&&!feedback.Border.enabled,"player injury presentation installed and hidden at healthy life");
            var healthy=Capture("healthy-reference.png",true);
            int hits=feedback.HitCount;
            DamageExecution.Apply(targets[0].Model,actor.Model,18);
            Check(feedback.HitCount==hits+1&&feedback.FlashIntensity>0.9f,"a real incoming hit immediately flashes the character red");
            Renderer paper=null;foreach(var part in actor.GetComponentsInChildren<Renderer>())if(part.enabled&&part.sharedMaterial&&part.sharedMaterial.HasProperty("_HitFlash")){paper=part;break;}
            var block=new MaterialPropertyBlock();if(paper)paper.GetPropertyBlock(block);
            Check(paper&&block.GetFloat("_HitFlash")>0.9f&&Mathf.Abs(paper.sharedMaterial.GetFloat("_HitFlash"))<0.001f,"red flash uses a renderer override without changing the shared character material");
            Capture("red-hurt-flash.png");
            yield return new WaitForSecondsRealtime(0.5f);
            if(paper)paper.GetPropertyBlock(block);
            Check(feedback.FlashIntensity==0&&block.GetFloat("_HitFlash")==0,"hit flash expires and restores the original artwork tint");

            actor.Model.Attributes.SetBase("Health",20);
            yield return new WaitForSecondsRealtime(0.4f);
            Check(feedback.LowHealthSeverity>0.65f&&feedback.Border.enabled,"low life enables the black-red screen border");
            Check(!feedback.Border.raycastTarget&&!feedback.Border.GetComponentInParent<UnityEngine.UI.GraphicRaycaster>(),"low-health overlay cannot block mouse attacks or card input");
            var low=Capture("low-health-border.png",true);
            if(healthy!=null&&low!=null)
            {
                int edge=450*1440+20,red=450*1440+110,center=220*1440+720;
                Check(low[edge].g<healthy[edge].g*0.7f&&low[edge].b<healthy[edge].b*0.7f,"rendered low-health border visibly darkens the screen edge");
                Check(low[red].r-low[red].g>healthy[red].r-healthy[red].g+0.04f,"rendered inner border adds a distinct blood-red tint");
                Check(Mathf.Abs(low[center].r-healthy[center].r)+Mathf.Abs(low[center].g-healthy[center].g)+Mathf.Abs(low[center].b-healthy[center].b)<0.03f,"low-health effect keeps the central play area clear");
            }
            actor.Model.Attributes.SetBase("Health",7);yield return new WaitForSecondsRealtime(0.2f);
            Check(feedback.LowHealthSeverity>0.9f,"critical life strengthens the border");
            actor.Model.Attributes.SetBase("Health",120);yield return new WaitForSecondsRealtime(0.4f);
            Check(feedback.LowHealthSeverity==0&&!feedback.Border.enabled,"healing removes the low-health border");
            Ready();combat.SelectSkill(1);hits=feedback.HitCount;combat.TrySpecial(Vector3.right);
            Check(feedback.HitCount==hits&&feedback.FlashIntensity==0,"rage''s health cost does not masquerade as an enemy hit");
            actor.Model.RemoveEffectsWithTag("Buff");actor.ResetVitals();Ready();

            Check(Mathf.Abs(combat.Cooldown(WarriorAction.Blade)-0.75f)<0.001f,"skill one baseline attack interval slowed to 0.75 seconds");
            Check(combat.TryPrimary(Vector3.right)&&!combat.TryPrimary(Vector3.right),"slower basic slash commits and respects cooldown");
            yield return new WaitForSecondsRealtime(0.57f);
            Check(!combat.TryPrimary(Vector3.right),"basic slash no longer fires at the old faster cadence");
            yield return new WaitForSecondsRealtime(0.22f);
            Check(combat.TryPrimary(Vector3.right),"basic slash becomes available at its revised interval");
            Ready();combat.SelectSkill(2);
            Check(combat.TryPrimary(Vector3.right)&&combat.Remaining(WarriorAction.Arc)>1.45&&combat.Remaining(WarriorAction.Arc)<=1.5,"arc left commits the requested 1.5-second cooldown");
            yield return new WaitForSecondsRealtime(1.55f);
            Check(combat.TryPrimary(Vector3.right),"arc left is genuinely usable again after 1.5 seconds");

            ResetBuild();Probes();Place(actor,new Vector3(0,0.03f,0));combat.SelectSkill(3);
            Place(targets[0],new Vector3(3.5f,0.8f,2.2f));Place(targets[1],new Vector3(3.5f,0.8f,3.8f));Physics.SyncTransforms();
            combat.TryPrimary(Vector3.right);yield return new WaitForSecondsRealtime(0.25f);
            Check(targets[0].Model.Attributes.Get("Health")<10000&&targets[0].Model.Tags.Has("State.Airborne"),"larger baseline dash blast damages and knocks up an enemy 2.2m from landing");
            Check(targets[1].Model.Attributes.Get("Health")==10000,"dash blast still excludes targets beyond its enlarged boundary");
            Check(Array.Exists(FindObjectsByType<WarriorRingEffect>(),ring=>!ring.Ultimate&&Mathf.Abs(ring.Radius-3f)<0.001f),"dash visual matches its three-metre damage and knockup radius");
            Capture("larger-dash-blast.png");yield return new WaitForSecondsRealtime(0.85f);

            ResetBuild();Rank(WarriorCard.DashBlast);Probes();Place(actor,new Vector3(0,0.03f,0));combat.SelectSkill(3);
            Place(targets[0],new Vector3(3.5f,0.8f,4.7f));Physics.SyncTransforms();combat.TryPrimary(Vector3.right);
            yield return new WaitForSecondsRealtime(0.25f);
            Check(targets[0].Model.Attributes.Get("Health")<10000&&targets[0].Model.Tags.Has("State.Airborne"),"max dash blast card scales the enlarged radius up to six metres");
            yield return new WaitForSecondsRealtime(0.85f);

            ResetBuild();Probes();Place(actor,new Vector3(0,0.03f,0));
            Place(targets[0],new Vector3(6.8f,0.8f,0));Place(targets[1],new Vector3(-6.8f,0.8f,0));Place(targets[2],new Vector3(0,0.8f,8.1f));Physics.SyncTransforms();
            combat.TryUltimate();
            Check(targets[0].Model.Attributes.Get("Health")<10000&&targets[1].Model.Attributes.Get("Health")<10000,"ultimate now damages both sides at 6.8m beyond its old radius");
            Check(targets[2].Model.Attributes.Get("Health")==10000,"ultimate keeps a bounded 7.5m damage radius");
            Check(Array.Exists(FindObjectsByType<WarriorRingEffect>(),ring=>ring.Ultimate&&Mathf.Abs(ring.Radius-7.5f)<0.001f&&ring.Duration>=0.6f),"ultimate visual uses its enlarged radius and longer impact duration");
            yield return new WaitForSecondsRealtime(0.18f);Capture("expanded-ultimate.png");
            yield return new WaitForSecondsRealtime(0.7f);
            ResetBuild();Probes();Place(actor,new Vector3(0,.03f,0));combat.SelectSkill(1);Place(targets[0],new Vector3(3,.8f,0));Place(targets[1],new Vector3(4.1f,.8f,0));Place(targets[2],new Vector3(-2.8f,.8f,0));Physics.SyncTransforms();
            Check(Mathf.Abs(WarriorRules.BladeReach(combat.Book)-3.2f)<.001f,"skill one unupgraded reach is now 3.2 metres");combat.TryPrimary(Vector3.right);Check(targets[0].Model.Attributes.Get("Health")<10000&&targets[1].Model.Attributes.Get("Health")==10000&&targets[2].Model.Attributes.Get("Health")==10000,"longer baseline blade hits a three-metre target while retaining front-only and range limits");
            ResetBuild();Probes();Place(actor,new Vector3(0,.03f,0));combat.SelectSkill(3);Place(targets[0],new Vector3(3.5f,.8f,1.6f));targets[0].Model.Attributes.SetBase("Armor",0);targets[0].Model.Attributes.SetBase("Shield",0);Physics.SyncTransforms();Check(Mathf.Abs(combat.Cooldown(WarriorAction.Dash)-1.1f)<.001f,"skill three baseline dash cooldown is 1.1 seconds");Check(combat.TryPrimary(Vector3.right)&&combat.Remaining(WarriorAction.Dash)>1.0,"real dash activation commits its revised cooldown");yield return new WaitForSecondsRealtime(.25f);Check(Mathf.Abs(10000-targets[0].Model.Attributes.Get("Health")-WarriorRules.DashDamage(combat.Book,combat.Attribute("Attack")))<.05f&&targets[0].Model.Tags.Has("State.Airborne"),"unupgraded dash landing deals the increased attack-scaled damage and retains knockup");Check(combat.TrySpecial(Vector3.right)&&combat.Remaining(WarriorAction.Invulnerability)>9.9,"skill three right action commits its reduced ten-second cooldown");yield return new WaitForSecondsRealtime(.85f);
        }


        private IEnumerator VerifyEnemyFeedbackAndRanged(EnemyWaveDirector waves)
        {
            Check(Array.Exists(new List<WaveEnemy>(waves.Enemies).ToArray(),enemy=>enemy&&enemy.ranged)&&Array.Exists(new List<WaveEnemy>(waves.Enemies).ToArray(),enemy=>enemy&&!enemy.ranged),"automatic survival waves now mix melee hunters and ranged casters");
            waves.ClearEnemies();foreach(var shot in FindObjectsByType<GASProjectile>())Destroy(shot.gameObject);yield return null;
            ResetBuild();Place(actor,new Vector3(0,0.03f,0));actor.Model.Attributes.SetBase("Shield",0);
            var catalog=Resources.Load<GASDemoCatalog>("Gameplay/DemoCatalog");
            Check(catalog.enemyBolt&&catalog.enemyBolt.abilityId==EnemyRangedCombat.AbilityId,"ranged projectile ability is present in the shipped catalog");
            var profile=SurvivalRules.Evaluate(0);
            var victim=waves.CreateEnemy(new Vector3(5,0,0),profile,true);victim.actor.trainingDummy=true;
            var reaction=victim.actor.GetComponent<EnemyHitReaction>();var body=victim.GetComponent<EnemyPaperAnimator>().MainSprite;
            Check(reaction&&body.sharedMaterial.shader.name=="RogueLike25D/EnemyPaper","ranged enemy has the hit/dissolve surface and distinct silhouette");
            Check(victim.actor.Model.Attributes.Get("MaxHealth")==80&&victim.actor.experienceReward==25,"ranged archetype has its intended health and experience reward");
            var origin=victim.transform.position;
            WarriorDamage.Deal(actor,victim.actor,20,true,1);
            var block=new MaterialPropertyBlock();body.GetPropertyBlock(block);
            Check(reaction.FlashAmount>0.9f&&block.GetFloat("_HitFlash")>0.9f,"actual enemy damage immediately flashes every body surface white");
            Capture("enemy-white-hit.png");
            yield return new WaitForSecondsRealtime(0.16f);
            Check(victim.transform.position.x>origin.x+0.1f&&victim.transform.position.x<origin.x+0.4f,"enemy hit applies a bounded light physical knockback away from player");
            Check(reaction.FlashAmount==0,"white hit flash restores the enemy base color");
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Enemy push wall";
            wall.transform.position=victim.transform.position+new Vector3(0.65f,0.2f,0);wall.transform.localScale=new Vector3(0.5f,3,3);Physics.SyncTransforms();
            float beforeWall=victim.transform.position.x;
            WarriorDamage.Deal(actor,victim.actor,5,true,1);yield return new WaitForSecondsRealtime(0.16f);
            Check(victim.transform.position.x<beforeWall+0.15f,"enemy recoil respects a solid wall instead of teleporting through it");
            Destroy(wall);yield return null;
            var beforeBleed=victim.transform.position;
            WarriorDamage.Deal(actor,victim.actor,1,false,null,"Damage.Physical.Bleed");yield return new WaitForSecondsRealtime(0.16f);
            Check(Vector3.Distance(beforeBleed,victim.transform.position)<0.02f&&!victim.actor.Model.Tags.Has("State.HitReact"),"periodic bleed flashes but does not repeatedly push or interrupt enemies");

            WarriorAirborne.Apply(victim.actor,0.8f);yield return new WaitForSecondsRealtime(0.16f);
            int orbs=ExperienceOrb.Active.Count,bursts=FindObjectsByType<EnemyDeathBurst>().Length;
            float airborneY=victim.transform.position.y;WarriorDamage.Deal(actor,victim.actor,100000,true,1);
            Check(reaction.Dying&&reaction.Deaths==1&&!victim.GetComponent<CharacterController>().enabled,"lethal hit starts one dissolve and immediately disables body collision");
            Check(ExperienceOrb.Active.Count==orbs+1,"dissolving enemy drops experience exactly once at death");
            Check(FindObjectsByType<EnemyDeathBurst>().Length==bursts+1,"lethal hit emits a fading fragment burst");
            Check(body.enabled,"dead enemy remains visible briefly so dissolve can be seen");
            yield return new WaitForSecondsRealtime(0.25f);
            Check(reaction.DissolveAmount>0.2f&&reaction.DissolveAmount<0.8f&&body.enabled,"death surface progressively dissolves before disappearing");
            Check(victim.transform.position.y>=airborneY-0.05f,"an airborne death dissolves in place without snapping back to ground");
            Capture("enemy-death-dissolve.png");
            float paused=reaction.DissolveAmount;Time.timeScale=0;yield return new WaitForSecondsRealtime(0.08f);
            Check(reaction.DissolveAmount==paused,"enemy death dissolve pauses with the world");Time.timeScale=1;
            yield return new WaitForSecondsRealtime(0.49f);
            Check(reaction.DissolveAmount>=1&&!body.enabled,"dissolve fully removes the body within its death duration");
            DamageExecution.Apply(actor.Model,victim.actor.Model,100);
            Check(ExperienceOrb.Active.Count==orbs+1&&reaction.Deaths==1,"repeated lethal damage cannot duplicate fragments or experience");
            victim.actor.ResetVitals();yield return null;
            Check(!reaction.Dying&&reaction.DissolveAmount==0&&body.enabled&&victim.GetComponent<CharacterController>().enabled,"revival restores original color scale visibility and collision");
            waves.ClearEnemies();yield return null;

            ResetBuild();actor.Model.Attributes.SetBase("Shield",0);Place(actor,new Vector3(0,0.03f,0));
            var caster=waves.CreateEnemy(new Vector3(8,0,0),profile,true);var ranged=caster.GetComponent<EnemyRangedCombat>();caster.actor.Model.Tick(1);
            yield return null;yield return new WaitForEndOfFrame();
            Check(ranged.CastsStarted==1&&ranged.TelegraphVisible&&caster.actor.Model.Tags.Has("State.Casting"),"live ranged AI starts a visible wind-up toward the player");
            Check(ranged.ShotsFired==0,"ranged monster does not fire before its wind-up finishes");
            Capture("ranged-telegraph.png");
            yield return new WaitForSecondsRealtime(0.1f);
            Place(actor,new Vector3(0,0.03f,3));float dodgeHealth=actor.Model.Attributes.Get("Health");
            yield return new WaitForSecondsRealtime(0.42f);
            Check(ranged.ShotsFired==1,"ranged AI fires a real GAS projectile after the wind-up");
            caster.actor.trainingDummy=true;
            var bullets=FindObjectsByType<GASProjectile>();GASProjectile bullet=null;
            foreach(var shot in bullets)if(shot.Owner==caster.actor)bullet=shot;
            Check(bullet&&bullet.Direction.x<-0.95f&&Mathf.Abs(bullet.Direction.z)<0.01f,"bullet keeps its telegraphed direction instead of homing after a dodge");
            Capture("ranged-bullet.png");
            yield return new WaitForSecondsRealtime(1.45f);
            Check(actor.Model.Attributes.Get("Health")==dodgeHealth,"moving aside during the telegraph avoids the projectile");
            foreach(var shot in FindObjectsByType<GASProjectile>())Destroy(shot.gameObject);
            waves.ClearEnemies();yield return null;

            Place(actor,new Vector3(0,0.03f,0));ResetBuild();actor.Model.Attributes.SetBase("Shield",0);
            caster=waves.CreateEnemy(new Vector3(7,0,0),profile,true);caster.actor.trainingDummy=true;ranged=caster.GetComponent<EnemyRangedCombat>();caster.actor.Model.Tick(1);
            ranged.Tick(actor);yield return new WaitForSecondsRealtime(0.5f);
            Check(ranged.ShotsFired==1,"ranged attack also executes through the granted ability pipeline");
            var feedback=actor.GetComponent<PlayerDamageFeedback>();int playerHits=feedback.HitCount;float health=actor.Model.Attributes.Get("Health");
            Destroy(caster.gameObject);yield return null;
            yield return new WaitForSecondsRealtime(1);
            Check(actor.Model.Attributes.Get("Health")<health&&feedback.HitCount==playerHits+1,"a fired bullet survives its shooter and deals damage with player hit feedback");
            health=actor.Model.Attributes.Get("Health");yield return new WaitForSecondsRealtime(0.2f);
            Check(actor.Model.Attributes.Get("Health")==health,"a bullet is consumed on hit and damages only once");

            ResetBuild();Place(actor,new Vector3(0,0.03f,0));actor.Model.Attributes.SetBase("Shield",0);
            caster=waves.CreateEnemy(new Vector3(7,0,0),profile,true);caster.actor.trainingDummy=true;ranged=caster.GetComponent<EnemyRangedCombat>();caster.actor.Model.Tick(1);
            ranged.Tick(actor);yield return null;WarriorDamage.Deal(actor,caster.actor,1,true,1);
            yield return new WaitForSecondsRealtime(0.5f);
            Check(ranged.ShotsFired==0&&!caster.actor.Model.Tags.Has("State.Casting"),"hitting a caster interrupts its pending shot");

            wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Projectile cover";
            wall.transform.position=new Vector3(3.5f,1.5f,0);wall.transform.localScale=new Vector3(0.5f,3,3);Physics.SyncTransforms();
            caster.actor.Model.SetCooldownRemaining(EnemyRangedCombat.AbilityId,0);
            int starts=ranged.CastsStarted;ranged.Tick(actor);
            Check(ranged.CastsStarted==starts,"ranged AI does not begin shooting through solid cover");
            health=actor.Model.Attributes.Get("Health");GASProjectile.Spawn(caster.actor,catalog.enemyBolt,Vector3.left,11);
            yield return new WaitForSecondsRealtime(1.15f);
            Check(actor.Model.Attributes.Get("Health")==health&&FindObjectsByType<GASProjectile>().Length==0,"projectile sweep hits the wall and protects the player behind it");
            Destroy(wall);yield return null;

            Place(actor,new Vector3(0,0.03f,3));var pauseShot=GASProjectile.Spawn(caster.actor,catalog.enemyBolt,Vector3.left,11);
            var point=pauseShot.transform.position;Time.timeScale=0;yield return new WaitForSecondsRealtime(0.08f);
            Check(pauseShot&&pauseShot.transform.position==point,"enemy bullets pause without moving or damaging during world pause");Time.timeScale=1;
            yield return new WaitForSecondsRealtime(2.1f);
            Check(!pauseShot,"missed bullets clean up at their finite range");
            Place(actor,new Vector3(0,0.03f,0));Place(caster.actor,new Vector3(2.5f,0.8f,0));
            caster.actor.trainingDummy=false;caster.actor.Model.SetCooldownRemaining(EnemyRangedCombat.AbilityId,2.6);
            float closeDistance=Vector3.Distance(actor.transform.position,caster.transform.position);yield return new WaitForSecondsRealtime(0.2f);
            Check(Vector3.Distance(actor.transform.position,caster.transform.position)>closeDistance+0.05f,"ranged monster retreats when the player gets too close");
            waves.ClearEnemies();foreach(var shot in FindObjectsByType<GASProjectile>())Destroy(shot.gameObject);
            actor.ResetVitals();yield return null;
        }


        private IEnumerator VerifySelectedEnemyAnimation(EnemyWaveDirector waves)
        {
            var hound=Resources.Load<EnemyAnimationLibrary>("Enemies/ThornHound/AnimationLibrary");
            var crow=Resources.Load<EnemyAnimationLibrary>("Enemies/EmberCrow/AnimationLibrary");
            Check(hound&&hound.IsReady&&!hound.ranged,"selected M1 library contains five complete nine-part facings");
            Check(crow&&crow.IsReady&&crow.ranged,"selected R1 library contains five complete nine-part facings");
            waves.ClearEnemies();yield return null;ResetBuild();Place(actor,new Vector3(0,0.03f,0));actor.Model.Attributes.SetBase("Shield",0);
            var profile=SurvivalRules.Evaluate(0);
            var melee=waves.CreateEnemy(new Vector3(-5,0,0),profile,false);var meleeArt=melee.GetComponent<EnemyPaperAnimator>();
            Check(meleeArt&&meleeArt.Library==hound&&!melee.GetComponent<MeshRenderer>().enabled,"spawned melee uses M1 art and hides the capsule placeholder");
            yield return new WaitForSecondsRealtime(0.22f);
            Check(meleeArt.Motion==EnemyPaperMotion.Walk&&meleeArt.FacingIndex==2&&!meleeArt.Mirrored,"live melee chase drives the right-facing walking animation");
            melee.actor.trainingDummy=true;Place(melee.actor,new Vector3(1.4f,0.8f,0));Physics.SyncTransforms();
            melee.actor.Model.SetCooldownRemaining("EnemyClaw",0);
            Check(melee.actor.TryActivate("EnemyClaw",actor).Succeeded,"M1 melee starts through its real GAS attack");
            yield return new WaitForSecondsRealtime(0.15f);
            Check(meleeArt.Motion==EnemyPaperMotion.Attack&&Quaternion.Angle(meleeArt.Bone(3).localRotation,Quaternion.identity)>5,"melee wind-up visibly raises its claw before impact");
            float health=actor.Model.Attributes.Get("Health");yield return new WaitForSecondsRealtime(0.23f);
            Check(actor.Model.Attributes.Get("Health")<health&&meleeArt.Motion==EnemyPaperMotion.Attack,"melee follow-through aligns with actual attack damage");

            var ranged=waves.CreateEnemy(new Vector3(5,0,1),profile,true);ranged.actor.trainingDummy=true;
            var rangedArt=ranged.GetComponent<EnemyPaperAnimator>();var shooter=ranged.GetComponent<EnemyRangedCombat>();
            Check(rangedArt&&rangedArt.Library==crow&&!ranged.GetComponent<MeshRenderer>().enabled&&!ranged.transform.Find("Ember focus")&&!ranged.transform.Find("Caster silhouette"),"spawned ranged enemy uses R1 hood robe staff and ember instead of primitive ornaments");
            ranged.actor.Model.Tick(1);shooter.Tick(actor);yield return new WaitForSecondsRealtime(0.16f);
            Check(rangedArt.Motion==EnemyPaperMotion.Cast&&Quaternion.Angle(rangedArt.Bone(3).localRotation,Quaternion.identity)>10,"R1 wind-up animates its casting arm and ember");
            yield return new WaitForSecondsRealtime(0.36f);
            Check(shooter.ShotsFired==1&&rangedArt.Motion==EnemyPaperMotion.Cast,"R1 release pose is synchronized with projectile creation");
            Capture("selected-enemies-in-game.png");
            foreach(var shot in FindObjectsByType<GASProjectile>())Destroy(shot.gameObject);
            waves.ClearEnemies();yield return null;actor.ResetVitals();

            var galleryActors=new List<EnemyPaperAnimator>();
            int[] faces={0,1,2,3,4,3,2,1};bool[] mirrored={false,false,false,false,false,true,true,true};
            for(int row=0;row<2;row++)for(int col=0;col<8;col++)
            {
                var unit=waves.CreateEnemy(new Vector3(-8.05f+col*2.3f,0,row==0?3.3f:-1.4f),profile,row==1);
                unit.actor.trainingDummy=true;unit.actor.autoTick=false;
                var art=unit.GetComponent<EnemyPaperAnimator>();art.SetPreview(faces[col],mirrored[col],0,EnemyPaperMotion.Idle);
                Check(art.FacingIndex==faces[col]&&art.Mirrored==mirrored[col]&&art.MainSprite.sprite==art.Library.directions[faces[col]].parts[0],"eight-facing mapping "+(row==0?"M1 ":"R1 ")+col);
                galleryActors.Add(art);
            }
            foreach(var popup in FindObjectsByType<CombatTextPresenter>())Destroy(popup.gameObject);
            foreach(var orb in new List<ExperienceOrb>(ExperienceOrb.Active))if(orb)Destroy(orb.gameObject);
            yield return null;
            var playerVisual=actor.GetComponent<PlayerController25D>().paperVisual.gameObject;bool playerVisible=playerVisual.activeSelf;playerVisual.SetActive(false);
            var gallery=new GameObject("Enemy animation gallery").AddComponent<EnemyAnimationGallery>();gallery.Configure(galleryActors);
            yield return null;yield return new WaitForEndOfFrame();
            Check(Quaternion.Angle(galleryActors[0].Billboard.rotation,Camera.main.transform.rotation)<0.01f,"enemy artwork billboards correctly without inheriting capsule distortion");
            gallery.SetMode("待机 / IDLE");Capture("eight-directions-idle.png");
            var idleLeg=galleryActors[0].Bone(6).localRotation;
            for(int i=0;i<galleryActors.Count;i++)galleryActors[i].SetPreview(faces[i%8],mirrored[i%8],0.16f,EnemyPaperMotion.Walk);
            Check(Quaternion.Angle(idleLeg,galleryActors[0].Bone(6).localRotation)>10,"walking moves separate legs rather than sliding a static image");
            gallery.SetMode("移动 / WALK");Capture("eight-directions-walk.png");
            for(int i=0;i<galleryActors.Count;i++)galleryActors[i].SetPreview(faces[i%8],mirrored[i%8],i<8?0.38f:0.55f,i<8?EnemyPaperMotion.Attack:EnemyPaperMotion.Cast);
            gallery.SetMode("挥爪 / 施法");Capture("eight-directions-attack.png");
            string frames=Path.Combine(output,"Frames");Directory.CreateDirectory(frames);
            for(int frame=0;frame<48;frame++)
            {
                bool walking=frame<24;float time=walking?frame/12f:(frame-24)%12/12f*0.69f;
                for(int i=0;i<galleryActors.Count;i++)galleryActors[i].SetPreview(faces[i%8],mirrored[i%8],time,walking?EnemyPaperMotion.Walk:i<8?EnemyPaperMotion.Attack:EnemyPaperMotion.Cast);
                gallery.SetMode(walking?"移动 / WALK":"挥爪 / 施法");
                Capture("Frames/frame-"+frame.ToString("D3")+".png");
            }
            Check(File.Exists(Path.Combine(frames,"frame-047.png")),"all 48 frames of the silent multi-direction animation preview exported");
            playerVisual.SetActive(playerVisible);Destroy(gallery.gameObject);waves.ClearEnemies();yield return null;
        }


        private IEnumerator VerifyPlayerSkillActions(EnemyWaveDirector waves)
        {
            waves.ClearEnemies();foreach(var shot in FindObjectsByType<GASProjectile>())Destroy(shot.gameObject);yield return null;
            ResetBuild();Place(actor,new Vector3(0,0.03f,0));actor.Model.Attributes.SetBase("Shield",0);
            var art=actor.GetComponent<PlayerCombatAnimator>();var paper=actor.GetComponentInChildren<SootPaperAnimator>();
            Check(art&&art.IsReady,"player katana scabbard and hilt artwork are installed");
            yield return null;
            Check(!art.BladeVisible&&art.SheathedHiltVisible,"idle weapon is sheathed without duplicate blades");
            int blades=art.ActivationCount(WarriorAction.Blade);var restingArm=art.Bone(4).localPosition;
            combat.SelectSkill(1);Check(combat.TryPrimary(Vector3.right),"normal slash starts its real action");
            yield return new WaitForSecondsRealtime(0.035f);yield return new WaitForEndOfFrame();
            Check(art.ActivationCount(WarriorAction.Blade)==blades+1&&art.BladeVisible&&!art.SheathedHiltVisible,"accepted slash draws one visible katana");
            Check((art.CurrentPose==PlayerActionPose.Blade||art.CurrentPose==PlayerActionPose.Whirlwind)&&(Vector3.Distance(art.Bone(4).localPosition,restingArm)>0.01f||Quaternion.Angle(art.Bone(4).localRotation,Quaternion.identity)>5),"normal slash moves the sword arm and torso");
            paper.SetMotion(Vector2.left,false);
            Check(paper.CombatFacingLocked&&paper.FacingIndex==2&&!paper.Mirrored,"attack facing follows the mouse instead of being overwritten by walking");
            yield return new WaitForSecondsRealtime(0.33f);yield return new WaitForEndOfFrame();paper.SetMotion(Vector2.left,false);
            Check(!paper.CombatFacingLocked&&paper.Mirrored,"movement facing resumes after attack recovery");paper.SetMotion(Vector2.zero,false);
            for(int i=0;i<3;i++)
            {
                actor.Model.SetCooldownRemaining(WarriorRules.Id(WarriorAction.Blade),0);combat.TryPrimary(Vector3.right);yield return new WaitForSecondsRealtime(0.025f);yield return new WaitForEndOfFrame();
                if(combat.BladeCombo==0){Check(art.CurrentPose==PlayerActionPose.Whirlwind,"third slash has its stronger twisting animation");break;}
            }
            ResetBuild();actor.Model.Attributes.SetBase("AttackSpeed",6);actor.Model.Attributes.SetBase("CooldownReduction",0.65f);combat.SelectSkill(1);
            combat.TryPrimary(Vector3.right);yield return new WaitForSecondsRealtime(0.13f);yield return new WaitForEndOfFrame();
            Check(art.CurrentPose!=PlayerActionPose.Blade&&art.CurrentPose!=PlayerActionPose.Whirlwind,"high attack speed shortens the visual recovery instead of stacking clips");
            yield return new WaitForSecondsRealtime(0.04f);yield return new WaitForEndOfFrame();
            Check(combat.TryPrimary(Vector3.right),"animation does not block a fast cooldown-ready attack");
            ResetBuild();combat.SelectSkill(1);combat.TrySpecial(Vector3.right);yield return new WaitForSecondsRealtime(0.06f);yield return new WaitForEndOfFrame();
            Check(art.CurrentPose==PlayerActionPose.Rage&&art.BladeVisible,"blood rage has its own draw-and-brace activation pose");
            combat.SelectSkill(2);yield return new WaitForSecondsRealtime(0.43f);yield return new WaitForEndOfFrame();
            Check(art.CurrentPose==PlayerActionPose.Guard&&art.BladeVisible&&actor.Model.Tags.Has("Buff.Warrior.Rage"),"rage armed stance persists after mode switching");

            ResetBuild();combat.SelectSkill(2);combat.TryPrimary(Vector3.right);yield return new WaitForSecondsRealtime(0.07f);yield return new WaitForEndOfFrame();
            var slashAngle=art.BladeRenderer.transform.rotation;
            Check(art.CurrentPose==PlayerActionPose.Arc,"arc left uses a broad sweeping body pose");
            yield return new WaitForSecondsRealtime(0.1f);yield return new WaitForEndOfFrame();
            Check(Quaternion.Angle(slashAngle,art.BladeRenderer.transform.rotation)>25,"arc animation actually sweeps the katana through an arc");
            ResetBuild();combat.SelectSkill(2);combat.TrySpecial(Vector3.right);yield return new WaitForSecondsRealtime(0.12f);yield return new WaitForEndOfFrame();
            Check(art.CurrentPose==PlayerActionPose.Charge&&paper.CombatFacingLocked&&art.BladeVisible,"charged attack holds a crouched prepared stance");
            yield return new WaitForSecondsRealtime(1.35f);yield return new WaitForEndOfFrame();
            Check(art.Progress>=0.999f&&combat.ChargeFraction>=0.999f,"charge pose reaches its full-charge state with gameplay charge");
            var held=art.Bone(4).localRotation;Time.timeScale=0;yield return new WaitForSecondsRealtime(0.07f);yield return new WaitForEndOfFrame();
            Check(Quaternion.Angle(held,art.Bone(4).localRotation)<0.01f,"charged pose freezes correctly with the world");Time.timeScale=1;
            Check(combat.TryUltimate(),"ultimate can interrupt the visual layer while charge gameplay stays active");yield return new WaitForSecondsRealtime(0.04f);yield return new WaitForEndOfFrame();
            Check(art.CurrentPose==PlayerActionPose.Ultimate&&combat.IsCharging,"independent ultimate plays above the charging pose");
            Capture("player-ultimate-live.png");yield return new WaitForSecondsRealtime(0.73f);yield return new WaitForEndOfFrame();
            Check(art.CurrentPose==PlayerActionPose.Charge&&combat.IsCharging,"unfinished charge pose resumes after ultimate recovery");
            int releases=art.ChargedReleases;combat.ReleaseCharge();yield return new WaitForSecondsRealtime(0.04f);yield return new WaitForEndOfFrame();
            Check(art.CurrentPose==PlayerActionPose.ChargedRelease&&art.ChargedReleases==releases+1&&!combat.IsCharging,"releasing charge changes directly into a strong two-hand slash");
            Capture("player-charged-release-live.png");
            ResetBuild();combat.SelectSkill(2);combat.TrySpecial(Vector3.right);yield return new WaitForSecondsRealtime(0.04f);yield return new WaitForEndOfFrame();combat.SelectSkill(1);yield return new WaitForEndOfFrame();
            Check(!combat.IsCharging&&art.CurrentPose==PlayerActionPose.None&&!paper.CombatFacingLocked,"mode-switch charge cancellation clears its held animation");

            ResetBuild();Place(actor,new Vector3(0,0.03f,0));combat.SelectSkill(3);int landings=art.Landings;combat.TryPrimary(Vector3.right);
            yield return new WaitForSecondsRealtime(0.035f);yield return new WaitForEndOfFrame();
            Check(art.CurrentPose==PlayerActionPose.Dash&&paper.Rig.localScale.y<0.95f,"actual displacement uses a forward compact dash pose");
            yield return new WaitForSecondsRealtime(0.21f);yield return new WaitForEndOfFrame();
            Check(art.Landings==landings+1&&art.CurrentPose==PlayerActionPose.DashLand,"actual dash landing triggers the circular landing slash");
            Capture("player-dash-land-live.png");
            actor.Model.SetCooldownRemaining(WarriorRules.Id(WarriorAction.Invulnerability),0);combat.TrySpecial(Vector3.right);yield return new WaitForSecondsRealtime(0.06f);yield return new WaitForEndOfFrame();
            Check(art.CurrentPose==PlayerActionPose.Invulnerability&&actor.Model.Tags.Has("State.Invulnerable"),"skill three right has its own defensive draw pose");
            combat.SelectSkill(1);yield return new WaitForSecondsRealtime(0.38f);yield return new WaitForEndOfFrame();
            Check(art.CurrentPose==PlayerActionPose.Guard&&actor.Model.Tags.Has("State.Invulnerable"),"invulnerability guard remains available after switching mode");

            ResetBuild();Rank(WarriorCard.UltimateDamage);int pulses=art.UltimateVisualWaves;combat.TryUltimate();yield return new WaitForSecondsRealtime(0.04f);yield return new WaitForEndOfFrame();
            var facing=paper.FacingIndex;bool turned=false;
            for(int i=0;i<6;i++){yield return new WaitForSecondsRealtime(0.04f);yield return new WaitForEndOfFrame();turned|=paper.FacingIndex!=facing||paper.Mirrored;}
            Check(art.CurrentPose==PlayerActionPose.Ultimate&&turned,"ultimate turns through multiple facings instead of only rotating an upright sprite");
            Check(art.UltimateVisualWaves==pulses+2,"max-level double ultimate triggers both visual impact pulses");
            yield return new WaitForSecondsRealtime(0.45f);yield return new WaitForEndOfFrame();
            Check(art.CurrentPose==PlayerActionPose.None&&!paper.CombatFacingLocked,"ultimate recovers cleanly to idle");

            ResetBuild();combat.SelectSkill(2);combat.TrySpecial(Vector3.right);yield return new WaitForSecondsRealtime(0.04f);yield return new WaitForEndOfFrame();
            actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Test.PlayerPoseStun",Duration=EffectDuration.Timed,DurationSeconds=0.2f,GrantedTags=new[]{"State.Stunned"}},actor.Model);
            yield return new WaitForSecondsRealtime(0.04f);yield return new WaitForEndOfFrame();
            Check(!combat.IsCharging&&art.CurrentPose==PlayerActionPose.None&&!art.BladeVisible,"stun cancels charge and resets the weapon pose");
            yield return new WaitForSecondsRealtime(0.23f);yield return new WaitForEndOfFrame();ResetBuild();combat.SelectSkill(2);combat.TrySpecial(Vector3.right);yield return new WaitForSecondsRealtime(0.04f);yield return new WaitForEndOfFrame();
            DamageExecution.Apply(actor.Model,actor.Model,100000);yield return new WaitForSecondsRealtime(0.05f);yield return new WaitForEndOfFrame();
            Check(art.CurrentPose==PlayerActionPose.None&&!art.BladeVisible&&!paper.CombatFacingLocked,"death interrupts all player action layers");
            Check(Quaternion.Angle(paper.Rig.localRotation,Quaternion.Euler(0,0,-75))<0.1f,"combat animation preserves the existing death tilt");
            actor.ResetVitals();yield return new WaitForSecondsRealtime(0.5f);yield return new WaitForEndOfFrame();ResetBuild();Place(actor,new Vector3(0,0.03f,0));

            foreach(var popup in FindObjectsByType<CombatTextPresenter>())Destroy(popup.gameObject);
            foreach(var orb in new List<ExperienceOrb>(ExperienceOrb.Active))if(orb)Destroy(orb.gameObject);
            foreach(var shot in FindObjectsByType<GASProjectile>())Destroy(shot.gameObject);yield return null;
            var camera=Camera.main;float oldSize=camera.orthographicSize;camera.orthographicSize=5.2f;
            var clones=new List<PlayerCombatAnimator>();var directions=new[]{Vector3.back,new Vector3(1,0,-1),Vector3.right,new Vector3(1,0,1),Vector3.forward,new Vector3(-1,0,1),Vector3.left,new Vector3(-1,0,-1)};
            for(int i=0;i<8;i++)
            {
                var root=new GameObject("Player action preview "+i);root.transform.position=new Vector3(-5.4f+i%4*3.6f,0,i<4?1.4f:-3.5f);
                var visual=new GameObject("Soot paper").transform;visual.SetParent(root.transform,false);
                var puppet=visual.gameObject.AddComponent<SootPaperAnimator>();puppet.Configure(Resources.Load<SootAnimationLibrary>(SootPaperAnimator.CleanLibraryResource));puppet.animateAutomatically=false;
                var animator=root.AddComponent<PlayerCombatAnimator>();animator.SetPreview(PlayerActionPose.Blade,0.35f,directions[i]);clones.Add(animator);
                SootPaperAnimator.ResolveFacing(new Vector2(directions[i].x,directions[i].z),out int face,out bool mirror);
                Check(puppet.FacingIndex==face&&puppet.Mirrored==mirror&&animator.BladeVisible,"player weapon and action facing "+i);
            }
            var playerVisual=actor.GetComponent<PlayerController25D>().paperVisual.gameObject;playerVisual.SetActive(false);
            var gallery=new GameObject("Player skill animation gallery").AddComponent<PlayerActionGallery>();gallery.Configure(clones);
            yield return null;yield return new WaitForEndOfFrame();
            gallery.SetTitle("修正后的待机对齐");
            for(int i=0;i<8;i++)clones[i].SetPreview(PlayerActionPose.None,0.38f,directions[i]);
            Capture("player-idle-directions.png");
            gallery.SetTitle("修正后的行走对齐");
            for(int i=0;i<8;i++)clones[i].SetPreview(PlayerActionPose.None,0.31f,directions[i],true);
            Capture("player-walk-directions.png");
            PlayerActionPose[] poses={PlayerActionPose.Blade,PlayerActionPose.Whirlwind,PlayerActionPose.Rage,PlayerActionPose.Arc,PlayerActionPose.Charge,PlayerActionPose.ChargedRelease,PlayerActionPose.Dash,PlayerActionPose.DashLand,PlayerActionPose.Invulnerability,PlayerActionPose.Ultimate};
            string[] names={"1 普通拔刀","1 第三刀旋风","1 右键血怒","2 弧光横扫","2 右键蓄力","2 蓄力重斩","3 位移突进","3 落地回旋","3 右键防御","R 环形终斩"};
            string frames=Path.Combine(output,"PlayerFrames");Directory.CreateDirectory(frames);
            for(int action=0;action<poses.Length;action++)
            {
                gallery.SetTitle(names[action]);
                for(int i=0;i<8;i++)clones[i].SetPreview(poses[action],poses[action]==PlayerActionPose.Charge?1:0.38f,directions[i]);
                Capture("player-pose-"+action.ToString("D2")+".png");
                for(int frame=0;frame<12;frame++)
                {
                    for(int i=0;i<8;i++)clones[i].SetPreview(poses[action],frame/11f,directions[i]);
                    Capture("PlayerFrames/frame-"+(action*12+frame).ToString("D3")+".png");
                }
                yield return null;
            }
            Check(File.Exists(Path.Combine(frames,"frame-119.png")),"all ten player actions export eight-direction samples and 120 preview frames");
            PlayerSkillPoseAudit.Run(clones,directions,Check,output);
            var auditPoses=new[]{PlayerActionPose.Charge,PlayerActionPose.Charge,PlayerActionPose.ChargedRelease,PlayerActionPose.Ultimate,PlayerActionPose.Ultimate,PlayerActionPose.Ultimate,PlayerActionPose.Ultimate};
            var auditPhases=new[]{0.1f,1f,0.5f,0f,0.25f,0.5f,0.75f};
            for(int sample=0;sample<auditPoses.Length;sample++)
            {
                gallery.SetTitle("分件检查 "+auditPoses[sample]+" / "+auditPhases[sample].ToString("F2"));
                for(int i=0;i<8;i++)clones[i].SetPreview(auditPoses[sample],auditPhases[sample],directions[i]);
                Capture("audit-pose-"+sample.ToString("D2")+".png",false,2400,1500);
                yield return null;
            }
            foreach(var clone in clones)Destroy(clone.gameObject);Destroy(gallery.gameObject);playerVisual.SetActive(true);camera.orthographicSize=oldSize;
            art.ClearAll();paper.SetMotion(Vector2.zero,false);yield return null;
        }

        private IEnumerator VerifyWoodland(EnemyWaveDirector waves)
        {
            waves.ClearEnemies();yield return null;ResetBuild();Place(actor,new Vector3(0,0.03f,0));
            var world=FindAnyObjectByType<WoodlandEnvironment>();
            Check(world&&world.library&&world.library.IsReady,"woodland A has ground and nine complete reusable prop definitions");
            if(!world||!world.library||!world.library.IsReady)yield break;
            world.streaming=false;world.SetFixtureHidden(false);world.FocusAt(Vector3.zero);Physics.SyncTransforms();yield return new WaitForEndOfFrame();
            Check(world.ChunkCount==25&&world.PropCount<=243,"woodland keeps a bounded five-by-five chunk window");
            bool prefabs=true,solids=true,decorations=true;
            foreach(var definition in world.library.props){prefabs&=definition.prefab!=null;if(definition.solid)solids&=definition.prefab.GetComponent<CapsuleCollider>()!=null;else decorations&=definition.prefab.GetComponent<Collider>()==null;}
            Check(prefabs,"all nine woodland objects have reusable prefabs");
            Check(solids&&decorations,"trunks rocks and stumps block while shrubs and grass remain walkable");
            var floor=GameObject.Find("Arena Ground")??GameObject.Find("Ground");
            Check(floor&&floor.GetComponent<Renderer>().sharedMaterial==world.library.ground,"A soil texture replaces the placeholder ground material");
            Check(!GameObject.Find("Rock_1")&&!GameObject.Find("Trail"),"starter cube rocks and trail are retired without deleting their assets");
            Check(!Physics.CheckSphere(Vector3.up*0.8f,5,1<<world.library.obstacleLayer,QueryTriggerInteraction.Ignore),"opening clearing preserves a safe unobstructed combat area");
            Check(actor.GetComponentInChildren<UnityEngine.Rendering.SortingGroup>(),"player joins foot-depth sorting with the environment");
            actor.GetComponent<PlayerController25D>().SetCameraFraming(6.4f,14,55);yield return new WaitForEndOfFrame();Capture("forest-overview.png");
            var fixtures=new GameObject("Woodland interaction fixtures").transform;
            var tree=world.CreateProp(0,Vector3.zero,1,false,fixtures);Physics.SyncTransforms();yield return null;
            Place(actor,new Vector3(-2,0.03f,0));actor.GetComponent<CharacterController>().Move(Vector3.right*4);
            Check(actor.transform.position.x<-0.2f&&actor.transform.position.x>-1.5f,"walking cannot cross a physical tree trunk");
            ResetBuild();Place(actor,new Vector3(-1.7f,0.03f,0));combat.SelectSkill(3);
            Check(combat.TryPrimary(Vector3.right),"dash activates beside a tree");yield return new WaitForSecondsRealtime(0.32f);
            Check(actor.transform.position.x<0.1f,"unit phasing does not allow dashing through woodland trunks");
            Place(actor,new Vector3(0,0.03f,1));actor.GetComponent<PlayerController25D>().SetCameraFraming(6.4f,14,55);
            yield return new WaitForSecondsRealtime(0.35f);yield return new WaitForEndOfFrame();
            Check(tree.Fade<=0.35f&&tree.GetComponent<Collider>().enabled,"tree canopy fades over the player while its trunk collision remains active");
            Capture("forest-canopy-fade.png");
            Place(actor,new Vector3(0,0.03f,-1));yield return new WaitForSecondsRealtime(0.35f);yield return new WaitForEndOfFrame();
            Check(tree.Fade>=0.95f,"canopy opacity restores when the player moves in front");
            tree.gameObject.SetActive(false);Destroy(tree.gameObject);yield return null;
            var grass=world.CreateProp(8,Vector3.zero,1,false,fixtures);Place(actor,new Vector3(-1,0.03f,0));
            actor.GetComponent<CharacterController>().Move(Vector3.right*2);
            Check(actor.transform.position.x>0.8f&&!grass.GetComponent<Collider>(),"decorative grass does not catch the player or consume movement");
            Destroy(grass.gameObject);yield return null;
            var catalog=Resources.Load<GASDemoCatalog>("Gameplay/DemoCatalog");Place(actor,new Vector3(3,0.03f,0));Ready();
            var source=waves.CreateEnemy(new Vector3(-3,0,0),waves.Difficulty,true).actor;source.trainingDummy=true;
            for(int index=0;index<6;index++)
            {
                var cover=world.CreateProp(index,Vector3.zero,1,false,fixtures);Physics.SyncTransforms();yield return null;
                float health=actor.Model.Attributes.Get("Health");var shot=GASProjectile.Spawn(source,catalog.enemyBolt,Vector3.right,25);
                yield return new WaitForSecondsRealtime(0.7f);

                Check(!shot&&Mathf.Abs(actor.Model.Attributes.Get("Health")-health)<0.01f,"enemy projectile is stopped by woodland cover "+world.library.props[index].id);
                cover.gameObject.SetActive(false);Destroy(cover.gameObject);yield return null;
            }
            float exposed=actor.Model.Attributes.Get("Health");GASProjectile.Spawn(source,catalog.enemyBolt,Vector3.right,25);
            yield return new WaitForSecondsRealtime(0.95f);
            Check(actor.Model.Attributes.Get("Health")<exposed,"removing woodland cover exposes the player to the same projectile");
            waves.ClearEnemies();yield return null;ResetBuild();Place(actor,new Vector3(2.4f,0.03f,0));
            tree=world.CreateProp(0,Vector3.zero,1,false,fixtures);Physics.SyncTransforms();
            var hunter=waves.CreateEnemy(new Vector3(-2.4f,0,0),waves.Difficulty,false).actor;hunter.Model.Attributes.SetBase("MoveSpeed",3.6f);
            float sidestep=0;for(int i=0;i<65;i++){yield return new WaitForSecondsRealtime(0.05f);if(hunter)sidestep=Mathf.Max(sidestep,Mathf.Abs(hunter.transform.position.z));}
            var chase=actor.transform.position-hunter.transform.position;chase.y=0;
            Check(hunter.GetComponent<WoodlandNavigation>()&&sidestep>0.5f&&chase.magnitude<2.1f,"melee AI steers around a real trunk and resumes contact pursuit");
            waves.ClearEnemies();yield return null;ResetBuild();Place(actor,new Vector3(2.4f,0.03f,0));
            var caster=waves.CreateEnemy(new Vector3(-2.4f,0,0),waves.Difficulty,true).actor;caster.Model.Attributes.SetBase("MoveSpeed",3.6f);
            var shooter=caster.GetComponent<EnemyRangedCombat>();sidestep=0;
            for(int i=0;i<65;i++){yield return new WaitForSecondsRealtime(0.05f);if(caster)sidestep=Mathf.Max(sidestep,Mathf.Abs(caster.transform.position.z));}
            Check(caster.GetComponent<WoodlandNavigation>()&&sidestep>0.5f&&shooter.CastsStarted>0,"ranged AI repositions around woodland cover and regains a firing line");
            waves.ClearEnemies();tree.gameObject.SetActive(false);Destroy(fixtures.gameObject);yield return null;
            foreach(var shot in FindObjectsByType<GASProjectile>())Destroy(shot.gameObject);
            ResetBuild();Place(actor,new Vector3(0,0.03f,0));actor.GetComponent<PlayerController25D>().SetCameraFraming(6.4f,14,55);
            string before=world.LayoutSignature();var randomState=UnityEngine.Random.state;float expected=UnityEngine.Random.value;UnityEngine.Random.state=randomState;
            world.FocusAt(new Vector3(108,0,-84));float actual=UnityEngine.Random.value;UnityEngine.Random.state=randomState;yield return null;
            Check(world.ChunkCount==25&&world.PropCount<=243,"streaming far from the clearing unloads old chunks and bounds live prop count");
            Check(Mathf.Abs(actual-expected)<0.000001f,"woodland generation does not perturb the combat and wave random stream");
            world.FocusAt(Vector3.zero);yield return null;Physics.SyncTransforms();
            Check(world.LayoutSignature()==before,"returning to the clearing reproduces the same deterministic woodland layout");
            int made=waves.SpawnBatch();bool clear=true,outside=true;var planes=GeometryUtility.CalculateFrustumPlanes(Camera.main);
            foreach(var enemy in waves.Enemies)
            {
                var point=enemy.transform.position;point.y=0;
                clear&=!Physics.CheckCapsule(point+Vector3.up*0.4f,point+Vector3.up*1.3f,0.33f,1<<world.library.obstacleLayer,QueryTriggerInteraction.Ignore);
                outside&=!GeometryUtility.TestPlanesAABB(planes,new Bounds(point+Vector3.up,new Vector3(1.2f,2.2f,1.2f)));
            }
            Check(made>0&&clear&&outside,"off-screen waves choose positions clear of actual woodland obstacles");
            waves.ClearEnemies();yield return null;
            for(int i=0;i<9;i++){float angle=i*Mathf.PI*2/9;waves.CreateEnemy(new Vector3(Mathf.Cos(angle)*3.3f,0,Mathf.Sin(angle)*3.3f),waves.Difficulty,i%3==0);}
            combat.SelectSkill(2);Ready();combat.TryPrimary(Vector3.right);yield return new WaitForSecondsRealtime(0.07f);yield return new WaitForEndOfFrame();
            Capture("forest-battle.png");Check(FindObjectsByType<EnemyPaperAnimator>().Length>=6,"woodland scene retains animated melee and ranged enemies during active combat");
            waves.ClearEnemies();yield return null;ResetBuild();Place(actor,new Vector3(0,0.03f,0));world.streaming=true;
        }

        private Color[] Capture(string name,bool needPixels=false,int width=1440,int height=900)
        {
            var rt=new RenderTexture(width,height,24);var texture=new Texture2D(width,height,TextureFormat.RGB24,false);var previous=RenderTexture.active;Color[] pixels=null;
            try{rt.Create();Canvas.ForceUpdateCanvases();RenderPipeline.SubmitRenderRequest(Camera.main,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();if(needPixels)pixels=texture.GetPixels();File.WriteAllBytes(Path.Combine(output,name),texture.EncodeToPNG());}
            catch(Exception error){errors.Add(error.ToString());}finally{RenderTexture.active=previous;rt.Release();Destroy(rt);Destroy(texture);}return pixels;
        }
        private static void Place(AbilitySystemComponent target,Vector3 point){var cc=target.GetComponent<CharacterController>();if(cc)cc.enabled=false;target.transform.position=point;if(cc)cc.enabled=true;}
        private void Log(string text,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(text+"\n"+trace);}
        private void Finish(){if(finished)return;finished=true;Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(output,"warrior-result.json"),JsonUtility.ToJson(new Report{passed=errors.Count==0,checks=results.Count,results=results.ToArray(),errors=errors.ToArray()},true));Application.Quit(errors.Count==0?0:1);}
    }
}
