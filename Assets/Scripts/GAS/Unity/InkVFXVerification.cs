using System;
using System.Collections;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public static class InkVFXVerification
    {
        public static IEnumerator Run(AbilitySystemComponent actor,WarriorCombatController combat,PlayerProgression progress,EnemyWaveDirector waves,Action<bool,string> check,Action<string> capture)
        {
            foreach(var orb in UnityEngine.Object.FindObjectsByType<ExperienceOrb>(FindObjectsSortMode.None)){orb.gameObject.SetActive(false);UnityEngine.Object.Destroy(orb.gameObject);}
            foreach(var shot in UnityEngine.Object.FindObjectsByType<GASProjectile>(FindObjectsSortMode.None))UnityEngine.Object.Destroy(shot.gameObject);
            progress.SetDebugLevel(1);combat.CancelCharge();actor.Model.RemoveEffectsWithTag("Buff");actor.ResetVitals();Ready(actor);waves.ClearEnemies();
            var controller=actor.GetComponent<CharacterController>();controller.enabled=false;actor.transform.position=new Vector3(0,.03f,0);controller.enabled=true;
            var movement=actor.GetComponent<PlayerController25D>();movement.SetCameraFraming(6.4f,14,55);
            for(int i=0;i<3;i++){var enemy=waves.CreateEnemy(new Vector3(2.1f,0,(i-1)*.8f),waves.Difficulty,i==2).actor;enemy.trainingDummy=true;enemy.experienceReward=0;enemy.Model.Attributes.SetBase("MaxHealth",10000);enemy.Model.Attributes.SetBase("Health",10000);}
            combat.SelectSkill(1);combat.TryPrimary(Vector3.right);yield return new WaitForEndOfFrame();
            var slash=UnityEngine.Object.FindAnyObjectByType<SwordSlashEffect>();check(slash&&Palette(slash.GetComponent<MeshFilter>().sharedMesh.colors),"straight iaido uses A ivory and charcoal dry brush with no coloured glow");capture("fx-01-iaido.png");
            combat.TrySpecial(Vector3.right);yield return new WaitForEndOfFrame();var accents=actor.GetComponent<InkPlayerVFX>();
            check(accents&&accents.RageVisible,"blood rage has persistent torn-ink accents");capture("fx-02-rage.png");
            for(int i=0;i<2;i++){actor.Model.SetCooldownRemaining(WarriorRules.Id(WarriorAction.Blade),0);combat.TryPrimary(Vector3.right);}
            yield return new WaitForSecondsRealtime(.08f);var wind=UnityEngine.Object.FindAnyObjectByType<WarriorTornado>();bool warm=wind;
            if(wind)foreach(var line in wind.GetComponentsInChildren<LineRenderer>())warm&=line.startColor.b<=line.startColor.r+.05f;
            check(warm,"third-cut wind uses hand drawn warm monochrome spiral strokes");capture("fx-03-whirlwind.png");
            actor.Model.RemoveEffectsWithTag("Buff");Ready(actor);combat.SelectSkill(2);combat.TryPrimary(Vector3.right);yield return new WaitForEndOfFrame();
            var arc=UnityEngine.Object.FindAnyObjectByType<ArcSlashEffect>();check(arc&&Palette(arc.GetComponent<MeshFilter>().sharedMesh.colors),"arc slash has an opaque brush core and ink contour");capture("fx-04-arc.png");
            combat.TrySpecial(Vector3.right);yield return new WaitForSecondsRealtime(.35f);yield return new WaitForEndOfFrame();
            check(accents.ChargingVisible,"charge gesture follows live charging state");capture("fx-05-charge.png");
            yield return new WaitForSecondsRealtime(1.15f);combat.ReleaseCharge();yield return new WaitForEndOfFrame();
            arc=UnityEngine.Object.FindAnyObjectByType<ArcSlashEffect>();check(arc&&arc.Charged&&!accents.ChargingVisible,"charged release switches to ivory dry brushwork and clears charge gesture");capture("fx-06-charged-release.png");
            Ready(actor);combat.SelectSkill(3);combat.TryPrimary(Vector3.right);yield return new WaitForSecondsRealtime(.06f);capture("fx-07-dash.png");
            yield return new WaitForSecondsRealtime(.14f);movement.SetCameraFraming(6.4f,14,55);yield return new WaitForEndOfFrame();capture("fx-08-landing.png");
            combat.TrySpecial(Vector3.right);combat.SelectSkill(1);yield return new WaitForEndOfFrame();check(accents.ShieldVisible,"ink shield persists after switching away from skill three");capture("fx-09-invulnerability.png");
            combat.TryUltimate();yield return new WaitForSecondsRealtime(.14f);yield return new WaitForEndOfFrame();
            bool ring=false;foreach(var effect in UnityEngine.Object.FindObjectsByType<WarriorRingEffect>(FindObjectsSortMode.None))if(effect.Ultimate)ring|=Mathf.Abs(effect.Radius-WarriorRules.UltimateRadius)<.001f&&Palette(effect.GetComponent<MeshFilter>().sharedMesh.colors);
            check(ring,"ultimate keeps full gameplay radius with three broken ivory and ink brush sweeps");capture("fx-10-ultimate.png");VerifyBrush(check);
            actor.Model.RemoveEffectsWithTag("Buff");yield return new WaitForSecondsRealtime(.8f);yield return new WaitForEndOfFrame();
            check(!accents.RageVisible&&!accents.ShieldVisible&&!accents.ChargingVisible,"persistent special visuals clear when their effects expire");
            waves.ClearEnemies();progress.SetDebugLevel(1);actor.ResetVitals();Ready(actor);controller.enabled=false;actor.transform.position=new Vector3(0,.03f,0);controller.enabled=true;movement.SetCameraFraming(6.4f,14,55);combat.SelectSkill(1);
        }
        private static bool Palette(Color[] colors){bool cream=false;foreach(var c in colors){if(c.a<.01f)continue;if(c.r-c.b>.14f||Mathf.Abs(c.r-c.g)>.06f||c.b>c.r+.03f)return false;cream|=c.r>.8f&&c.g>.6f;}return cream;}
        private static void VerifyBrush(Action<bool,string> check)
        {
            var mat=Resources.Load<Material>("Gameplay/InkDryBrush");var texture=mat?mat.mainTexture as Texture2D:null;
            check(mat&&mat.shader.name=="RogueLike25D/InkDryBrush"&&texture,"A dry brush material and generated texture are included in the player");
            bool clear=false,solid=false;if(texture)foreach(var c in texture.GetPixels32()){clear|=c.a==0;solid|=c.a>240;}
            check(clear&&solid,"dry brush alpha preserves transparent gaps and opaque blade core");
            bool mapped=true;int count=0;foreach(var filter in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {if(!filter.GetComponent<SwordSlashEffect>()&&!filter.GetComponent<ArcSlashEffect>()&&!filter.GetComponent<WarriorRingEffect>())continue;count++;var mesh=filter.sharedMesh;mapped&=mesh&&mesh.uv.Length==mesh.vertexCount;foreach(var uv in mesh.uv)mapped&=!float.IsNaN(uv.x)&&!float.IsInfinity(uv.y);var renderer=filter.GetComponent<MeshRenderer>();mapped&=renderer.sharedMaterial.shader.name=="RogueLike25D/InkDryBrush";}
            check(mapped&&count>0,"live slash meshes have finite UVs and all use A brush shader");
        }
        private static void Ready(AbilitySystemComponent actor){foreach(WarriorAction action in Enum.GetValues(typeof(WarriorAction)))actor.Model.SetCooldownRemaining(WarriorRules.Id(action),0);actor.Model.Attributes.SetBase("CritChance",0);}
    }
}
