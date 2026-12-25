using System;
using System.Collections;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public static class PresentationVerification
    {
        public static IEnumerator Run(AbilitySystemComponent actor,Action<bool,string> check,Func<string,Color[]> capture)
        {
            var shadow=actor.GetComponent<PaperGroundShadow>();var combat=actor.GetComponent<WarriorCombatController>();var movement=actor.GetComponent<PlayerController25D>();
            var controller=actor.GetComponent<CharacterController>();var animation=actor.GetComponent<PlayerCombatAnimator>();var paper=actor.GetComponentInChildren<SootPaperAnimator>();
            var origin=actor.transform.position;actor.ResetVitals();combat.CancelCharge();Ready(actor);movement.SetCameraFraming(3.7f,14,55);yield return new WaitForEndOfFrame();
            check(shadow&&shadow.Visible&&shadow.Opacity>0&&shadow.FootprintSize.x<1.3f,"C contact shadow is one compact camera-aligned footprint at the player feet");
            var legacy=new GameObject("Projected ground shadow",typeof(MeshFilter),typeof(MeshRenderer));legacy.transform.SetParent(actor.transform,false);legacy.GetComponent<MeshRenderer>().sharedMaterial=Resources.Load<Material>("Gameplay/PaperGroundShadow");
            shadow.enabled=false;shadow.enabled=true;yield return new WaitForEndOfFrame();int footprints=0;
            foreach(var renderer in actor.GetComponentsInChildren<MeshRenderer>(true))if(renderer.sharedMaterial&&renderer.sharedMaterial.shader.name=="RogueLike25D/PaperGroundShadow")footprints++;
            check(!legacy&&shadow.Visible&&footprints==1,"component reactivation removes legacy projected parts and retains exactly one C footprint");
            var center=shadow.Center;var size=shadow.FootprintSize;float opacity=shadow.Opacity,ground=shadow.GroundY;
            var sun=RenderSettings.sun;if(!sun)foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))if(light.type==LightType.Directional&&light.enabled){sun=light;break;}
            var rotation=sun.transform.rotation;float intensity=sun.intensity;bool lightEnabled=sun.enabled;
            sun.transform.rotation=Quaternion.Euler(50,110,0);sun.intensity=.3f;yield return new WaitForEndOfFrame();
            bool unchanged=Vector3.Distance(center,shadow.Center)<.001f&&Vector2.Distance(size,shadow.FootprintSize)<.001f&&Mathf.Abs(opacity-shadow.Opacity)<.001f;
            sun.enabled=false;yield return new WaitForEndOfFrame();unchanged&=shadow.Visible&&Vector3.Distance(center,shadow.Center)<.001f&&Mathf.Abs(opacity-shadow.Opacity)<.001f;
            check(unchanged,"C ink shape and density stay stable when the main light rotates dims or turns off");sun.transform.rotation=rotation;sun.intensity=intensity;sun.enabled=lightEnabled;yield return new WaitForEndOfFrame();
            var lit=capture("shadow-C-01-idle.png");shadow.enabled=false;var clear=capture("shadow-C-02-disabled.png");int count=0,soft=0,dark=0;int left=1440,right=0,bottom=900,top=0;
            if(lit!=null&&clear!=null&&lit.Length==clear.Length)for(int i=0;i<lit.Length;i++)
            {
                float delta=clear[i].grayscale-lit[i].grayscale;if(delta>.01f&&delta<.045f)soft++;if(delta>=.045f)dark++;
                if(delta>.015f){count++;int x=i%1440,y=i/1440;left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
            }
            check(count>80&&soft>30&&dark>10,"C footprint renders a darker sole contact and a soft fading fringe ("+count+" pixels)");
            var screen=Camera.main.WorldToScreenPoint(center);check(count>0&&right-left<180&&top-bottom<80&&Mathf.Abs((left+right)*.5f-screen.x)<50&&Mathf.Abs((bottom+top)*.5f-screen.y)<35,"visible ink stays in a shallow footprint around the soles instead of a body cast silhouette");
            shadow.enabled=true;yield return new WaitForEndOfFrame();
            var destination=origin+new Vector3(1.5f,0,.6f);Place(actor,destination);yield return new WaitForEndOfFrame();
            check(Vector2.Distance(new Vector2(shadow.Center.x,shadow.Center.z),new Vector2(destination.x,destination.z))<.001f,"soft shadow follows actual player movement on the same frame");
            bool poses=true;
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;animation.SetPreview(PlayerActionPose.Blade,.43f,new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)),true);yield return new WaitForEndOfFrame();poses&=shadow.Visible&&Vector2.Distance(size,shadow.FootprintSize)<.002f&&Mathf.Abs(shadow.Center.y-ground-.024f)<.002f;}
            check(poses,"eight facing and walking attack poses keep the same compact grounded ink footprint");capture("shadow-C-03-walk.png");animation.ClearPreview();
            Place(actor,new Vector3(destination.x,origin.y+.9f,destination.z));yield return new WaitForEndOfFrame();
            check(Mathf.Abs(shadow.GroundY-ground)<.01f&&shadow.HeightAboveGround>.8f&&shadow.Opacity<opacity&&shadow.FootprintSize.x<size.x,"lifted character leaves the shadow on the floor while the ink shrinks and fades");capture("shadow-C-04-lifted.png");Place(actor,origin);yield return new WaitForEndOfFrame();
            Ready(actor);combat.SelectSkill(2);bool charged=combat.TrySpecial(Vector3.right);yield return new WaitForSecondsRealtime(.2f);yield return new WaitForEndOfFrame();
            check(charged&&combat.IsCharging&&shadow.Visible&&Vector2.Distance(size,shadow.FootprintSize)<.002f,"charged stance keeps C foot contact separate from charge VFX");capture("shadow-C-05-charge.png");combat.CancelCharge();
            Ready(actor);combat.SelectSkill(3);bool dash=combat.TryPrimary(Vector3.right);yield return new WaitForSecondsRealtime(.06f);yield return new WaitForEndOfFrame();
            check(dash&&shadow.Visible&&Vector2.Distance(new Vector2(shadow.Center.x,shadow.Center.z),new Vector2(actor.transform.position.x,actor.transform.position.z))<.002f,"dash moves the footprint with the actor without leaving a projected body trail");capture("shadow-C-06-dash.png");yield return new WaitForSecondsRealtime(.3f);
            Ready(actor);var beforeUltimate=shadow.FootprintSize;bool ultimate=combat.TryUltimate();yield return new WaitForSecondsRealtime(.14f);yield return new WaitForEndOfFrame();
            check(ultimate&&shadow.Visible&&Vector2.Distance(beforeUltimate,shadow.FootprintSize)<.002f,"ultimate spin keeps the contact ink stable beneath the rotating character ("+beforeUltimate+" -> "+shadow.FootprintSize+")");capture("shadow-C-07-ultimate.png");yield return new WaitForSecondsRealtime(.75f);
            actor.Model.Attributes.SetBase("Health",0);yield return new WaitForEndOfFrame();check(!shadow.Visible,"dead character hides the independent ground footprint");actor.ResetVitals();yield return new WaitForEndOfFrame();check(shadow.Visible,"revival restores C contact shadow without duplicate renderers");
            Place(actor,origin);animation.ClearAll();Ready(actor);combat.SelectSkill(1);movement.SetCameraFraming(6.4f,14,55);yield return new WaitForEndOfFrame();capture("shadow-C-08-gameplay.png");
            yield return EnemyShadowVerification.Run(actor,check,capture);
            var audio=GameAudio.Current;check(audio&&audio.VoiceLimit==12,"bounded sound voice pool installed without adding duplicate listeners");
            check(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length==1,"exactly one scene audio listener");
            int requests=audio.Requests;GameAudio.Play(CombatSound.Iaido,actor.transform.position);check(audio.Requests==requests+1,"sound trigger reaches the locally packaged audio system");
        }
        private static void Place(AbilitySystemComponent actor,Vector3 point){var controller=actor.GetComponent<CharacterController>();bool enabled=controller.enabled;controller.enabled=false;actor.transform.position=point;controller.enabled=enabled;}
        private static void Ready(AbilitySystemComponent actor){foreach(WarriorAction action in Enum.GetValues(typeof(WarriorAction)))actor.Model.SetCooldownRemaining(WarriorRules.Id(action),0);}
    }
}