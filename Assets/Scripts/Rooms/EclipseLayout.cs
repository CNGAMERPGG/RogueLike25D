using UnityEngine;

namespace RogueLike25D.Rooms
{
    [CreateAssetMenu(menuName="MoonForge/Sanctuary layout")]
    public sealed class EclipseLayout : ScriptableObject
    {
        public const float HalfWidth=1080, HalfHeight=450, Clearance=60, Inset=66;
        public const int MaxPosts=16;

        [InspectorName("出生点")] public Vector2 spawn;
        [InspectorName("水晶柱坐标")] public Vector2[] posts = {
            new(-760,36), new(755,46), new(-310,241), new(315,244)
        };

        public static bool Inside(Vector2 p,float inset) =>
            Mathf.Abs(p.x)*HalfHeight/HalfWidth+Mathf.Abs(p.y)<=HalfHeight-inset;

        public bool Validate(out string error)
        {
            error=null;
            if (!Inside(spawn,Inset)) error="出生点越过行走边界";
            else if (posts==null || posts.Length>MaxPosts) error="水晶柱最多 16 根";
            else for (int i=0;i<posts.Length;i++)
            {
                if (!Inside(posts[i],70)) error=$"第 {i+1} 根柱子太靠近墙边";
                else if (Vector2.Distance(posts[i],spawn)<Clearance) error=$"第 {i+1} 根柱子挡住出生点";
                else for (int j=0;j<i;j++)
                    if (Vector2.Distance(posts[i],posts[j])<Clearance*2)
                    {
                        error=$"第 {i+1} 和 {j+1} 根柱子间距不足";
                        break;
                    }
                if (error!=null) break;
            }
            return error==null;
        }
    }
}
