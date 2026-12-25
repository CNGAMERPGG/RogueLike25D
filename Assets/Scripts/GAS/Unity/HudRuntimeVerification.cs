using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public static class HudRuntimeVerification
    {
        public static IEnumerator Run(AbilitySystemComponent actor,WarriorCombatController combat,PlayerProgression progress,Action<bool,string> check,Action<string,int,int> capture)
        {
            var hud=UnityEngine.Object.FindAnyObjectByType<GASHud>();var ui=UnityEngine.Object.FindAnyObjectByType<UpgradeSelectionUI>();
            progress.SetDebugLevel(12);actor.Model.RemoveEffectsWithTag("Buff");actor.ResetVitals();
            foreach(WarriorAction action in Enum.GetValues(typeof(WarriorAction)))actor.Model.SetCooldownRemaining(WarriorRules.Id(action),0);
            actor.Model.Attributes.SetBase("HealthRegen",0);actor.Model.Attributes.SetBase("Health",87);actor.Model.Attributes.SetBase("Shield",24);
            progress.AddExperience(7);combat.SelectSkill(1);yield return new WaitForEndOfFrame();
            var native=UnityEngine.Object.FindObjectsByType<InkGraphic>(FindObjectsSortMode.None);bool rendered=native.Length>20;
            foreach(var g in native)rendered&=g.TryGetComponent<CanvasRenderer>(out _);
            check(rendered,"all HUD panels fills and cooldown clocks own explicit CanvasRenderers");
            var cameraData=Camera.main.GetUniversalAdditionalCameraData();
            check(cameraData.renderPostProcessing&&cameraData.antialiasing==AntialiasingMode.SubpixelMorphologicalAntiAliasing,"runtime camera uses spatial antialiasing");
            check(hud.GetComponentsInChildren<InkText>(true).Length>5&&InkGraphic.FeatherPixels>.5f,"HUD uses oversampled glyphs and subpixel shape fringes");
            check(hud.Visible&&hud.HealthText=="87 / 120"&&Mathf.Abs(hud.HealthFraction-87f/120)<.001f,"HUD binds actual health instead of concept values");
            check(Mathf.Abs(hud.ExperienceFraction-(float)progress.State.Experience/progress.State.ExperienceNeeded)<.001f,"XP is bound to integrated player information bar");
            check(SortingLayer.GetLayerValueFromID(hud.GetButton(0).GetComponentInParent<Canvas>().sortingLayerID)>SortingLayer.GetLayerValueFromID(0),"HUD sorting layer stays above foreground trees at any world coordinate");
            check(InkUI.Icon(23)&&InkUI.Icon(19)&&InkUI.Icon(0),"production atlas includes portrait and route icons");
            var hit=new PointerEventData(EventSystem.current);ExecuteEvents.Execute(hud.GetButton(1).gameObject,hit,ExecuteEvents.pointerClickHandler);yield return null;
            check(combat.SelectedSkill==2,"HUD skill icon click switches actual combat mode");
            var point=RectTransformUtility.WorldToScreenPoint(Camera.main,hud.GetButton(0).transform.position);
            check(GASHud.PointerOverHud(point)&&!GASHud.PointerOverHud(new Vector2(Screen.width*.5f,Screen.height*.5f)),"HUD pointer gating covers icons and leaves world centre interactive");
            actor.Model.SetCooldownRemaining(WarriorRules.Id(WarriorAction.Arc),.75);
            actor.Model.SetCooldownRemaining(WarriorRules.Id(WarriorAction.ChargedArc),6);
            yield return null;
            check(hud.PrimaryFraction(1)>0&&hud.SpecialFraction(1)>0,"inner ordinary and outer special clocks are simultaneously bound");
            actor.Model.SetCooldownRemaining(WarriorRules.Id(WarriorAction.Arc),0);yield return null;
            check(hud.PrimaryFraction(1)==0&&hud.SpecialFraction(1)>0,"ordinary readiness does not clear independent special clock");
            actor.Model.SetCooldownRemaining(WarriorRules.Id(WarriorAction.ChargedArc),0);combat.SelectSkill(1);combat.TrySpecial(Vector3.right);combat.SelectSkill(3);combat.TrySpecial(Vector3.right);combat.SelectSkill(2);
            yield return null;check(hud.BuffVisible(0)&&hud.BuffVisible(1)&&hud.BuffFraction(0)>.8f,"persistent rage and invulnerability have icon duration shutters");
            float duration=hud.BuffFraction(0);actor.Model.Tick(.5f);yield return null;
            check(hud.BuffFraction(0)<duration,"buff shutter drains with actual gameplay time");
            combat.TrySpecial(Vector3.right);yield return new WaitForSecondsRealtime(.35f);
            check(hud.ChargeRect.gameObject.activeSelf&&hud.ChargeRect.GetComponentsInChildren<Text>().Length==0,"charge bar is world following and contains no text or percentages");
            var foot=Camera.main.WorldToScreenPoint(actor.transform.position);var bar=RectTransformUtility.WorldToScreenPoint(Camera.main,hud.ChargeRect.position);
            check(Mathf.Abs(foot.x-bar.x)<2&&bar.y<foot.y&&foot.y-bar.y<40,"charge bar sits immediately below player feet");
            capture("hud-battle.png",1440,900);combat.CancelCharge();actor.Model.RemoveEffectsWithTag("Buff");yield return null;
            check(!hud.BuffVisible(0)&&!hud.BuffVisible(1)&&!hud.ChargeRect.gameObject.activeSelf,"expired buffs and cancelled charge disappear");
            progress.SetDebugLevel(12);
            foreach(var card in new[]{WarriorCard.Attack,WarriorCard.Attack,WarriorCard.Armor,WarriorCard.MoveSpeed,WarriorCard.ArcDamage,WarriorCard.ArcDamage,WarriorCard.BladeDirections,WarriorCard.Charge,WarriorCard.DashCooldown})progress.DebugUpgrade(card);
            progress.AddExperience(progress.State.ExperienceNeeded);
            typeof(PlayerProgression).GetProperty("Offers").SetValue(progress,new[]{WarriorCard.Attack,WarriorCard.ArcDamage,WarriorCard.UltimateDamage});
            yield return null;yield return null;
            check(ui.Visible&&!hud.Visible&&Time.timeScale==0,"upgrade modal pauses world and hides ordinary HUD");
            check(ui.CardTitle(0)=="攻击力"&&ui.CardDescription(0).Contains("28 → 36")&&ui.CardDescription(1).Contains("66.7% → 100%"),"card text uses real owned rank and next stat values");
            check(ui.CardOwnership(0)=="已有路线"&&ui.CardOwnership(2).Contains("新路线"),"owned and new offered routes are distinguished");
            int basic=0,skill=0;for(int j=0;j<5;j++){if(ui.SlotOccupied(0,j))basic++;if(ui.SlotOccupied(1,j))skill++;}
            check(basic==3&&skill==4&&!ui.SlotOccupied(1,4),"footer has exactly five slots and excludes unselected new offer");
            check(ui.RankColor(1,2)==InkUI.Gold&&ui.RankColor(1,1)==InkUI.Cream&&!ui.RankMarkerVisible(1,3)&&!ui.RankMarkerVisible(1,4),"next rank is a gold outline preview separate from earned ranks");
            var corners=new Vector3[4];ui.WindowRect.GetWorldCorners(corners);var a=RectTransformUtility.WorldToScreenPoint(Camera.main,corners[0]);var b=RectTransformUtility.WorldToScreenPoint(Camera.main,corners[2]);
            check(b.x-a.x<Screen.width*.62f&&ui.BackdropOpacity==.915f,"menu uses compact reference size with independent calibrated black veil");
            capture("hud-upgrade-menu.png",1440,900);
            Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return null;yield return new WaitForEndOfFrame();
            ui.GetButton(0).GetComponent<RectTransform>().GetWorldCorners(corners);a=RectTransformUtility.WorldToScreenPoint(Camera.main,corners[0]);
            ui.GetButton(2).GetComponent<RectTransform>().GetWorldCorners(corners);b=RectTransformUtility.WorldToScreenPoint(Camera.main,corners[2]);
            check(a.x>0&&b.x<Screen.width&&a.y>0&&b.y<Screen.height,"compact cards remain inside 1280 by 720 widescreen");
            capture("hud-upgrade-1280x720.png",1280,720);
            Screen.SetResolution(1440,900,FullScreenMode.Windowed);yield return null;yield return new WaitForEndOfFrame();
            // The same pointer event path used by a real click commits exactly one upgrade.
            ExecuteEvents.Execute(ui.GetButton(1).gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);yield return new WaitForEndOfFrame();
            check(progress.Book.Rank(WarriorCard.ArcDamage)==3&&!PlayerProgression.ChoiceOpen&&hud.Visible,"card mouse click applies max rank and resumes combat");
            progress.SetDebugLevel(1);Time.timeScale=.5f;progress.AddExperience(progress.State.ExperienceNeeded);yield return null;
            int pending=progress.State.PendingChoices;
            var keyboard=Keyboard.current;check(keyboard!=null,"keyboard is available for card shortcuts");
            if(keyboard!=null)
            {
                // Use an isolated keyboard and one explicit input update per state;
                // background hardware and focus changes must not race this fixture.
                var mode=InputSystem.settings.updateMode;var background=InputSystem.settings.backgroundBehavior;var virtualKeyboard=InputSystem.AddDevice<Keyboard>("HUD verification keyboard");
                try
                {
                    InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.EnableDevice(virtualKeyboard);
                    Action poll=()=>{InputState.Change(virtualKeyboard,new KeyboardState(Key.Digit1));virtualKeyboard.MakeCurrent();};
                    InputSystem.onAfterUpdate+=poll;
                    try{InputSystem.Update();}
                    finally{InputSystem.onAfterUpdate-=poll;}
                    InputState.Change(virtualKeyboard,new KeyboardState());
                }
                finally{InputSystem.RemoveDevice(virtualKeyboard);InputSystem.settings.updateMode=mode;InputSystem.settings.backgroundBehavior=background;keyboard.MakeCurrent();}
            }
            check(progress.State.PendingChoices==pending-1,"numeric shortcut selects one pending card without extra confirmation ("+pending+" -> "+progress.State.PendingChoices+")");
            while(PlayerProgression.ChoiceOpen)ui.Select(0);yield return null;
            check(Mathf.Abs(Time.timeScale-.5f)<.001f,"upgrade completion restores previous non-default time scale");Time.timeScale=1;
            progress.SetDebugLevel(1);progress.AddExperience(1000);yield return null;pending=progress.State.PendingChoices;
            check(pending>1,"multiple pending levels remain available");ui.Select(0);yield return null;
            check(PlayerProgression.ChoiceOpen&&ui.Visible&&Time.timeScale==0&&progress.State.PendingChoices==pending-1,"queued choices remain paused after first pick");
            while(PlayerProgression.ChoiceOpen)ui.Select(0);yield return null;
            check(!ui.Visible&&hud.Visible&&Time.timeScale==1,"last queued pick restores normal HUD and battle time");
            progress.SetDebugLevel(1);actor.Model.RemoveEffectsWithTag("Buff");actor.ResetVitals();
            foreach(WarriorAction action in Enum.GetValues(typeof(WarriorAction)))actor.Model.SetCooldownRemaining(WarriorRules.Id(action),0);
            combat.SelectSkill(1);
        }
    }
}
