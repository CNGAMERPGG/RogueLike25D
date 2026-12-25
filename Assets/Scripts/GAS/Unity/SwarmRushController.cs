using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class SwarmRushController:MonoBehaviour
    {
        public Vector3 LockedTarget{get;private set;}public Vector3 Heading{get;private set;}public bool Departed{get;private set;}
        private EnemyWaveDirector director;private AbilitySystemComponent actor;private CharacterController body;private float age,exitRadius,damage;
        public void Initialize(EnemyWaveDirector director,Vector3 target,Vector3 direction,float radius,float damage){this.director=director;LockedTarget=target;Heading=direction;exitRadius=radius;this.damage=damage;actor=GetComponent<AbilitySystemComponent>();body=GetComponent<CharacterController>();UnitPhasing.Begin(actor,18,true);}
        private void Update(){Step(Time.deltaTime);}
        public void Step(float seconds)
        {
            if(Departed||seconds<=0||PlayerProgression.ChoiceOpen||!actor||actor.Model==null||actor.Model.Tags.Has("State.Dead"))return;age+=seconds;
            if(age>=16){Leave();return;}if(actor.Model.Tags.Has("State.Stunned")||actor.Model.Tags.Has("State.Rooted"))return;
            var direction=WoodlandNavigation.Steer(actor,body,Heading);body.Move(direction*actor.Model.Attributes.Get("MoveSpeed")*seconds+Vector3.down*seconds);actor.LastMoveDirection=Heading;
            if(director)director.TryRushContact(actor,damage);
            if(Vector3.Dot(transform.position-LockedTarget,Heading)>exitRadius){var cam=Camera.main;if(!cam||!GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(cam),new Bounds(transform.position+Vector3.up,new Vector3(1.5f,2.8f,1.5f))))Leave();}
        }
        private void Leave(){Departed=true;gameObject.SetActive(false);Destroy(gameObject);}
    }
}