using MoonForge;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    public sealed partial class EclipseRoom
    {
        public Route Journey { get; private set; }
        public int RoomIndex { get; private set; }
        public bool HasKey { get; private set; }
        public static Recipe FirstRun()=>new Recipe{模式="回环地牢",种子=48109,房间数=12,分支率=55};
        public EclipseDistrict District { get; private set; }

        public static string Facing(Route data,int from,int to)
        {
            var cells=EclipseDistrict.Coordinates(data);
            return EclipseDistrict.Direction(cells[to]-cells[from]);
        }

        public static EclipseLayout Chamber(Route route,int id)=>EclipseDistrict.MakeHall(route,id);

        Vector2 Checkpoint(int id)=>District.plan.Center(District.halls[id].center-new Vector2Int(3,3));

        public bool StartJourney(Route data,int id=0)
        {
            if(data?.房间==null || id<0 || id>=data.房间.Length) return false;
            RouteCheck.Validate(data.房间,data.配置.模式!="冒险路线");
            var district=new EclipseDistrict(data);
            var layout=ScriptableObject.CreateInstance<EclipseLayout>();
            try
            {
                layout.plan=district.plan;
                layout.posts=district.posts;
                layout.pavingSeed=district.seed;
                layout.litter=22;
                layout.accents=0;
                layout.spawn=district.plan.Center(district.halls[id].center-new Vector2Int(3,3));
                if(!ApplyPattern(layout,EclipseLayout.Pattern.Manual,district)) return false;
                Journey=data;
                RoomIndex=id;
                preview=null;
                TryingLayout=true;
                ResetRunner();
                return true;
            }
            finally { Destroy(layout); }
        }

        void CollectKey()
        {
            HasKey=true;
            District.Unlock();
        }

        void TrackHall()
        {
            var cell=plan.Cell(feet);
            if(District.halls[RoomIndex].Contains(cell)) return;
            foreach(int next in Journey.房间[RoomIndex].出口)
            {
                if(!District.halls[next].Contains(cell)) continue;
                // Close the incoming span only when the whole collision footprint is inside.
                var hall=District.halls[next];
                var local=plan.Coordinates(feet)-hall.Corner;
                if(local.x<.22f || local.y<.22f || local.x>hall.w-.22f || local.y>hall.h-.22f) continue;
                RoomIndex=next;
                spawn=Checkpoint(next);
                District.CloseBehind(next);
                ExitRequested?.Invoke("廊"+next);
                break;
            }
        }
    }
}
