using System;
using System.Collections;
using UnityEngine;
namespace RogueLike25D.GAS
{
    public static class SpiderArtVerification
    {
        public static IEnumerator Run(AbilitySystemComponent player,BossEncounter boss,Action<bool,string> check,Action<string> capture)
        {
            var paper=boss.GetComponent<SpiderBossPaper>();check(paper&&paper.Library&&paper.Library.IsReady&&paper.Library.poses.Length==6,"selected B spider boss ships with six complete pose sprites");check(paper.MainSprite.sharedMaterial.shader.name=="RogueLike25D/EnemyPaper"&&!boss.GetComponent<Renderer>().enabled,"spider artwork replaces the hidden primitive using the hand-inked paper shader");var shadow=boss.GetComponent<PaperGroundShadow>();check(shadow&&shadow.Visible&&shadow.FootprintSize.x>3,"large spider has a correctly widened C-style ground shadow");var hud=UnityEngine.Object.FindAnyObjectByType<GASHud>();check(hud&&hud.StatusText.Contains("蚀月蛛母")&&hud.StatusText.Contains("封锁"),"boss HUD identifies the selected spider and the sealed arena");
            paper.ShowPose(SpiderBossPose.Windup,1f);yield return new WaitForEndOfFrame();check(paper.CurrentPose==SpiderBossPose.Windup&&paper.MainSprite.sprite==paper.Library.poses[2],"boss windup selects the matching raised-leg artwork");capture("boss-B-windup.png");paper.ShowPose(SpiderBossPose.Idle,1);WarriorDamage.Deal(player,boss.Actor,1,false);var block=new MaterialPropertyBlock();paper.MainSprite.GetPropertyBlock(block);check(block.GetFloat("_HitFlash")>.5f,"selected boss sprite participates in the actual white hit flash");yield return new WaitForSecondsRealtime(.18f);yield return new WaitForEndOfFrame();capture("boss-B-in-arena.png");
        }
    }
}