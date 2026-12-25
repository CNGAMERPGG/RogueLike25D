using System;
using System.Collections;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public static class BossArenaVerification
    {
        public static IEnumerator Run(AbilitySystemComponent player,BossEncounter boss,Action<bool,string> check,Action<string> capture)
        {
            var arena=boss.GetComponent<BossArenaController>();var movement=player.GetComponent<PlayerController25D>();var camera=Camera.main;var body=player.GetComponent<CharacterController>();
            check(arena&&movement.ArenaCameraLocked&&Mathf.Abs(camera.orthographicSize-10.5f)<.001f,"boss fight locks an expanded camera instead of following the player");check(arena.Walls.Count==4&&arena.BoundaryRoot.activeInHierarchy,"all four arena sides have active solid and visible boundaries");bool separate=true;foreach(var wall in arena.Walls)separate&=!wall.GetComponentInParent<AbilitySystemComponent>();check(separate,"arena walls are world obstacles rather than child unit colliders");
            var fixedCamera=camera.transform.position;Place(player,boss.Center+new Vector3(5,.03f,3));movement.RefreshFollowCamera();check(Vector3.Distance(camera.transform.position,fixedCamera)<.001f,"moving the player cannot pan the boss away from its upper-screen anchor");
            Place(player,boss.Center+Vector3.up*.03f);UnitPhasing.Begin(player,1);bool solid=true;foreach(var direction in new[]{Vector3.left,Vector3.right,Vector3.forward,Vector3.back}){Place(player,boss.Center+Vector3.up*.03f);body.Move(direction*100);solid&=arena.Bounds.Contains(player.transform.position.x,player.transform.position.z,arena.PlayerInset-.12f);}check(solid,"dash unit-phasing still collides with every arena edge");
            Place(player,new Vector3(arena.Bounds.MaxX+50,.03f,arena.Bounds.MinZ-50));arena.ConstrainPlayer();check(arena.Bounds.Contains(player.transform.position.x,player.transform.position.z,arena.PlayerInset),"position safety clamp also prevents a direct teleport outside the arena");
            float aspect=camera.aspect;camera.aspect=.8f;arena.RefreshBounds(true);arena.ConstrainPlayer();check(arena.Bounds.Contains(player.transform.position.x,player.transform.position.z,arena.PlayerInset),"a narrow resized viewport keeps the player within the new visible arena");camera.aspect=aspect;arena.RefreshBounds(true);arena.ConstrainPlayer();
            var inset=arena.PlayerInset;var oldScale=player.transform.localScale;player.transform.localScale=oldScale*1.5f;arena.ConstrainPlayer();check(arena.PlayerInset>inset&&arena.Bounds.Contains(player.transform.position.x,player.transform.position.z,arena.PlayerInset),"arena containment accounts for a larger player body");player.transform.localScale=oldScale;arena.ConstrainPlayer();
            Place(player,boss.Center+Vector3.up*.03f);yield return new WaitForEndOfFrame();float distant=arena.BoundaryGlow;Place(player,new Vector3(arena.Bounds.MaxX-arena.PlayerInset-.1f,.03f,boss.Center.z));yield return new WaitForEndOfFrame();check(arena.BoundaryGlow>distant+.2f,"approaching the perimeter visibly strengthens its warning effect");capture("boss-arena-boundary.png");
            var catalog=Resources.Load<GASDemoCatalog>("Gameplay/DemoCatalog");var shot=GASProjectile.Spawn(boss.Actor,catalog.enemyBolt,Vector3.left,1);shot.transform.position=new Vector3(arena.Bounds.MinX+1.2f,1,boss.Center.z);yield return new WaitForSecondsRealtime(.5f);check(!shot,"hostile projectiles hit the perimeter instead of continuing beyond the arena");
            Place(player,boss.Center+Vector3.back*5.5f+Vector3.up*.03f);yield return new WaitForEndOfFrame();capture("boss-arena-overview.png");var corners=new[]{new Vector3(arena.Bounds.MinX,0,arena.Bounds.MinZ),new Vector3(arena.Bounds.MaxX,0,arena.Bounds.MaxZ)};bool visible=true;foreach(var p in corners){var uv=camera.WorldToViewportPoint(p);visible&=uv.x>.02f&&uv.x<.98f&&uv.y>.02f&&uv.y<.98f;}check(visible,"the full arena perimeter stays visibly inset from the viewport edges");
            boss.Actor.Model.RemoveEffectsWithTag("State.Invulnerable");DamageExecution.Apply(player.Model,boss.Actor.Model,100000);yield return new WaitForEndOfFrame();check(arena.Released&&!movement.ArenaCameraLocked&&Mathf.Abs(camera.orthographicSize-6.4f)<.001f,"defeating the boss releases the barrier and restores normal camera framing");var spider=boss.GetComponent<SpiderBossPaper>();check(spider&&spider.CurrentPose==SpiderBossPose.Death,"defeated spider switches to the collapsed death pose before dissolving");camera.ResetAspect();
        }
        private static void Place(AbilitySystemComponent player,Vector3 point){var body=player.GetComponent<CharacterController>();body.enabled=false;player.transform.position=point;body.enabled=true;}
    }
}