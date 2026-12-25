using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class BossThreat:MonoBehaviour
    {
        public enum Shape{Circle,Sweep,Pulse}
        private static readonly List<BossThreat> active=new List<BossThreat>();public static IReadOnlyList<BossThreat> Active=>active;
        public AbilitySystemComponent Owner{get;private set;}public Shape Kind{get;private set;}public float Age=>age;public Vector3 Center=>center;public bool Hit{get;private set;}
        private AbilitySystemComponent player;private Vector3 center,aim;private float radius,delay,damage,duration,age,maxRadius;private LineRenderer line;private bool resolved;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void Reset(){active.Clear();}
        private void OnEnable(){active.Add(this);}private void OnDisable(){active.Remove(this);}
        public static BossThreat Spawn(AbilitySystemComponent owner,Shape shape,Vector3 center,Vector3 aim,float radius,float delay,float damage,float duration=1.3f)
        {
            var go=new GameObject("Spider "+shape+" threat");var effect=go.AddComponent<BossThreat>();effect.Owner=owner;effect.Kind=shape;effect.center=center;effect.aim=aim.normalized;effect.radius=radius;effect.delay=delay;effect.damage=damage;effect.duration=duration;effect.maxRadius=radius;effect.player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);effect.line=InkCombatStyle.Line(go.transform,"Readable danger boundary",new Color(.72f,.34f,.22f),.085f,65);if(shape==Shape.Pulse&&delay>0)effect.line.enabled=false;else effect.Draw(center,radius,shape==Shape.Sweep?Quaternion.AngleAxis(-110,Vector3.up)*aim:aim,shape==Shape.Sweep?55:360);return effect;
        }
        private void Update()
        {
            if(!Owner||Owner.Model==null||Owner.Model.Tags.Has("State.Dead")){Destroy(gameObject);return;}if(Time.deltaTime<=0||PlayerProgression.ChoiceOpen)return;age+=Time.deltaTime;float t=Mathf.Max(0,age-delay);bool alive=player&&player.Model!=null&&!player.Model.Tags.Has("State.Dead");var delta=alive?player.transform.position-center:Vector3.one*999;delta.y=0;
            if(Kind==Shape.Circle)
            {
                Draw(center,radius,Vector3.forward,360);line.startColor=line.endColor=age<delay?new Color(.72f,.34f,.22f,.65f):InkCombatStyle.Bone;
                if(age>=delay&&!resolved){resolved=true;if(alive&&delta.magnitude<=radius+.35f){float dealt=DamageExecution.Apply(Owner.Model,player.Model,damage,"Damage.Boss.Silk");Hit=dealt>0;if(Hit)player.Model.ApplyEffect(new GameplayEffectDefinition{Id="Debuff.Boss.Silk",Duration=EffectDuration.Timed,DurationSeconds=2,GrantedTags=new[]{"Debuff.BossSilk"},Modifiers=new[]{new GameplayModifier("MoveSpeed",ModifierOperation.Multiply,.65f)}},Owner.Model);}GameAudio.Play(CombatSound.Arc,center,.45f);}if(age>delay+.32f)Destroy(gameObject);
            }
            else if(Kind==Shape.Sweep)
            {
                var direction=Quaternion.AngleAxis(-110+220*Mathf.Clamp01(t/duration),Vector3.up)*aim;Draw(center,radius,direction,55);if(age>=delay&&alive&&!Hit&&ArcSlashRules.InSector(Vector3.Dot(delta,direction),Vector3.Dot(delta,Vector3.Cross(Vector3.up,direction)),.35f,radius,55))Hit=DamageExecution.Apply(Owner.Model,player.Model,damage,"Damage.Boss.Scythe")>0;if(t>duration)Destroy(gameObject);
            }
            else
            {
                if(age<delay){line.enabled=false;return;}line.enabled=true;float r=t*5.5f;Draw(center,r,aim,300,180);if(alive&&!Hit&&Mathf.Abs(delta.magnitude-r)<.65f&&Vector3.Angle(delta,aim)>30)Hit=DamageExecution.Apply(Owner.Model,player.Model,damage,"Damage.Boss.Eclipse")>0;if(r>maxRadius)Destroy(gameObject);
            }
        }
        private void Draw(Vector3 point,float reach,Vector3 forward,float angle,float rotation=0){for(int i=0;i<65;i++){var ray=Quaternion.AngleAxis(rotation-angle*.5f+angle*i/64f,Vector3.up)*forward;line.SetPosition(i,point+ray*reach+Vector3.up*.07f);}}
        public static void Clear(AbilitySystemComponent owner){foreach(var threat in active.ToArray())if(threat&&threat.Owner==owner){threat.gameObject.SetActive(false);Destroy(threat.gameObject);}}
    }
}