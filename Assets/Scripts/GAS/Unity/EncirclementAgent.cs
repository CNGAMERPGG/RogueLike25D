using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class EncirclementAgent:MonoBehaviour
    {
        public EncirclementWave Wave{get;private set;}public Vector3 InwardDirection{get;private set;}
        private int slotIndex,slotCount;public Vector3 Slot=>Wave?(Wave.Layout!=null&&slotCount>0?Wave.Slot(slotIndex,slotCount):Wave.Center-InwardDirection*Wave.Radius):transform.position;
        private AbilitySystemComponent actor;private CharacterController body;private float attackIn;
        public void Initialize(EncirclementWave wave,Vector3 outward,int index=-1,int count=0){Wave=wave;slotIndex=index;slotCount=count;InwardDirection=-outward.normalized;actor=GetComponent<AbilitySystemComponent>();body=GetComponent<CharacterController>();GetComponent<WardenPaperAnimator>().SetFacing(InwardDirection);}
        private void Update(){Step(Time.deltaTime);}
        public void Step(float seconds)
        {
            if(seconds<=0||PlayerProgression.ChoiceOpen||!actor||actor.Model==null||!Wave||Wave.Retired||!body.enabled||actor.Model.Tags.Has("State.Dead")||actor.Model.Tags.Has("State.Stunned")||actor.Model.Tags.Has("State.Rooted")||actor.Model.Tags.Has("State.HitReact")||actor.Model.Tags.Has("State.Airborne")||actor.Model.Tags.Has("State.Casting"))return;
            var delta=Slot-transform.position;delta.y=0;float distance=delta.magnitude;if(!Wave.IsHolding&&distance>.07f){var direction=WoodlandNavigation.Steer(actor,body,delta.normalized);body.Move(direction*Mathf.Min(distance,actor.Model.Attributes.Get("MoveSpeed")*seconds)+Vector3.down*seconds);actor.LastMoveDirection=direction;}
            attackIn-=seconds;if(attackIn>0)return;var player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer&&a.Model!=null&&!a.Model.Tags.Has("State.Dead"));if(!player)return;
            if(Vector3.Distance(player.transform.position,transform.position)<=3.4f){actor.TryActivate(actor.abilities[0].abilityId,player);attackIn=.2f;}
        }
    }
}