using System;
using System.Collections;
using UnityEngine;
namespace RogueLike25D.GAS
{
    public static class PresentationVerification
    {
        public static IEnumerator Run(AbilitySystemComponent actor,Action<bool,string> check,Func<string,Color[]> capture)
        {
            var shadow=actor.GetComponent<PaperGroundShadow>();yield return new WaitForEndOfFrame();
            check(shadow&&shadow.VisibleParts>=9&&shadow.Opacity>0,"player has lit projected ground shadows for all nine animated cutout parts");
            var sun=RenderSettings.sun;if(!sun)foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))if(light.type==LightType.Directional&&light.enabled){sun=light;break;}
            var original=sun.transform.rotation;sun.transform.rotation=Quaternion.Euler(50,70,0);yield return new WaitForEndOfFrame();var first=shadow.LightDirection;
            sun.transform.rotation=Quaternion.Euler(50,-70,0);yield return new WaitForEndOfFrame();var second=shadow.LightDirection;
            var p=actor.transform.position+Vector3.up*1.5f;var a=PaperGroundShadow.Project(p,shadow.GroundY,first);var b=PaperGroundShadow.Project(p,shadow.GroundY,second);
            check(Vector3.Distance(a,b)>.8f&&Mathf.Abs(a.y-shadow.GroundY-.024f)<.001f,"ground silhouette follows changed directional light and stays on the ground plane");
            sun.transform.rotation=original;yield return new WaitForEndOfFrame();var litPixels=capture("shadow-01-lit.png");
            shadow.enabled=false;var clearPixels=capture("shadow-02-disabled.png");int coverage=0;
            if(litPixels!=null&&clearPixels!=null&&litPixels.Length==clearPixels.Length)for(int i=0;i<litPixels.Length;i++)if(clearPixels[i].grayscale-litPixels[i].grayscale>.025f)coverage++;
            check(coverage>80,"actual ground shadow darkens visible world pixels with a transparent silhouette ("+coverage+" pixels)");
            shadow.enabled=true;yield return new WaitForEndOfFrame();
            bool enabled=sun.enabled;sun.enabled=false;yield return new WaitForEndOfFrame();check(shadow.VisibleParts==0,"directional shadow disappears when its light is disabled");sun.enabled=enabled;
            var audio=GameAudio.Current;check(audio&&audio.VoiceLimit==12,"bounded sound voice pool installed without adding duplicate listeners");
            int listeners=UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length;check(listeners==1,"exactly one scene audio listener");
            int requests=audio.Requests;GameAudio.Play(CombatSound.Iaido,actor.transform.position);check(audio.Requests==requests+1,"sound trigger safely handles pending local audio assets");
        }
    }
}