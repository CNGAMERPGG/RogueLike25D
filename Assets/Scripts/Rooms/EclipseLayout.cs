using UnityEngine;

namespace RogueLike25D.Rooms
{
    [CreateAssetMenu(menuName="MoonForge/Sanctuary layout")]
    public sealed class EclipseLayout : ScriptableObject
    {
        public const float Clearance=60, Inset=66;
        public const int MaxPosts=16;

        public enum Span { [InspectorName("20 格")] Small=20, [InspectorName("24 格")] Standard=24,
            [InspectorName("28 格")] Large=28, [InspectorName("32 格")] Grand=32 }
        [InspectorName("右侧墙长")] public Span columns=Span.Standard;
        [InspectorName("左侧墙长")] public Span rows=Span.Standard;
        [InspectorName("铺砖种子")] public int pavingSeed=48109;
        [InspectorName("雕花砖比例"),Range(0,20)] public int accents=4;
        public EclipseGrid Grid => new EclipseGrid((int)columns,(int)rows);
        [Header("圣堂装饰")]
        [InspectorName("入口月纹地毯")] public bool carpet=true;
        [InspectorName("月纹挂旗")] public bool banners=true;
        [Range(0,1),InspectorName("旗摆幅度")] public float breeze=.6f;
        [InspectorName("装饰种子")] public int decorSeed=718;
        [Range(0,100), InspectorName("墙边碎石落叶")] public int litter=46;
        [Header("环境效果")]
        [Range(0,1), InspectorName("深渊云雾")] public float mist=.52f;
        [Range(0,1), InspectorName("月光与水晶")] public float lightPower=.68f;
        [Range(0,1), InspectorName("漂浮光尘")] public float motes=.48f;
        [Range(0,1), InspectorName("脚步尘屑")] public float footsteps=.55f;
        public Vector4 Environment => new(mist,lightPower,motes,footsteps);
        [Range(0,1), InspectorName("深渊风声")] public float windVolume=.22f;
        [Range(0,1), InspectorName("石砖脚步声")] public float stepVolume=.24f;
        public Vector2 SoundLevels => new(windVolume,stepVolume);
        [InspectorName("出生点")] public Vector2 spawn;
        [InspectorName("水晶柱坐标")] public Vector2[] posts = {
            new(-760,36), new(755,46), new(-310,241), new(315,244)
        };

        public bool Validate(out string error)
        {
            error=null;
            if (!Grid.Valid || accents<0 || accents>20) error="房间尺寸或铺砖参数无效";
            else if (litter<0 || litter>100 || !(breeze>=0 && breeze<=1)) error="装饰参数无效";
            else if (!Grid.Inside(spawn,Inset)) error="出生点越过行走边界";
            else if (posts==null || posts.Length>MaxPosts) error="水晶柱最多 16 根";
            else for (int i=0;i<posts.Length;i++)
            {
                if (!Grid.Inside(posts[i],70)) error=$"第 {i+1} 根柱子太靠近墙边，可用下方按钮收回柱子";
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
