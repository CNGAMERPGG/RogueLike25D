using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(-75)]
    public sealed class EncirclementWave:MonoBehaviour
    {
        public bool autoTick=true;public Vector3 Center{get;private set;}public float InitialRadius{get;private set;}public float Radius=>Layout!=null?StopRadius+ScreenPerimeterLayout.OutsideOffset(Age):EncirclementRules.Radius(InitialRadius,Age);public ScreenPerimeterLayout Layout{get;private set;}public float StopRadius{get;private set;}public bool AtScreenEdge=>Layout!=null&&ScreenPerimeterLayout.OutsideOffset(Age)<=.001f;public float Age{get;private set;}public bool Retired{get;private set;}public bool IsHolding=>Age<EncirclementRules.Hold;
        private readonly List<WaveEnemy> members=new List<WaveEnemy>();public IReadOnlyList<WaveEnemy> Members=>members;
        public void Initialize(Vector3 center,float radius){Center=center;InitialRadius=radius;}
        public void ConfigureScreen(BossArenaBounds bounds,float phase){Layout=new ScreenPerimeterLayout(bounds,phase);StopRadius=new Vector2((bounds.MaxX-bounds.MinX)*.5f,(bounds.MaxZ-bounds.MinZ)*.5f).magnitude;InitialRadius=StopRadius+4;}public Vector3 Slot(int index,int count){var p=Layout.Slot(index,count,ScreenPerimeterLayout.OutsideOffset(Age));return new Vector3(p.X,0,p.Z);}public void Register(WaveEnemy member){members.Add(member);}
        private void Update(){if(autoTick)Tick(Time.deltaTime);}
        public void Tick(float seconds)
        {
            if(Retired||seconds<=0||PlayerProgression.ChoiceOpen)return;Age+=seconds;bool any=false;foreach(var member in members)if(member&&member.actor&&!member.actor.Model.Tags.Has("State.Dead")){any=true;break;}
            if(Age>=EncirclementRules.Lifetime||!any)Retire();
        }
        public void Retire(){if(Retired)return;Retired=true;foreach(var member in members)if(member){if(member.actor)member.actor.experienceReward=0;member.gameObject.SetActive(false);Destroy(member.gameObject);}Destroy(gameObject);}
        private void OnDestroy(){foreach(var member in members)if(member)Destroy(member.gameObject);}
    }
}