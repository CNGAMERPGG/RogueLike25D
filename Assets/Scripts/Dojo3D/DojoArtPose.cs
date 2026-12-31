using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    internal enum DojoArt
    {
        None, Ember, Curl, Spire, Bolt, Wire, Seam, Comb, Hook,
        Vortex, Cross, Fan, Wake, Shatter, Tunnel, Flash, Wedge
    }

    internal readonly struct DojoArtSpec
    {
        public readonly DojoArt art;
        public readonly DojoElement element;
        public readonly bool fused;

        public DojoArtSpec(DojoArt art,DojoElement element,bool fused)
        {
            this.art=art;
            this.element=element;
            this.fused=fused;
        }

        public static bool Supports(DojoArt art) => art is DojoArt.Ember or DojoArt.Curl or
            DojoArt.Spire or DojoArt.Bolt or DojoArt.Cross or DojoArt.Shatter or DojoArt.Tunnel or DojoArt.Wedge;
    }

    // Add to the sampled skeleton BEFORE the normal transition blend. The
    // hips, feet, weapon socket, root travel and cut timestamps stay authored.
    internal readonly struct DojoArtPose
    {
        internal enum Joint { Other, Chest, Head, Shoulder, Offhand, Wrist }
        public static Joint Bind(string name) => name switch
        {
            "Chest"=>Joint.Chest, "Head"=>Joint.Head, "Arm_R"=>Joint.Shoulder,
            "Arm_L"=>Joint.Offhand, "Hand_R"=>Joint.Wrist, _=>Joint.Other
        };

        readonly Vector3 body, swing;
        readonly float roll, elbow, grip;

        // Torso pitch/yaw/lean, shoulder lift, shoulder sweep, grip roll,
        // counterbalance. Three distinct poses per gesture, clocked to contact.
        readonly struct Key
        {
            public readonly Vector3 chest, arm;
            public readonly float balance;
            public Key(float x,float y,float z,float lift,float sweep,float twist,float counter)
            {
                chest=new Vector3(x,y,z);
                arm=new Vector3(lift,sweep,twist);
                balance=counter;
            }
        }

        static (Key load,Key strike,Key follow) Keys(DojoArt art) => art switch
        {
            DojoArt.Ember => (new(17,24,-12,-19,11,18,25), new(13,-5,-15,-14,7,-12,-22), new(-4,-22,6,16,-8,-35,-28)),
            DojoArt.Curl => (new(4,-24,13,14,-13,-34,-30), new(-6,8,16,4,11,20,16), new(9,25,-6,-14,21,41,35)),
            DojoArt.Spire => (new(20,-8,-12,-24,-6,-8,12), new(9,3,-7,-9,3,9,-16), new(-14,9,5,23,-4,22,-23)),
            DojoArt.Bolt => (new(-17,4,2,24,-5,-12,-22), new(16,-6,4,-13,2,8,27), new(22,5,-8,-17,0,11,24)),
            DojoArt.Wire => (new(9,19,-5,-5,24,-18,29), new(13,-7,-3,3,0,4,-24), new(4,-4,1,2,4,12,-15)),
            DojoArt.Seam => (new(-6,27,-17,19,12,16,34), new(15,-6,-18,-14,-8,-11,8), new(19,-22,-3,-12,-9,-38,-25)),
            DojoArt.Comb => (new(18,23,-14,-21,20,-20,12), new(11,-13,-10,-12,-6,7,-20), new(-10,-19,4,19,-6,25,-31)),
            DojoArt.Hook => (new(11,-16,5,-12,-14,-19,-12), new(13,6,-9,-9,12,14,24), new(-3,23,-12,14,17,37,38)),
            DojoArt.Vortex => (new(13,-26,13,-15,-22,-29,-26), new(-13,15,19,16,13,25,24), new(12,27,-10,-20,19,39,34)),
            DojoArt.Cross => (new(19,-9,9,21,-4,-49,-29), new(22,5,-9,-20,5,-32,35), new(17,16,-14,-9,8,-18,14)),
            DojoArt.Fan => (new(7,21,10,6,13,8,-23), new(15,-9,4,-14,3,15,24), new(0,-24,-12,11,-22,-34,34)),
            DojoArt.Wake => (new(19,27,-17,-23,24,17,32), new(12,9,-15,-16,15,-9,13), new(-9,-28,6,21,-16,-30,-34)),
            DojoArt.Shatter => (new(12,-22,7,-7,-20,-23,-37), new(6,14,-11,6,10,39,28), new(-6,20,6,13,16,52,32)),
            DojoArt.Tunnel => (new(11,25,-13,-12,21,-36,30), new(16,-8,11,6,2,17,-36), new(5,-20,14,10,-11,46,-32)),
            DojoArt.Flash => (new(10,-14,7,-6,-12,-14,-13), new(-6,12,3,7,14,15,29), new(-8,19,5,9,16,21,33)),
            DojoArt.Wedge => (new(20,12,-11,-14,9,-19,22), new(16,-11,-14,-17,4,-12,11), new(-13,-18,8,22,-12,35,-28)),
            _ => default
        };

        public DojoArtPose(DojoArt art,DojoActor.Move move,float time)
        {
            var keys=Keys(art);
            int i=0;
            var cuts=move.cuts;
            // Meet at the same neutral offset midway between consecutive cuts,
            // including the short intervals of a five-point thrust.
            while(i+1<cuts.Length && time>(cuts[i].hit+cuts[i+1].hit)*.5f) i++;
            var c=cuts[i];
            float start=i==0 ? 0 : .5f*(cuts[i-1].hit+c.hit);
            float end=i+1<cuts.Length ? .5f*(c.hit+cuts[i+1].hit) : move.join;
            float prep=InverseLerp(start,c.hit,time);
            float outTime=InverseLerp(c.hit,end,time);
            float hold=art is DojoArt.Bolt or DojoArt.Flash ? .83f :
                art is DojoArt.Spire or DojoArt.Wedge ? .7f : .56f;
            float wind=SmoothStep(0,1,InverseLerp(0,hold,prep));
            float snap=SmoothStep(0,1,InverseLerp(hold,1,prep));
            float release=art is DojoArt.Wire or DojoArt.Flash ? .4f : .04f;
            float finish=SmoothStep(0,1,InverseLerp(release,release+.34f,outTime));
            float fade=1-SmoothStep(0,1,InverseLerp(Max(.53f,release+.34f),1,outTime));
            float a=wind*(1-snap), b=snap*(1-finish)*fade, d=finish*fade;
            float weight=Min(1,(end-start)/.32f);
            body=(keys.load.chest*a+keys.strike.chest*b+keys.follow.chest*d)*weight;
            var arm=(keys.load.arm*a+keys.strike.arm*b+keys.follow.arm*d)*weight;
            swing=new Vector3(-arm.x,arm.y,0);
            roll=arm.z;
            elbow=(keys.load.balance*a+keys.strike.balance*b+keys.follow.balance*d)*weight;
            // During a sword ride the blade is a footboard. Leave the support
            // chain planted and make the free arm carry the banking silhouette.
            grip=move.key=="thrust" && move.rank==6 ? 0 : 1;
        }

        public Quaternion Apply(Joint joint,Quaternion local,Quaternion basis)
        {
            if (joint==Joint.Chest) return local*Quaternion.Euler(body*grip);
            if (joint==Joint.Head) return local*Quaternion.Euler(-.58f*body);
            if (joint==Joint.Offhand) return local*Quaternion.Euler(elbow,0,elbow*.67f);
            if (joint==Joint.Wrist) return local*Quaternion.Euler(0,roll*grip,0);
            if (joint!=Joint.Shoulder || grip==0) return local;
            return basis*Quaternion.Euler(swing)*Quaternion.Inverse(basis)*local;
        }
    }
}
