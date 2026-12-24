using UnityEngine;
namespace RogueLike25D.GAS
{
    [RequireComponent(typeof(AbilitySystemComponent))]
    public sealed class EnemyRangedCombat:MonoBehaviour
    {
        public const string AbilityId="Enemy.EmberBolt";
        public const float AttackDistance=10.5f,PreferredDistance=8f,RetreatDistance=4f;
        private AbilitySystemComponent actor;
        private LineRenderer warning;
        private Material ornamentMaterial;
        private Transform orb;
        private Vector3 lockedAim=Vector3.back;
        private double firstAttack;
        public int CastsStarted{get;private set;}
        public int ShotsFired{get;private set;}
        public bool TelegraphVisible=>warning&&warning.enabled;
        private void Awake()
        {
            actor=GetComponent<AbilitySystemComponent>();
            ornamentMaterial=EnemyHitReaction.CreateMaterial(new Color(1,0.52f,0.08f));
            var eye=GameObject.CreatePrimitive(PrimitiveType.Sphere);eye.name="Ember focus";
            eye.transform.SetParent(transform,false);eye.transform.localPosition=new Vector3(0,0.55f,-0.55f);eye.transform.localScale=Vector3.one*0.42f;
            var collider=eye.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
            eye.GetComponent<Renderer>().sharedMaterial=ornamentMaterial;orb=eye.transform;
            var brim=GameObject.CreatePrimitive(PrimitiveType.Cylinder);brim.name="Caster silhouette";
            brim.transform.SetParent(transform,false);brim.transform.localPosition=new Vector3(0,0.8f,0);brim.transform.localScale=new Vector3(1.18f,0.06f,1.18f);
            var brimCollider=brim.GetComponent<Collider>();brimCollider.enabled=false;Destroy(brimCollider);
            brim.GetComponent<Renderer>().sharedMaterial=ornamentMaterial;
            var line=new GameObject("Locked shot telegraph",typeof(LineRenderer));line.transform.SetParent(transform,false);
            warning=line.GetComponent<LineRenderer>();warning.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");
            warning.positionCount=2;warning.useWorldSpace=true;warning.widthMultiplier=0.025f;
            warning.startColor=new Color(1,0.3f,0.05f,0.65f);warning.endColor=new Color(1,0.7f,0.2f,0.2f);warning.enabled=false;
        }
        public void Initialize(){firstAttack=actor.Model.Time+0.9;}
        public void RegisterShot(){ShotsFired++;}
        public void Tick(AbilitySystemComponent player)
        {
            if(!player||actor.Model==null||actor.Model.Tags.Has("State.Dead")||actor.Model.Tags.Has("State.Casting"))return;
            var delta=player.transform.position-transform.position;delta.y=0;float distance=delta.magnitude;
            if(distance<0.01f)return;var direction=delta/distance;
            if(orb)orb.localPosition=new Vector3(direction.x*0.55f,0.55f,direction.z*0.55f);
            if(distance>PreferredDistance)Move(direction,1);
            else if(distance<RetreatDistance)Move(-direction,0.8f);
            if(distance>AttackDistance||actor.Model.Time<firstAttack||actor.Model.CooldownRemaining(AbilityId)>0)return;
            foreach(var hit in Physics.RaycastAll(transform.position+Vector3.up*0.85f,direction,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(hit.collider&&!hit.collider.GetComponentInParent<AbilitySystemComponent>())return;
            var result=actor.TryActivate(AbilityId,null,new AbilityTargetData(player.transform.position,direction));
            if(result.Succeeded){lockedAim=direction;CastsStarted++;}
        }
        private void Move(Vector3 direction,float multiplier)
        {
            var body=GetComponent<CharacterController>();if(body&&body.enabled)body.Move(direction*actor.Model.Attributes.Get("MoveSpeed")*multiplier*Time.deltaTime+Vector3.down*Time.deltaTime);
        }
        private void LateUpdate()
        {
            if(!warning||!actor||actor.Model==null)return;
            warning.enabled=!actor.Model.Tags.Has("State.Dead")&&actor.Model.Tags.Has("State.Casting");
            if(warning.enabled){var start=transform.position+Vector3.up*0.85f+lockedAim*0.4f;warning.SetPosition(0,start);warning.SetPosition(1,start+lockedAim*AttackDistance);}
        }
        private void OnDestroy(){if(ornamentMaterial)Destroy(ornamentMaterial);}
    }
}
