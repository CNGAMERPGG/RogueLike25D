using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public static class EnemyShadowVerification
    {
        public static IEnumerator Run(AbilitySystemComponent player,Action<bool,string> check,Func<string,Color[]> capture)
        {
            var waves=UnityEngine.Object.FindAnyObjectByType<EnemyWaveDirector>();waves.ClearEnemies();yield return null;
            var movement=player.GetComponent<PlayerController25D>();movement.SetCameraFraming(4.5f,14,55);
            var melee=waves.CreateEnemy(new Vector3(-1.7f,0,.3f),waves.Difficulty,false).actor;
            var ranged=waves.CreateEnemy(new Vector3(1.7f,0,.3f),waves.Difficulty,true).actor;
            foreach(var actor in new[]{melee,ranged}){actor.trainingDummy=true;actor.experienceReward=0;actor.Model.Attributes.SetBase("MaxHealth",1000);actor.Model.Attributes.SetBase("Health",1000);actor.GetComponent<EnemyPaperAnimator>().SetPreview(0,false,.2f,EnemyPaperMotion.Idle);}
            yield return new WaitForEndOfFrame();var a=melee.GetComponent<PaperGroundShadow>();var b=ranged.GetComponent<PaperGroundShadow>();
            check(a&&b&&a.Visible&&b.Visible&&Count(melee)==1&&Count(ranged)==1,"both newly spawned melee and ranged AI automatically own exactly one C contact shadow");
            check(a.HeightAboveGround<.05f&&b.HeightAboveGround<.05f&&a.Opacity>.3f&&b.Opacity>.3f,"centred AI capsules produce grounded contact instead of false airborne fading");
            check(a.FootprintSize.x>b.FootprintSize.x&&a.FootprintSize.x>1&&b.FootprintSize.x>.85f,"AI footprints fit the actual paper visual scale with a narrower ranged profile");capture("shadow-C-09-player-and-AI.png");
            var normalA=a.FootprintSize;float opacity=a.Opacity,ground=a.GroundY;WarriorDamage.Deal(player,melee,1);yield return new WaitForEndOfFrame();
            bool material=true;foreach(var renderer in melee.GetComponentsInChildren<MeshRenderer>())if(renderer.gameObject.name=="C soft ink contact shadow")material&=renderer.sharedMaterial.shader.name=="RogueLike25D/PaperGroundShadow";
            check(material&&a.Visible&&Mathf.Abs(a.Opacity-opacity)<.01f,"enemy hit flash and knockback preserve the neutral C shadow material and density");
            WarriorAirborne.Apply(melee,.45f);yield return new WaitForSecondsRealtime(.20f);yield return new WaitForEndOfFrame();
            check(melee.Model.Tags.Has("State.Airborne")&&a.HeightAboveGround>.5f&&Mathf.Abs(a.GroundY-ground)<.01f&&a.Opacity<opacity&&a.FootprintSize.x<normalA.x,"knocked-up AI leaves its ink on the floor while the footprint shrinks and fades");capture("shadow-C-10-AI-airborne.png");
            yield return new WaitForSecondsRealtime(.35f);yield return new WaitForEndOfFrame();
            check(a.HeightAboveGround<.05f&&Vector2.Distance(a.FootprintSize,normalA)<.01f,"landing AI restores its full C contact footprint");
            bool poses=true;var normalB=b.FootprintSize;
            for(int i=0;i<8;i++){float angle=i*Mathf.PI/4;SootPaperAnimator.ResolveFacing(new Vector2(Mathf.Sin(angle),Mathf.Cos(angle)),out int facing,out bool mirror);melee.GetComponent<EnemyPaperAnimator>().SetPreview(facing,mirror,.3f,EnemyPaperMotion.Attack);ranged.GetComponent<EnemyPaperAnimator>().SetPreview(facing,mirror,.3f,EnemyPaperMotion.Cast);yield return new WaitForEndOfFrame();poses&=a.Visible&&b.Visible&&Vector2.Distance(normalA,a.FootprintSize)<.01f&&Vector2.Distance(normalB,b.FootprintSize)<.01f;}
            check(poses,"eight-direction melee attacks and ranged casts keep compact AI footprints stable");
            melee.respawnWhenDead=true;melee.respawnDelay=10;DamageExecution.Apply(player.Model,melee.Model,100000);yield return new WaitForSecondsRealtime(.18f);yield return new WaitForEndOfFrame();
            check(melee.Model.Tags.Has("State.Dead")&&a.Visible&&a.Opacity>0&&a.Opacity<opacity,"AI contact ink fades with the enemy death dissolve instead of flashing or remaining solid");capture("shadow-C-11-AI-dissolve.png");
            yield return new WaitForSecondsRealtime(.6f);yield return new WaitForEndOfFrame();check(!a.Visible,"fully dissolved AI leaves no ground-shadow ghost");
            melee.ResetVitals();yield return new WaitForEndOfFrame();check(a.Visible&&a.Opacity>.3f&&Count(melee)==1,"AI revival restores one clean C contact shadow");
            waves.ClearEnemies();yield return null;var footprints=new List<GameObject>();int made=waves.SpawnBatch();yield return new WaitForEndOfFrame();bool ready=made>0;
            foreach(var enemy in waves.Enemies){var shadow=enemy.GetComponent<PaperGroundShadow>();ready&=shadow&&shadow.Visible;if(shadow)footprints.Add(enemy.transform.Find("C soft ink contact shadow").gameObject);enemy.actor.trainingDummy=true;enemy.actor.experienceReward=0;}
            check(ready,"automatic off-screen wave batches attach C shadows to every new AI");waves.ClearEnemies();yield return null;bool cleaned=true;foreach(var stamp in footprints)cleaned&=!stamp;
            check(cleaned,"despawning AI cleans up all owned footprint objects");movement.SetCameraFraming(6.4f,14,55);
        }
        private static int Count(AbilitySystemComponent actor){int n=0;foreach(var renderer in actor.GetComponentsInChildren<MeshRenderer>(true))if(renderer.sharedMaterial&&renderer.sharedMaterial.shader.name=="RogueLike25D/PaperGroundShadow")n++;return n;}
    }
}