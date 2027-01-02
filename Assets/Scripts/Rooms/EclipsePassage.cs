using UnityEngine;

namespace RogueLike25D.Rooms
{
    public sealed partial class EclipseRoom
    {
        const float OpenTime=.38f, Transit=.94f, CloseTime=.26f;
        EclipseDistrict.Span passage;
        float elapsed;
        int destination,passageId;
        Vector2 startFeet,threshold,landing,exit;
        public bool Crossing=>passage!=null;
        public float GateOpening=>Crossing ? Mathf.SmoothStep(0,1,elapsed/OpenTime)*
            (1-Mathf.SmoothStep(0,1,(elapsed-OpenTime-Transit)/CloseTime)) : 0;
        float Progress=>Mathf.Clamp01((elapsed-OpenTime)/Transit);

        void CancelPassage()
        {
            passage=null;
            elapsed=0;
        }

        bool Blocked(EclipseDistrict.Span b)=>b.seal && !HasKey || b.oneWay && RoomIndex==b.b;

        bool BeginPassage(Vector2 before,Vector2 after)
        {
            var cell=plan.Coordinates(after);
            var delta=cell-plan.Coordinates(before);
            for(int i=0;i<District.bridges.Count;i++)
            {
                var b=District.bridges[i];
                bool forward=b.a==RoomIndex;
                if(!forward && b.b!=RoomIndex) continue;
                var step=forward ? b.step : -b.step;
                if(Vector2.Dot(delta,step)<=0) continue;
                var door=forward ? b.start : b.start+b.step*b.length;
                var local=cell-door;
                if(Vector2.Dot(local,step)<-.95f || Mathf.Abs(Vector2.Dot(local,b.Across))>3) continue;
                if(Blocked(b)) return true;
                passage=b;
                passageId=-i-1;
                destination=forward ? b.b : b.a;
                startFeet=before;
                threshold=District.Corner(door);
                exit=District.Corner(door+step*b.length);
                landing=District.Corner(door+step*(b.length+2));
                if(bolt) bolt.enabled=false;
                return true;
            }
            return false;
        }

        // A short acceleration ramp keeps the longest span below 540 units/s.
        static float WalkCurve(float t)
        {
            const float ramp=.15f;
            if(t<ramp) return t*t/(2*ramp*(1-ramp));
            if(t>1-ramp) return 1-(1-t)*(1-t)/(2*ramp*(1-ramp));
            return (t-ramp*.5f)/(1-ramp);
        }

        void Guide(ref Vector2 direction,ref float travel,float seconds)
        {
            if(!Crossing) return;
            elapsed+=Mathf.Clamp(seconds,0,.08f);
            // Recenter within the vestibule while the leaves retract, then walk the centre line.
            var near=threshold-(exit-threshold)*(.8f/passage.length);
            var target=elapsed<OpenTime ? Vector2.Lerp(startFeet,near,Mathf.SmoothStep(0,1,elapsed/OpenTime))
                : Vector2.Lerp(near,landing,WalkCurve(Progress));
            direction=(target-feet).normalized;
            travel=Vector2.Distance(target,feet);
        }

        void FinishPassage()
        {
            if(!Crossing || elapsed<OpenTime+Transit+CloseTime) return;
            if((feet-landing).sqrMagnitude>.1f) { ResetRunner(); return; }
            RoomIndex=destination;
            spawn=Checkpoint(RoomIndex);
            District.CloseBehind(RoomIndex);
            CancelPassage();
            ExitRequested?.Invoke("廊"+RoomIndex);
        }
    }
}
