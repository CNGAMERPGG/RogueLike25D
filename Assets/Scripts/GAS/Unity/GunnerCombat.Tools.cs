using System.Collections;using System.Collections.Generic;using UnityEngine;using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed partial class GunnerCombat
    {
        public bool PreviewBarrelPoint(out Vector3 point)=>TryBarrelPoint(false,out point);
        private bool TryBarrelPoint(bool thrown,out Vector3 point)
        {
            var delta=TargetPoint-transform.position;delta.y=0;float distance=Mathf.Clamp(delta.magnitude,1.2f,thrown?8:3.5f);var direction=delta.sqrMagnitude>.01f?delta.normalized:Aim;
            foreach(var wall in Physics.RaycastAll(transform.position+Vector3.up*.7f,direction,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(!wall.collider.GetComponentInParent<AbilitySystemComponent>()&&!wall.collider.GetComponentInParent<GunnerBarrel>())distance=Mathf.Min(distance,Mathf.Max(0,wall.distance-.7f));
            point=transform.position+direction*distance;point.y=0;if(thrown)return true;return GunnerBarrel.FindClearPoint(this,point,transform.position,3.5f,out point);
        }
        private bool PlaceBarrel(bool thrown)
        {
            if(!TryBarrelPoint(thrown,out var point))return false;
            if(thrown){var chain=new GunnerChain(transform.position);GunnerFastBarrel.Spawn(this,point,1,1,chain);if(Book.Has(SpecialCard.GunBarrel))GunnerFastBarrel.Spawn(this,point+Vector3.Cross(Vector3.up,Aim)*.9f,.5f,.75f,chain);}
            else
            {
                var created=GunnerBarrel.Spawn(this,point,false);if(!created)return false;
                if(Book.Has(SpecialCard.GunBarrel))
                {
                    var side=Vector3.Cross(Vector3.up,Aim);GunnerBarrel secondary=null;
                    foreach(float offset in new[]{1.35f,-1.35f,1.7f,-1.7f})
                        if(GunnerBarrel.FindClearPoint(this,point+side*offset,transform.position,5,out var q)&&Vector3.Distance(q,point)<=GunnerRules.BarrelRadius){secondary=GunnerBarrel.Spawn(this,q,false);if(secondary)break;}
                    if(secondary)secondary.Configure(.5f,.75f);else created.Configure(1.5f,1);
                }
                var list=new List<GunnerBarrel>();foreach(var b in FindObjectsByType<GunnerBarrel>())if(b.Owner==this&&!b.Exploded)list.Add(b);
                list.Sort((a,b)=>a.Born.CompareTo(b.Born));int excess=list.Count-GunnerRules.BarrelLimit(Book);for(int i=0;i<excess;i++)Destroy(list[i].gameObject);
            }
            Charges--;GameAudio.Play(CombatSound.Dash,point,.2f);return true;
        }
        public void RefundBarrel(){Charges=Mathf.Min(GunnerRules.BarrelCapacity(Book),Charges+1);}
        public float BarrelPower=>GunnerRules.BarrelDamage*Attack*(1+.2f*Book.Rank(WarriorCard.BarrelPowder));
        public float BlastRadius=>GunnerRules.BarrelRadius*(1+.1f*Book.Rank(WarriorCard.BarrelPowder));
        private IEnumerator Barrage(Vector3 point)
        {
            Vector3 origin=transform.position;var delta=point-origin;delta.y=0;if(delta.magnitude>10)point=origin+delta.normalized*10;point.y=0;
            int rank=Book.Rank(WarriorCard.ArtilleryDuration);float duration=5+rank;GunnerInkFX.Zone(point,4.5f,duration+.5f);if(rank==3)RefundBarrel();
            var priority=PickTarget(point,TargetPoint,null);yield return new WaitForSeconds(.25f);if(!this||actor.Model.Tags.Has("State.Dead"))yield break;
            float power=1+.2f*Book.Rank(WarriorCard.ArtilleryPower),size=1+.1f*Book.Rank(WarriorCard.ArtilleryPower);float roll=UnityEngine.Random.value;float radius=CriticalRadius(3.5f*size,roll);
            GunnerInkFX.Blast(point,radius);foreach(var e in AbilitySystemComponent.Actors.ToArray())if(Live(e)&&CombatHurtVolume.Circle(e,point,radius)&&CombatHurtVolume.Visible(e,point)){if(Damage(e,10*Attack*power,true,roll,false,0,origin)>0)Expose(e);}
            IgniteAt(point,radius);int calibration=0;
            for(int i=0;i<(5+rank)*3;i++)
            {
                if(!this||actor.Model.Tags.Has("State.Dead"))yield break;
                if(!Live(priority)||!CombatHurtVolume.Circle(priority,point,4.5f))priority=PickTarget(point,TargetPoint,null);
                var target=i%2==0?priority:PickTarget(point,TargetPoint,priority);if(!target)target=priority;
                Vector3 hit;if(target){hit=CombatHurtVolume.ClosestGroundPoint(target,point);var tracker=target.GetComponent<GunnerTargetMotion>();if(!tracker)tracker=target.gameObject.AddComponent<GunnerTargetMotion>();hit+=Vector3.ClampMagnitude(tracker.Velocity*.25f,.8f);var from=hit-point;from.y=0;if(from.magnitude>4.5f)hit=point+from.normalized*4.5f;}
                else{float angle=i*2.39996f;hit=point+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*3.7f;}
                bool counted=false;StartCoroutine(Shell(hit,6.5f*Attack*power,1.5f*size,.3f+.05f*rank,origin,()=>
                {if(counted)return;counted=true;if(Book.Has(SpecialCard.ArtilleryCalibration)&&++calibration%3==0)StartCoroutine(Shell(hit,3.25f*Attack*power,1.5f*size,.3f+.05f*rank,origin,null));}));
                yield return new WaitForSeconds(1f/3);
            }
        }
        private AbilitySystemComponent PickTarget(Vector3 centre,Vector3 pointer,AbilitySystemComponent exclude)
        {
            AbilitySystemComponent best=null;float score=float.NegativeInfinity;
            foreach(var e in AbilitySystemComponent.Actors)if(Live(e)&&e!=exclude&&CombatHurtVolume.Circle(e,centre,4.5f))
            {float distance=CombatHurtVolume.DistanceXZ(e,pointer);float value=(distance<1?10000:0)+(Elite(e)?1000:0)-distance*2+e.Model.Attributes.Get("Health")*.0001f;if(value>score){score=value;best=e;}}
            return best;
        }
        private IEnumerator Shell(Vector3 point,float damage,float radius,float slow,Vector3 origin,System.Action effective)
        {
            GunnerInkFX.Zone(point,radius,.25f);GunnerInkFX.FallingShell(point);yield return new WaitForSeconds(.25f);if(!this||actor.Model.Tags.Has("State.Dead"))yield break;
            Shells++;float roll=UnityEngine.Random.value;radius=CriticalRadius(radius,roll);GunnerInkFX.Blast(point,radius);bool hit=false;
            foreach(var e in AbilitySystemComponent.Actors.ToArray())if(Live(e)&&CombatHurtVolume.Circle(e,point,radius)&&CombatHurtVolume.Visible(e,point))
            {
                hit|=Damage(e,damage,true,roll,false,0,origin)>0;
                if(!e.Model.Tags.Has("Enemy.Boss")&&!e.Model.Tags.Has("State.ControlImmune")){e.Model.RemoveEffectsWithTag("Debuff.GunnerSlow");e.Model.ApplyEffect(new GameplayEffectDefinition{Id="Gunner.ShellSlow",Duration=EffectDuration.Timed,DurationSeconds=1,GrantedTags=new[]{"Debuff.GunnerSlow"},Modifiers=new[]{new GameplayModifier("MoveSpeed",ModifierOperation.Multiply,1-slow)}},actor.Model);}
            }
            IgniteAt(point,radius);if(hit)effective?.Invoke();
        }
        private void IgniteAt(Vector3 point,float radius){foreach(var b in FindObjectsByType<GunnerBarrel>())if(b.Owner==this&&Vector3.Distance(b.transform.position,point)<=radius&&CombatHurtVolume.ClearTerrain(point,b.transform.position))b.Ignite(0,false);}
    }
    public sealed class GunnerTargetMotion:MonoBehaviour
    {
        private Vector3 last;public Vector3 Velocity{get;private set;}
        private void Awake(){last=transform.position;}
        private void LateUpdate(){if(Time.deltaTime<=0)return;Velocity=(transform.position-last)/Time.deltaTime;Velocity=new Vector3(Velocity.x,0,Velocity.z);last=transform.position;}
    }
}
