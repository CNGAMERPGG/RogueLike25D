using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using RogueLike25D.GAS;using RogueLike25D.GAS.Core;
namespace RogueLike25D.Editor
{
    [InitializeOnLoad]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HudEditorVerification
    {
        private const string Key="RogueLike25D.HudEditorVerification";
        private static readonly List<string> results=new List<string>(),errors=new List<string>();
        private static double deadline,startAt;private static int waitFrame;
        [Serializable]private sealed class Report{public bool passed;public int checks;public string[] results,errors;}
        static HudEditorVerification(){EditorApplication.update+=Tick;}
        public static void Run()
        {
            results.Clear();errors.Clear();deadline=EditorApplication.timeSinceStartup+120;
            SessionState.SetInt(Key,6);startAt=EditorApplication.timeSinceStartup+3;
            Directory.CreateDirectory("Verification/HudEditor");
            EditorSceneManager.OpenScene("Assets/Scenes/GASDemo.unity",OpenSceneMode.Single);
        }
        private static void CheckGunnerCardText()
        {
            var go=new GameObject("Card text measurement",typeof(RectTransform),typeof(UnityEngine.UI.Text));var label=go.GetComponent<UnityEngine.UI.Text>();var font=InkUI.Font();label.font=font;
            try
            {
                foreach(var id in GunnerRules.Specials){bool fit=true;var setting=label.GetGenerationSettings(Vector2.zero);setting.fontSize=14;setting.horizontalOverflow=HorizontalWrapMode.Overflow;foreach(var line in SpecialCards.Description(id).Split('\n'))fit&=new TextGenerator().GetPreferredWidth(line,setting)<=202.5f;Check(fit,"gunner special card text fits: "+SpecialCards.Name(id));}
                foreach(var id in GunnerRules.Cards)if((int)id>=20)for(int rank=0;rank<3;rank++){var setting=label.GetGenerationSettings(new Vector2(202,52));setting.fontSize=16;setting.horizontalOverflow=HorizontalWrapMode.Wrap;setting.verticalOverflow=VerticalWrapMode.Overflow;float height=new TextGenerator().GetPreferredHeight(GunnerRules.Description(id,rank),setting);Check(height<=52.5f,"gunner normal card text fits: "+GunnerRules.Names[(int)id-20]+" rank "+(rank+1)+" (height="+height+")");}
            }finally{UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(font);}
        }
        private static void Check(bool ok,string message){results.Add((ok?"PASS ":"FAIL ")+message);if(!ok)errors.Add(message);Debug.Log("[HUD EDITOR] "+results[results.Count-1]);}
        private static void Log(string text,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(text);}
        private static void Tick()
        {
            int phase=SessionState.GetInt(Key,0);if(phase==0)return;
            if(EditorApplication.timeSinceStartup>deadline){errors.Add("Editor Play verification timed out");Finish();return;}
            try
            {
                if(phase==6)
                {
                    // Let editor startup callbacks and asset indexing drain before measuring Play.
                    if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<startAt)return;
                    Application.logMessageReceived+=Log;
                    Check(SortingLayer.NameToID("HUD")!=0&&LayerMask.NameToLayer("Woodland")==8,"cold editor startup parses HUD sorting and woodland layers");
                    SessionState.SetInt(Key,1);EditorApplication.EnterPlaymode();
                }
                else if(phase==1&&EditorApplication.isPlaying&&Time.frameCount>10)
                {
                    var chooser=UnityEngine.Object.FindAnyObjectByType<CharacterSelection>();if(CharacterSelection.IsOpen)chooser.Choose(PlayerCharacter.Swordsman);var waves=UnityEngine.Object.FindAnyObjectByType<EnemyWaveDirector>();if(waves){waves.autoTick=false;waves.ClearEnemies();}
                    var probe=new GameObject("Editor renderer dependency probe",typeof(RectTransform));
                    var graphic=probe.AddComponent<InkGraphic>();
                    Check(probe.TryGetComponent<CanvasRenderer>(out var renderer),"direct AddComponent declares CanvasRenderer before UI rebuild");
                    Check(MonoScript.FromMonoBehaviour(graphic)?.GetClass()==typeof(InkGraphic),"custom graphic has a matching serializable MonoScript");
                    var focus=probe.AddComponent<InkFocus>();Check(MonoScript.FromMonoBehaviour(focus)?.GetClass()==typeof(InkFocus),"focus handler has a matching serializable MonoScript");
                    UnityEngine.Object.DestroyImmediate(probe);
                    CheckRenderers("first editor Play");
                    var hud=UnityEngine.Object.FindAnyObjectByType<GASHud>();
                    var hits=new List<RaycastResult>();var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(Camera.main,hud.GetButton(0).transform.position)};
                    EventSystem.current.RaycastAll(pointer,hits);Check(hits.Exists(h=>h.gameObject==hud.GetButton(0).gameObject),"editor HUD raycast works without MissingComponentException");
                    InkUI.Canvas(null,"Renderer pixel fixture",500,out var root);
                    InkUI.Shape(root,"Renderer pixel fixture shape",Vector2.zero,new Vector2(180,100),new Color(.8f,.08f,.12f));
                    Canvas.ForceUpdateCanvases();var pixel=Capture("editor-renderer-probe.png",true);
                    Check(pixel.r>.65f&&pixel.r>pixel.g+.25f&&pixel.r>pixel.b+.25f,"editor actually renders native graphic pixels");
                    root.gameObject.SetActive(false);UnityEngine.Object.DestroyImmediate(root.gameObject);
                    AntialiasingVerification.Verify(Check);
                    Capture("editor-hud-first-play.png");
                    var player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);var progress=player.GetComponent<PlayerProgression>();progress.Book.TakeSpecial(SpecialCard.BloodBarrier);progress.ApplyBuild();player.Model.Attributes.SetBase("Shield",36);player.Model.ApplyEffect(new GameplayEffectDefinition{Id="Verify.PresentationGuard",Duration=EffectDuration.Timed,DurationSeconds=3,GrantedTags=new[]{"Buff.Warrior.WindGuard"}},player.Model);
                    waitFrame=Time.frameCount+3;SessionState.SetInt(Key,7);
                }
                else if(phase==7&&EditorApplication.isPlaying&&Time.frameCount>=waitFrame)
                {
                    var player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);var hud=UnityEngine.Object.FindAnyObjectByType<GASHud>();var visual=player.GetComponent<BloodBarrierVisual>();Check(visual&&visual.Visible,"editor Play renders the actual blood-barrier shield");Check(hud.ShieldText=="护盾 36"&&hud.ShieldInsideHealthBar&&hud.ShieldFraction>0,"editor HP bar embeds shield number and shield layer");Check(hud.BuffVisible(3)&&hud.BuffRect(3).parent==hud.BuffBarRect,"editor guard buff renders in the strip below player vitals");Capture("editor-shield-and-guard.png");var progress=player.GetComponent<PlayerProgression>();progress.AddExperience(progress.State.ExperienceNeeded);waitFrame=Time.frameCount+3;SessionState.SetInt(Key,2);
                }
                else if(phase==2&&EditorApplication.isPlaying&&Time.frameCount>=waitFrame)
                {
                    var menu=UnityEngine.Object.FindAnyObjectByType<UpgradeSelectionUI>();Check(menu.Visible&&Time.timeScale==0,"upgrade modal also renders inside editor Play");
                    CheckRenderers("editor upgrade menu");Capture("editor-upgrade-menu.png");
                    while(PlayerProgression.ChoiceOpen)menu.Select(0);
                    var player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);player.GetComponent<PlayerProgression>().GrantEliteReward();waitFrame=Time.frameCount+3;SessionState.SetInt(Key,8);
                }
                else if(phase==8&&EditorApplication.isPlaying&&Time.frameCount>=waitFrame)
                {
                    var menu=UnityEngine.Object.FindAnyObjectByType<UpgradeSelectionUI>();Check(menu.Visible&&menu.SpecialStyleActive(0)&&menu.SpecialStyleActive(1)&&menu.SpecialStyleActive(2),"editor special reward uses distinct gold violet rare decoration");CheckRenderers("editor rare menu");Capture("editor-rare-menu.png");while(PlayerProgression.ChoiceOpen)menu.Select(0);var waves=UnityEngine.Object.FindAnyObjectByType<EnemyWaveDirector>();var elite=waves.CreateElite(new Vector3(50,0,0),SurvivalRules.Evaluate(120));elite.actor.trainingDummy=true;elite.GetComponent<EliteBarrage>().enabled=false;waitFrame=Time.frameCount+3;SessionState.SetInt(Key,9);
                }
                else if(phase==9&&EditorApplication.isPlaying&&Time.frameCount>=waitFrame)
                {
                    var pointers=UnityEngine.Object.FindAnyObjectByType<EliteDirectionIndicators>();Check(pointers&&pointers.VisibleCount==1,"editor Play renders a surviving offscreen elite pointer");var shape=UnityEngine.Object.FindAnyObjectByType<ElitePointerGraphic>();Check(shape&&shape.TryGetComponent<CanvasRenderer>(out _)&&MonoScript.FromMonoBehaviour(shape)?.GetClass()==typeof(ElitePointerGraphic),"elite arrow has a serializable script and native canvas renderer");Capture("editor-elite-pointer.png");var waves=UnityEngine.Object.FindAnyObjectByType<EnemyWaveDirector>();waves.ClearEnemies();typeof(EnemyWaveDirector).GetMethod("BeginBoss",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(waves,null);SessionState.SetInt(Key,10);
                }
                else if(phase==10&&EditorApplication.isPlaying)
                {
                    var waves=UnityEngine.Object.FindAnyObjectByType<EnemyWaveDirector>();if(!waves.Boss||waves.BossEntranceActive)return;waves.Boss.GetComponent<SpiderBossCombat>().autoTick=false;waves.Boss.Actor.Model.RemoveEffectsWithTag("State.Invulnerable");RogueLike25D.GAS.Core.DamageExecution.Apply(AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer).Model,waves.Boss.Actor.Model,100000);startAt=EditorApplication.timeSinceStartup+1;SessionState.SetInt(Key,11);
                }
                else if(phase==11&&EditorApplication.isPlaying&&VictoryScreen.IsOpen)
                {
                    var victory=UnityEngine.Object.FindAnyObjectByType<VictoryScreen>();Check(VictoryScreen.IsOpen&&victory.RestartButton.interactable,"editor boss defeat shows restart button");CheckRenderers("editor victory screen");var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(Camera.main,victory.RestartButton.transform.position)};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);Check(hits.Exists(h=>h.gameObject==victory.RestartButton.gameObject||h.gameObject.transform.IsChildOf(victory.RestartButton.transform)),"editor victory button receives real UI raycasts");Capture("editor-victory.png");SessionState.SetInt(Key,3);EditorApplication.ExitPlaymode();
                }
                else if(phase==3&&!EditorApplication.isPlayingOrWillChangePlaymode)
                {SessionState.SetInt(Key,4);EditorApplication.EnterPlaymode();}
                else if(phase==4&&EditorApplication.isPlaying&&Time.frameCount>10)
                {
                    CheckRenderers("second editor Play with domain reload disabled");Capture("editor-character-selection.png");
                    var chooser=UnityEngine.Object.FindAnyObjectByType<CharacterSelection>();Check(chooser&&CharacterSelection.IsOpen,"second editor Play resets to character selection");chooser.Choose(PlayerCharacter.Gunner);waitFrame=Time.frameCount+4;SessionState.SetInt(Key,12);
                }
                else if(phase==12&&EditorApplication.isPlaying&&Time.frameCount>=waitFrame)
                {
                    var player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);var waves=UnityEngine.Object.FindAnyObjectByType<EnemyWaveDirector>();waves.autoTick=false;waves.ClearEnemies();var gun=player.GetComponent<GunnerCombat>();Check(gun&&player.GetComponent<PlayerProgression>().Book.IsGunner,"editor selection installs gunner runtime and loadout");Check(gun.Machine.Ammo==40&&gun.Shotgun.Ammo==4,"editor gunner starts with independent full magazines");CheckRenderers("editor gunner HUD");var icons=UnityEngine.Object.FindObjectsByType<GunnerIconGraphic>();Check(icons.Length>=4,"editor gunner HUD has four distinct weapon icons");CheckGunnerCardText();Check(player.GetComponent<GunnerAnimator>().MainSprite.sprite,"editor gunner renders a direction sprite");Capture("editor-gunner-hud.png");player.GetComponent<PlayerProgression>().AddExperience(150);waitFrame=Time.frameCount+3;SessionState.SetInt(Key,13);
                }
                else if(phase==13&&EditorApplication.isPlaying&&Time.frameCount>=waitFrame)
                {
                    var player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);var progress=player.GetComponent<PlayerProgression>();var menu=UnityEngine.Object.FindAnyObjectByType<UpgradeSelectionUI>();bool own=true;foreach(var card in progress.Offers)own&=WarriorCards.IsBasic(card)||(int)card>=20;Check(menu.Visible&&own,"editor gunner normal card pool excludes swordsman routes");CheckRenderers("editor gunner upgrade menu");Capture("editor-gunner-upgrades.png");while(PlayerProgression.ChoiceOpen)menu.Select(0);progress.GrantEliteReward();waitFrame=Time.frameCount+3;SessionState.SetInt(Key,14);
                }
                else if(phase==14&&EditorApplication.isPlaying&&Time.frameCount>=waitFrame)
                {
                    var player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);var progress=player.GetComponent<PlayerProgression>();var menu=UnityEngine.Object.FindAnyObjectByType<UpgradeSelectionUI>();bool noEcho=true;foreach(var card in progress.SpecialOffers)noEcho&=card!=SpecialCard.Echo;Check(menu.Visible&&menu.SpecialStyleActive(0)&&noEcho,"editor gunner rare cards retain special styling and exclude Echo");Capture("editor-gunner-specials.png");while(PlayerProgression.ChoiceOpen)menu.Select(0);SessionState.SetInt(Key,5);EditorApplication.ExitPlaymode();
                }
                else if(phase==5&&!EditorApplication.isPlayingOrWillChangePlaymode)Finish();
            }
            catch(Exception error){errors.Add(error.ToString());Finish();}
        }
        private static void CheckRenderers(string phase)
        {
            var graphics=UnityEngine.Object.FindObjectsByType<InkGraphic>(FindObjectsSortMode.None);bool present=graphics.Length>20;
            foreach(var g in graphics)present&=g.TryGetComponent<CanvasRenderer>(out _);
            Check(present,phase+": all panels, fills and clocks have renderers");Canvas.ForceUpdateCanvases();
            bool materials=true;foreach(var g in graphics)materials&=g.canvasRenderer.materialCount>0;
            Check(materials,phase+": native graphics submit materials to canvas");
        }
        private static Color Capture(string name,bool centre=false)
        {
            int w=Mathf.Max(640,Screen.width),h=Mathf.Max(480,Screen.height);
            var rt=new RenderTexture(w,h,24);var texture=new Texture2D(w,h,TextureFormat.RGB24,false);var old=RenderTexture.active;
            try{rt.Create();Canvas.ForceUpdateCanvases();RenderPipeline.SubmitRenderRequest(Camera.main,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,w,h),0,0);texture.Apply();File.WriteAllBytes("Verification/HudEditor/"+name,texture.EncodeToPNG());return centre?texture.GetPixel(w/2,h/2):Color.clear;}
            finally{RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(texture);}
        }
        private static void Finish()
        {
            SessionState.SetInt(Key,0);Application.logMessageReceived-=Log;
            File.WriteAllText("Verification/HudEditor/editor-play-result.json",JsonUtility.ToJson(new Report{passed=errors.Count==0,checks=results.Count,results=results.ToArray(),errors=errors.ToArray()},true));
            if(EditorApplication.isPlaying)EditorApplication.ExitPlaymode();EditorApplication.Exit(errors.Count==0?0:1);
        }
    }
}
