using UnityEngine;
namespace RogueLike25D.GAS
{
    [RequireComponent(typeof(AbilitySystemComponent))]
    [DefaultExecutionOrder(60)]
    public sealed class InkPlayerVFX:MonoBehaviour
    {
        private AbilitySystemComponent actor;private WarriorCombatController combat;
        private LineRenderer shieldInk,shieldPaper,chargeInk,chargeBone,rageLeft,rageRight,dashInk,dashBone;
        private Vector3 previous;private readonly Vector3[] trail=new Vector3[9];private float trailAge=1,trailTick,age;
        public bool ChargingVisible=>chargeBone&&chargeBone.enabled;
        public bool ShieldVisible=>shieldPaper&&shieldPaper.enabled;
        public bool RageVisible=>rageLeft&&rageLeft.enabled;
        private void Awake()
        {
            if(!GetComponent<BloodBarrierVisual>())gameObject.AddComponent<BloodBarrierVisual>();actor=GetComponent<AbilitySystemComponent>();combat=GetComponent<WarriorCombatController>();previous=transform.position;
            shieldInk=InkCombatStyle.Line(transform,"Ink shield outline",InkCombatStyle.Ink,.08f,9);
            shieldPaper=InkCombatStyle.Line(transform,"Paper shield stroke",InkCombatStyle.Bone,.035f,9);
            chargeInk=InkCombatStyle.Line(transform,"Charge ink gesture",InkCombatStyle.Ink,.075f,28);
            chargeBone=InkCombatStyle.Line(transform,"Charge chalk gesture",InkCombatStyle.Bone,.03f,28);
            rageLeft=InkCombatStyle.Line(transform,"Rage torn ribbon left",InkCombatStyle.Dust,.075f,13);
            rageRight=InkCombatStyle.Line(transform,"Rage torn ribbon right",InkCombatStyle.Dust,.055f,13);
            dashInk=InkCombatStyle.Line(transform,"Dash ink wake",InkCombatStyle.Ink,.21f,trail.Length);
            dashBone=InkCombatStyle.Line(transform,"Dash chalk wake",InkCombatStyle.Bone,.08f,trail.Length);
            foreach(var line in GetComponentsInChildren<LineRenderer>()){line.enabled=false;line.widthCurve=new AnimationCurve(new Keyframe(0,0),new Keyframe(.25f,1),new Keyframe(.8f,.7f),new Keyframe(1,0));}
        }
        private void LateUpdate()
        {
            if(PlayerProgression.ChoiceOpen)return;
            if(!actor||actor.Model==null)return;age+=Time.deltaTime;bool alive=!actor.Model.Tags.Has("State.Dead");var p=transform.position;
            var cam=Camera.main;var right=cam?cam.transform.right:Vector3.right;var up=cam?cam.transform.up:Vector3.up;
            bool shield=alive&&actor.Model.Tags.Has("Buff.Warrior.Invulnerability");shieldInk.enabled=shieldPaper.enabled=shield;
            if(shield)
            {
                Vector2[] shape={new Vector2(-.5f,.6f),new Vector2(-.15f,.72f),new Vector2(.18f,.7f),new Vector2(.5f,.57f),new Vector2(.42f,.12f),new Vector2(.25f,-.35f),new Vector2(0,-.6f),new Vector2(-.35f,-.23f),new Vector2(-.5f,.6f)};
                for(int i=0;i<shape.Length;i++){var q=p+Vector3.up*1.25f+right*shape[i].x+up*shape[i].y;shieldInk.SetPosition(i,q);shieldPaper.SetPosition(i,q);}
            }
            bool charging=alive&&combat&&combat.IsCharging;chargeInk.enabled=chargeBone.enabled=charging;
            if(charging)
            {
                float f=combat.ChargeFraction;var aim=combat.LastAim;var side=Vector3.Cross(Vector3.up,aim);var tint=Color.Lerp(InkCombatStyle.Dust,InkCombatStyle.Bone,f);chargeBone.startColor=tint;chargeBone.endColor=new Color(tint.r,tint.g,tint.b,.12f);
                for(int i=0;i<28;i++){float u=i/27f,a=Mathf.Lerp(-2.4f,2.4f,u)+age*3;var q=p+Vector3.up*.10f+side*(Mathf.Sin(a)*(.47f+.12f*f))+aim*(Mathf.Cos(a)*(.47f+.12f*f));chargeInk.SetPosition(i,q);chargeBone.SetPosition(i,q);}
            }
            bool rage=alive&&actor.Model.Tags.Has("Buff.Warrior.Rage");rageLeft.enabled=rageRight.enabled=rage;
            if(rage)for(int i=0;i<13;i++)
            {
                float u=i/12f,bend=Mathf.Sin(u*8-age*7)*.06f;
                rageLeft.SetPosition(i,p+Vector3.up*(.15f+u)+right*(-.36f-bend-.08f*u));
                rageRight.SetPosition(i,p+Vector3.up*(.12f+u*.85f)+right*(.37f+bend+.08f*u));
            }
            bool dashing=alive&&actor.Model.Tags.Has("State.Dashing");
            if(dashing)
            {
                if(trailAge>.2f||Vector3.Distance(previous,p)>2)for(int i=0;i<trail.Length;i++)trail[i]=p+Vector3.up*.65f;
                trailAge=0;trailTick+=Time.deltaTime;
                if(trailTick>.016f){for(int i=trail.Length-1;i>0;i--)trail[i]=trail[i-1];trailTick=0;}
                trail[0]=p+Vector3.up*.65f;
            }
            else trailAge+=Time.deltaTime;
            bool wake=alive&&trailAge<.18f;dashInk.enabled=dashBone.enabled=wake;
            if(wake){float a=1-trailAge/.18f;var ink=InkCombatStyle.Ink;var bone=InkCombatStyle.Bone;ink.a=bone.a=a;dashInk.startColor=ink;dashInk.endColor=new Color(ink.r,ink.g,ink.b,0);dashBone.startColor=bone;dashBone.endColor=new Color(bone.r,bone.g,bone.b,0);dashInk.SetPositions(trail);dashBone.SetPositions(trail);}
            previous=p;
        }
    }
}
