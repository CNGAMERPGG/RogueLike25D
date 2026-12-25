using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(-75)]
    public sealed class EncirclementWave:MonoBehaviour
    {
        private float arrivedAt=-1;public bool EdgeReached=>arrivedAt>=0;public float EdgeRestAge=>EdgeReached?Mathf.Max(0,Age-arrivedAt):0;public bool Resuming=>EdgeReached&&EdgeRestAge>EncirclementRules.EdgeHold;public bool autoTick=true;public Vector3 Center{get;private set;}public float InitialRadius{get;private set;}public float Radius=>Layout!=null?(EdgeReached?EncirclementRules.ResumedRadius(StopRadius,EdgeRestAge):StopRadius+ScreenCircleLayout.OutsideOffset(Age)):EncirclementRules.Radius(InitialRadius,Age);public ScreenCircleLayout Layout{get;private set;}public float StopRadius{get;private set;}public bool AtScreenEdge=>Layout!=null&&ScreenCircleLayout.OutsideOffset(Age)<=.001f&&!Resuming;public float Age{get;private set;}public bool Retired{get;private set;}public bool IsHolding=>Age<EncirclementRules.Hold;
        private readonly List<WaveEnemy> members=new List<WaveEnemy>();public IReadOnlyList<WaveEnemy> Members=>members;
        public void Initialize(Vector3 center,float radius){Center=center;InitialRadius=radius;}
        public void ConfigureScreen(BossArenaBounds bounds,float phase,float depthScale){Layout=new ScreenCircleLayout(bounds,phase,depthScale);StopRadius=Layout.Radius;InitialRadius=StopRadius+4;}public Vector3 Slot(int index,int count){var p=Layout.SlotAtRadius(index,count,Radius);return new Vector3(p.X,0,p.Z);}public void Register(WaveEnemy member){var body=member.GetComponent<CharacterController>();foreach(var other in members)if(other){var cc=other.GetComponent<CharacterController>();if(body&&cc)Physics.IgnoreCollision(body,cc,true);}members.Add(member);}
        private void Update(){if(autoTick)Tick(Time.deltaTime);}
        public void Tick(float seconds)
        {
            if(Retired||seconds<=0||PlayerProgression.ChoiceOpen)return;Age+=seconds;bool any=false;foreach(var member in members)if(member&&member.actor&&!member.actor.Model.Tags.Has("State.Dead")){any=true;break;}
            if(Layout!=null&&!EdgeReached&&ScreenCircleLayout.OutsideOffset(Age)<=.001f){int living=0,close=0;foreach(var member in members)if(member&&member.actor&&!member.actor.Model.Tags.Has("State.Dead")){living++;var delta=member.transform.position-member.GetComponent<EncirclementAgent>().Slot;delta.y=0;if(delta.magnitude<=.8f)close++;}if(living>0&&(close>=Mathf.CeilToInt(living*.8f)))arrivedAt=Age;}if(Age>=EncirclementRules.Lifetime||!any)Retire();
        }
        public void Retire(){if(Retired)return;Retired=true;foreach(var member in members)if(member){if(member.actor)member.actor.experienceReward=0;member.gameObject.SetActive(false);Destroy(member.gameObject);}Destroy(gameObject);}
        private void OnDestroy(){foreach(var member in members)if(member)Destroy(member.gameObject);}
    }
}