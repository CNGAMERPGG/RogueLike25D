using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(-75)]
    public sealed class EncirclementWave:MonoBehaviour
    {
        public bool autoTick=true;public Vector3 Center{get;private set;}public float InitialRadius{get;private set;}public float Radius=>EncirclementRules.Radius(InitialRadius,Age);public float Age{get;private set;}public bool Retired{get;private set;}public bool IsHolding=>Age<EncirclementRules.Hold;
        private readonly List<WaveEnemy> members=new List<WaveEnemy>();public IReadOnlyList<WaveEnemy> Members=>members;
        public void Initialize(Vector3 center,float radius){Center=center;InitialRadius=radius;}
        public void Register(WaveEnemy member){members.Add(member);}
        private void Update(){if(autoTick)Tick(Time.deltaTime);}
        public void Tick(float seconds)
        {
            if(Retired||seconds<=0||PlayerProgression.ChoiceOpen)return;Age+=seconds;bool any=false;foreach(var member in members)if(member&&member.actor&&!member.actor.Model.Tags.Has("State.Dead")){any=true;break;}
            if(Age>=EncirclementRules.Lifetime||!any)Retire();
        }
        public void Retire(){if(Retired)return;Retired=true;foreach(var member in members)if(member){member.gameObject.SetActive(false);Destroy(member.gameObject);}Destroy(gameObject);}
        private void OnDestroy(){foreach(var member in members)if(member)Destroy(member.gameObject);}
    }
}