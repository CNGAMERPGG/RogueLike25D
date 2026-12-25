using System.Collections.Generic;using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class GunnerBullet:MonoBehaviour
    {
        private GunnerCombat owner;private GunnerShot shot;private Vector3 direction;private float remaining,damage;private int pierce,index,mode;private readonly HashSet<AbilitySystemComponent> hit=new HashSet<AbilitySystemComponent>();private readonly HashSet<GunnerBarrel> barrels=new HashSet<GunnerBarrel>();
        public static GunnerBullet Spawn(GunnerCombat owner,GunnerShot shot,Vector3 direction,float range,float damage,int pierce)
        {
            var go=new GameObject("Gunner ink bullet");go.transform.position=owner.transform.position+Vector3.up*1.05f+direction*.55f;var b=go.AddComponent<GunnerBullet>();b.owner=owner;b.shot=shot;b.direction=direction.normalized;b.remaining=range;b.damage=damage;b.pierce=pierce;b.mode=shot.Weapon==0?owner.Mode:shot.Weapon;
            var line=InkCombatStyle.Line(go.transform,"Bone tracer",InkCombatStyle.Bone,.055f,2);line.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");line.SetPosition(0,go.transform.position);line.SetPosition(1,go.transform.position-direction*.32f);return b;
        }
        private void Update()
        {
            if(Time.deltaTime<=0||PlayerProgression.ChoiceOpen)return;if(!owner||owner.Actor.Model.Tags.Has("State.Dead")){Destroy(gameObject);return;}
            float step=Mathf.Min(remaining,30*Time.deltaTime);var contacts=new List<(Collider collider,float distance)>();var unique=new HashSet<Collider>();
            foreach(var collider in Physics.OverlapSphere(transform.position,.07f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))if(unique.Add(collider))contacts.Add((collider,0));
            foreach(var cast in Physics.SphereCastAll(transform.position,.07f,direction,step,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))if(unique.Add(cast.collider))contacts.Add((cast.collider,cast.distance));contacts.Sort((a,b)=>a.distance.CompareTo(b.distance));
            foreach(var contact in contacts)
            {
                var barrel=contact.collider.GetComponentInParent<GunnerBarrel>();if(barrel){if(barrel.Owner==owner&&barrels.Add(barrel)){barrel.Ignite(0,false);if(mode==1){Destroy(gameObject);return;}}continue;}
                var victim=contact.collider.GetComponentInParent<AbilitySystemComponent>();if(victim){if(victim.isPlayer||victim.Model==null||victim.Model.Tags.Has("State.Dead")||!hit.Add(victim))continue;var impact=CombatHurtVolume.ClosestGroundPoint(victim,transform.position+direction*contact.distance);float scale=mode==2?shot.Scale(victim):1;float dealt=owner.Damage(victim,damage*scale*Mathf.Max(.7f,1-.1f*index),false,shot.Roll,false,mode,shot.Origin,mode==2?shot.Id:0);if(dealt>0)shot.Hit(victim,impact,direction);if(victim.Model.Tags.Has("State.Dead"))shot.Killed();index++;if(index>=pierce){Destroy(gameObject);return;}}
                else if(!contact.collider.isTrigger){Destroy(gameObject);return;}
            }
            transform.position+=direction*step;remaining-=step;var line=GetComponentInChildren<LineRenderer>();line.SetPosition(0,transform.position);line.SetPosition(1,transform.position-direction*.4f);if(remaining<=0)Destroy(gameObject);
        }
    }
}
