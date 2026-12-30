using System;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    // Public world transform is controlled by the simulation. All poses and
    // two-bone limb solves below are in that local frame, with +Z forward.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed partial class DojoSentinel : IDisposable
    {
        static Mesh shell;
        static Material enamel;
        static int owners;
        static readonly int Flash=Shader.PropertyToID("_Flash"), Tint=Shader.PropertyToID("_BaseColor");
        static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward;
        readonly Transform[] joints=new Transform[(int)Joint.Count];
        readonly SkinnedMeshRenderer skin;
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        bool disposed, posed;
        SentinelPhase last;
        float changeTime;
        Stance previous, start;
        public Transform Body { get; }
        public Vector3 Tip => joints[(int)Joint.Glaive].TransformPoint(Z*BladeLength);

        public DojoSentinel(Transform parent)
        {
            if (!shell) shell=new Armour().Build();
            if (!enamel) enamel=new Material(Shader.Find("Moonwell/Dojo3D/ArenaStone")) {name="Moon Sentinel · enamel"};
            owners++;
            Body=new GameObject("月卫").transform;
            Body.SetParent(parent,false);
            for(int i=0;i<joints.Length;i++)
            {
                joints[i]=new GameObject(((Joint)i).ToString()).transform;
                joints[i].SetParent(Body,false);
            }
            skin=Body.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=shell;
            skin.bones=joints;
            skin.rootBone=Body;
            skin.sharedMaterial=enamel;
            skin.localBounds=new Bounds(Y,Vector3.one*8);
            skin.shadowCastingMode=ShadowCastingMode.Off;
            skin.receiveShadows=false;
            skin.lightProbeUsage=LightProbeUsage.Off;
            skin.reflectionProbeUsage=ReflectionProbeUsage.Off;
            Pose(SentinelPhase.Idle,SentinelSkill.Sweep,0,0,0,0);
        }

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            if(Body) UnityEngine.Object.Destroy(Body.gameObject);
            if(--owners!=0) return;
            if(shell) UnityEngine.Object.Destroy(shell);
            if(enamel) UnityEngine.Object.Destroy(enamel);
            shell=null;
            enamel=null;
        }

        // Spear transforms are interpolated in polar coordinates so the sweep
        // always passes in front and the hand never slips off the shaft.
        struct Stance
        {
            public Vector3 hip, torso, grip, pole, spare, left, right;
            public float head;
            public Stance(Vector3 hip,Vector3 torso,Vector3 grip, Vector3 pole,Vector3 spare,float head=0)
            {
                this.hip=hip; this.torso=torso; this.grip=grip;
                this.pole=pole; this.spare=spare; this.head=head;
                left=new Vector3(-.285f,.11f,.14f);
                right=new Vector3(.285f,.11f,-.13f);
            }
        }

        static Stance Mix(Stance a,Stance b,float k)
        {
            a.hip=Vector3.LerpUnclamped(a.hip,b.hip,k);
            a.torso=Vector3.LerpUnclamped(a.torso,b.torso,k);
            a.grip=Vector3.LerpUnclamped(a.grip,b.grip,k);
            a.pole=Vector3.LerpUnclamped(a.pole,b.pole,k);
            a.spare=Vector3.LerpUnclamped(a.spare,b.spare,k);
            a.left=Vector3.LerpUnclamped(a.left,b.left,k);
            a.right=Vector3.LerpUnclamped(a.right,b.right,k);
            a.head=LerpUnclamped(a.head,b.head,k);
            return a;
        }
        static float Ease(float t) => SmoothStep(0,1,t);

        static Stance Ready(float time)
        {
            float breath=Sin(time*2.9f);
            return new Stance(new Vector3(0,.85f+breath*.02f,0), new Vector3(6,10,0),
                new Vector3(.61f,1.02f+.036f*breath,.39f),new Vector3(52,22+2*breath,64),
                new Vector3(-.46f,1.11f+.024f*breath,.55f));
        }

        static Stance Run(float time)
        {
            float a=time*10.5f, step=Sin(a), lift=Cos(a);
            return new Stance(new Vector3(.047f*step,.851f+.078f*Abs(lift),0),new Vector3(19,9-11*step,-4*step),
                new Vector3(.66f,1.02f-.09f*lift,.38f+.24f*step),new Vector3(36+7*step,19-6*lift,61),
                new Vector3(-.52f,1.05f-.15f*step,.22f-.45f*step))
            {
                left=new Vector3(-.206f,.11f+.234f*Max(0,lift),.37f*step),
                right=new Vector3(.206f,.11f+.234f*Max(0,-lift),-.37f*step)
            };
        }

        // Each skill owns a readable silhouette: blade high behind the shoulder,
        // tip drawn level at the hip, or a broad side chamber. Impact is at 0.5.
        static Stance Prepare(SentinelSkill skill)
        {
            switch(skill)
            {
                case SentinelSkill.Slam:
                    return new Stance(new Vector3(-.07f,.90f,-.045f),new Vector3(-9,18,8),
                        new Vector3(.65f,1.98f,.01f),new Vector3(6,122,180),new Vector3(-.35f,1.33f,.61f),-3);
                case SentinelSkill.Thrust:
                    return new Stance(new Vector3(.066f,.648f,-.14f),new Vector3(18,40,-6),
                        new Vector3(.59f,.84f,-.43f),new Vector3(-7,6,79),new Vector3(-.24f,1.07f,.91f),-3);
                default:
                    return new Stance(new Vector3(.07f,.71f,-.06f),new Vector3(13,49,-8),
                        new Vector3(.95f,1.32f,-.28f),new Vector3(99,14,88),new Vector3(-.25f,1.36f,.78f));
            }
        }

        static Stance Impact(SentinelSkill skill)
        {
            switch(skill)
            {
                case SentinelSkill.Slam:
                    return new Stance(new Vector3(-.20f,.61f,-.08f),new Vector3(34,-26,6),
                        new Vector3(.58f,1.48f,.058f),new Vector3(-28,-49,180),new Vector3(-.88f,.73f,-.22f),13);
                case SentinelSkill.Thrust:
                    return new Stance(new Vector3(0,.70f,.11f),new Vector3(24,-34,-5),
                        new Vector3(.31f,1.12f,.63f),new Vector3(-8,2,94),new Vector3(-.86f,.87f,-.39f));
                default:
                    return new Stance(new Vector3(.032f,.74f,.081f),new Vector3(18,-18,5),
                        new Vector3(.20f,1.07f,1.01f),new Vector3(-4,-3,91),new Vector3(-.77f,.87f,-.09f));
            }
        }

        static Stance Follow(SentinelSkill skill)
        {
            if(skill==SentinelSkill.Sweep)
                return new Stance(new Vector3(-.12f,.685f,.052f),new Vector3(16,-62,11),
                    new Vector3(-.47f,.86f,.586f),new Vector3(-101,-11,101),new Vector3(-.59f,1.04f,-.55f));
            Stance s=Impact(skill);
            if(skill==SentinelSkill.Slam)
            {
                s.hip.y-=.06f;
                s.torso.x+=7;
                s.grip+=new Vector3(-.04f,-.25f,.02f);
                s.pole.y+=11;
            }
            else
            {
                s.torso.x-=9;
                s.pole.y-=10;
                s.grip+=new Vector3(.16f,-.16f,-.28f);
            }
            return s;
        }

        static Stance Attack(SentinelPhase phase,SentinelSkill skill,float t,Stance ready)
        {
            if(phase==SentinelPhase.Windup)
            {
                var s=Mix(ready,Prepare(skill),Ease(t*1.42f));
                s.hip.y-=.054f*Sin(t*PI);
                return s;
            }
            if(phase==SentinelPhase.Strike)
            {
                var middle=Impact(skill);
                if(t<.5f)
                {
                    float u=t*2;
                    return Mix(Prepare(skill),middle,skill==SentinelSkill.Sweep?u*u:Ease(u*u));
                }
                float end=(1-t)*2;
                return Mix(middle,Follow(skill),1-end*end);
            }
            // The sweeping pole unwinds low, then rises. Hammer strikes pause on the floor.
            return Mix(Follow(skill),ready,Ease((t-.12f)/.88f));
        }

        static Stance Kneel()
        {
            return new Stance(new Vector3(0,.48f,.01f),new Vector3(27,-12,-8),
                new Vector3(.56f,.54f,.30f),new Vector3(76,-13,77),new Vector3(-.52f,.26f,.48f),35)
            { right=new Vector3(.24f,.11f,-.48f),left=new Vector3(-.27f,.11f,.36f) };
        }

        static Stance Fallen()
        {
            return new Stance(new Vector3(0,.31f,-.21f),new Vector3(-82,0,5),
                new Vector3(.72f,.16f,-.17f),new Vector3(128,0,91),new Vector3(-.61f,.16f,-.26f),-51)
            { right=new Vector3(.32f,.13f,.60f),left=new Vector3(-.41f,.14f,.48f) };
        }

        static Stance Sample(SentinelPhase phase,SentinelSkill skill,float t,float time)
        {
            var ready=Ready(time);
            switch(phase)
            {
                case SentinelPhase.Chase: return Run(time);
                case SentinelPhase.Windup: case SentinelPhase.Strike: case SentinelPhase.Recover:
                    return Attack(phase,skill,t,ready);
                case SentinelPhase.Hurt:
                    var hurt=new Stance(new Vector3(0,.76f,-.14f),new Vector3(-18,-18,14),
                        new Vector3(.76f,.84f,.22f),new Vector3(71,8,88),new Vector3(-.70f,1.39f,.22f),-16);
                    return Mix(hurt,ready,Ease((t-.21f)/.79f));
                case SentinelPhase.Airborne:
                    return new Stance(new Vector3(0,.83f,0),new Vector3(-36,13,-15),
                        new Vector3(.74f,1.04f,-.23f),new Vector3(81,-21,112),new Vector3(-.66f,1.50f,-.38f),-13)
                    {left=new Vector3(-.27f,.32f,.40f), right=new Vector3(.28f,.17f,-.15f)};
                case SentinelPhase.Broken:
                    var collapsed=Kneel();
                    collapsed.head+=Sin(t*PI*6)*7*(1-t);
                    return Mix(collapsed,ready,Ease((t-.77f)/.23f));
                case SentinelPhase.Down: return Mix(ready,Fallen(),Ease(t*2.75f));
                case SentinelPhase.Respawn: return Mix(Fallen(),ready,Ease(t));
                default: return ready;
            }
        }

        void At(Joint j,Vector3 p,Quaternion rotation) =>
            joints[(int)j].SetLocalPositionAndRotation(p,rotation);

        // Symmetric two-link solve. The elbow pole points out and back, the
        // knee pole forward. The grip is the actual end effector, never a
        // child of a separately animated wrist.
        void Limb(Joint upper,Joint lower,Vector3 a,Vector3 b,Vector3 pole,float length)
        {
            var delta=b-a;
            var horizontal=Vector3.ProjectOnPlane(pole,delta).normalized;
            var middle=(a+b)*.5f+horizontal*Sqrt(Max(.0025f,length*length-.25f*delta.sqrMagnitude));
            Link(upper,a,middle);
            Link(lower,middle,b);
        }

        void Link(Joint part,Vector3 startPoint,Vector3 endPoint)
        {
            Vector3 axis=endPoint-startPoint;
            Vector3 front=Abs(axis.normalized.z)>.94f ? Y : Z;
            var node=joints[(int)part];
            node.SetLocalPositionAndRotation(startPoint,Quaternion.LookRotation(Vector3.ProjectOnPlane(front,axis),axis));
            node.localScale=new Vector3(1,axis.magnitude,1);
        }

        void Place(Stance s,float time)
        {
            var chest=Quaternion.Euler(s.torso);
            var pelvis=Quaternion.Euler(0,s.torso.y*.27f,0);
            At(Joint.Chest,s.hip,chest);
            var look=Quaternion.Euler(-15+s.head+s.torso.x*.32f,s.torso.y*.32f,s.torso.z*.57f);
            At(Joint.Head,s.hip+chest*(Y*.974f+Z*.039f),look);
            At(Joint.Glaive,s.grip,Quaternion.Euler(-s.pole.y,s.pole.x,s.pole.z));
            At(Joint.Cord,s.hip+chest*(Y*.50f-Z*.275f),
                chest*Quaternion.Euler(10*Sin(5*time)-8,-s.torso.y*.22f,Sin(time*3)*9));
            for(int i=-1;i<=1;i+=2)
            {
                bool r=i>0;
                Vector3 shoulder=s.hip+chest*(Y*.465f+X*(.45f*i));
                Limb(r?Joint.RArm:Joint.LArm,r?Joint.RBracer:Joint.LBracer,shoulder,r?s.grip:s.spare,
                    new Vector3(.8f*i,-.59f,-.75f),.448f);
                var ankle=r?s.right:s.left;
                Limb(r?Joint.RThigh:Joint.LThigh,r?Joint.RShin:Joint.LShin,
                    s.hip+pelvis*X*(i*.235f),ankle,new Vector3(i*.31f,0,1),.435f);
                At(r?Joint.RFoot:Joint.LFoot,ankle,Quaternion.Euler(0,11*i,0));
            }
        }

        public void Pose(SentinelPhase phase,SentinelSkill skill,float progress,float time,float flash,float frost)
        {
            var next=Sample(phase,skill,Clamp01(progress),time);
            if(!posed || phase!=last || time<changeTime)
            {
                start=posed ? previous : next;
                changeTime=time;
                last=phase;
                posed=true;
            }
            // Strike starts at the exact wind-up pose. Never blend across its
            // contact frame. A flinch, launch, or stagger can interrupt any pose.
            float blend=phase switch
            {
                SentinelPhase.Strike or SentinelPhase.Recover or SentinelPhase.Respawn => 0,
                SentinelPhase.Hurt => .047f, _ => .094f
            };
            if(blend>0 && time-changeTime<blend)
                next=Mix(start,next,Ease((time-changeTime)/blend));
            Place(next,time);
            previous=next;
            block.SetFloat(Flash,Clamp01(flash+.23f*frost));
            block.SetColor(Tint,Color.Lerp(Color.white,new Color(.44f,.94f,1.29f),Clamp01(frost)));
            skin.SetPropertyBlock(block);
        }
    }
}
