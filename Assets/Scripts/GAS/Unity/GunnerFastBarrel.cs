using System.Collections.Generic;using UnityEngine;using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed class GunnerFastBarrel:MonoBehaviour
    {
        private GunnerCombat owner;private Vector3 destination,origin;private float powerScale,radiusScale,landed=-1,age;private Transform art;private Material material;private GunnerChain chain;
        public static GunnerFastBarrel Spawn(GunnerCombat owner,Vector3 point,float power,float radius,GunnerChain chain=null)
        {
            var go=new GameObject("Pre-ignited quick throw");go.transform.position=owner.transform.position+Vector3.up*.8f;
            var b=go.AddComponent<GunnerFastBarrel>();b.owner=owner;b.origin=owner.transform.position;b.destination=new Vector3(point.x,.8f,point.z);b.powerScale=power;b.radiusScale=radius;b.chain=chain??new GunnerChain(b.origin);
            b.art=new GameObject("Burning powder barrel",typeof(SpriteRenderer)).transform;b.art.SetParent(go.transform,false);var lib=Resources.Load<GunnerArtLibrary>("Characters/Gunner/MG/ArtLibrary");var r=b.art.GetComponent<SpriteRenderer>();r.sprite=lib.icons[2];b.material=new Material(lib.material);r.sharedMaterial=b.material;b.art.localScale=Vector3.one*(1.3f/r.sprite.bounds.size.y);return b;
        }
        private void Burst()
        {
            var p=transform.position;p.y=0;owner.Explode(p,owner.BarrelPower*powerScale*(owner.Book.Has(SpecialCard.DelayedFuse)?1.2f:1),owner.BlastRadius*radiusScale,0,false,chain);Destroy(gameObject);
        }
        private void Update()
        {
            if(Time.deltaTime<=0||PlayerProgression.ChoiceOpen)return;if(!owner||owner.Actor.Model.Tags.Has("State.Dead")){Destroy(gameObject);return;}
            age+=Time.deltaTime;var d=destination-transform.position;float step=Mathf.Min(d.magnitude,16*Time.deltaTime);
            if(landed<0)
            {
                var bodies=new HashSet<Collider>();foreach(var c in Physics.OverlapSphere(transform.position,.27f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))bodies.Add(c);
                foreach(var h in Physics.SphereCastAll(transform.position,.27f,d.normalized,step,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))bodies.Add(h.collider);
                float nearest=step;bool contact=false;
                foreach(var c in bodies){var a=c.GetComponentInParent<AbilitySystemComponent>();if(a&&(a.isPlayer||a.Model==null||a.Model.Tags.Has("State.Dead"))||c.GetComponentInParent<GunnerBarrel>())continue;contact=true;nearest=Mathf.Min(nearest,Vector3.Distance(transform.position,c.ClosestPoint(transform.position)));}
                transform.position+=d.normalized*nearest;if(contact){Burst();return;}
                if(d.magnitude<=step+.001f){transform.position=destination;landed=age;}
            }
            else if(age-landed>=.15f){Burst();return;}
            if(Camera.main)art.rotation=Camera.main.transform.rotation;art.localPosition=Vector3.up*(landed<0?Mathf.Sin(Mathf.Min(1,age/.5f)*Mathf.PI)*.7f:0);
            if(age>3)Burst();
        }
        private void OnDestroy(){if(material)Destroy(material);}
    }
}
