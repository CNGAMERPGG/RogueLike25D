using UnityEngine;

namespace RogueLike25D.Rooms
{
    [CreateAssetMenu(menuName="MoonForge/Sanctuary layout")]
    public sealed class EclipseLayout : ScriptableObject
    {
        public const float Clearance=60, Inset=66;
        public const int MaxPosts=16;
        public enum Pattern
        {
            [InspectorName("手工布局")] Manual,
            [InspectorName("空旷大厅")] Open,
            [InspectorName("双列长廊")] Aisle,
            [InspectorName("环形祭坛")] Ring
        }

        public enum Span { [InspectorName("20 格")] Small=20, [InspectorName("24 格")] Standard=24,
            [InspectorName("28 格")] Large=28, [InspectorName("32 格")] Grand=32 }
        [InspectorName("右侧墙长")] public Span columns=Span.Standard;
        [InspectorName("左侧墙长")] public Span rows=Span.Standard;
        [InspectorName("铺砖种子")] public int pavingSeed=48109;
        [InspectorName("雕花砖比例"),Range(0,20)] public int accents=4;
        public bool Custom=>plan!=null && plan.启用;
        public EclipseGrid Grid => Custom ? plan.Grid : new EclipseGrid((int)columns,(int)rows);
        public enum Set { [InspectorName("水晶柱")] Default,[InspectorName("商店")] Shop,
            [InspectorName("精英")] Elite,[InspectorName("首领")] Boss,[InspectorName("通道")] Passage,
            [InspectorName("门洞")] Doors,[InspectorName("墙角")] Corners,
            [InspectorName("平台")] Platforms,[InspectorName("台座")] Plinths }
        [Header("圣堂装饰")]
        [InspectorName("翡翠手绘装饰")] public bool jade;
        [InspectorName("柱位拆件组")] public Set set;
        [InspectorName("右下石阶")] public bool stairs=true;
        [InspectorName("入口月纹地毯")] public bool carpet=true;
        [InspectorName("月纹挂旗")] public bool banners=true;
        [Range(0,1),InspectorName("旗摆幅度")] public float breeze=.6f;
        [InspectorName("装饰种子")] public int decorSeed=718;
        [Range(0,100), InspectorName("墙边碎石落叶")] public int litter=46;
        [InspectorName("经过时扬起落叶")] public bool disturbLeaves=true;
        [Header("环境效果")]
        [Range(0,1), InspectorName("深渊云雾")] public float mist=.52f;
        [Range(0,1), InspectorName("月光与水晶")] public float lightPower=.68f;
        [Range(0,1), InspectorName("漂浮光尘")] public float motes=.48f;
        [Range(0,1), InspectorName("脚步尘屑")] public float footsteps=.55f;
        public Vector4 Environment => new(mist,lightPower,motes,footsteps);
        [Range(0,1), InspectorName("深渊风声")] public float windVolume=.22f;
        [Range(0,1), InspectorName("脚步声")] public float stepVolume=.24f;
        public Vector2 SoundLevels => new(windVolume,stepVolume);
        [Header("房间布局")]
        [InspectorName("柱阵预设")] public Pattern pattern;
        [InspectorName("出生点")] public Vector2 spawn;
        [InspectorName("手工水晶柱坐标")] public Vector2[] posts = {
            new(-760,36), new(755,46), new(-310,241), new(315,244)
        };

        [Tooltip("留空使用翡翠开关，0 在没有同名图集时也视为留空。")]
        [InspectorName("自定义装饰图集（优先）")] public string atlas="";
        [InspectorName("队友出生点（P2 起）")] public Vector2[] teammates=System.Array.Empty<Vector2>();
        [InspectorName("禁放区")] public EclipseReserve[] reserves=System.Array.Empty<EclipseReserve>();
        [HideInInspector] public EclipsePlan plan=new();
        public int PlayerCount=>1+teammates.Length;
        public Vector2 StartAt(int seat)=>seat==0 ? spawn : teammates[seat-1];
        public string DecorationId=>!string.IsNullOrEmpty(atlas) &&
            (atlas!="0" || Resources.Load<TextAsset>(EclipseAtlas.Root+EclipseAtlas.Prefix+"0"))
            ? atlas : jade ? "Jade" : "";

        // The generated coordinates are transient. Changing presets never rewrites the authored array.
        [System.NonSerialized] Vector2[] generated;
        [System.NonSerialized] Pattern cachedPattern;
        [System.NonSerialized] int cachedColumns,cachedRows;

        public Vector2[] Positions(Pattern choice)
        {
            if(choice==Pattern.Manual) return posts;
            if(choice==Pattern.Open) return System.Array.Empty<Vector2>();
            var grid=Grid;
            if(generated!=null && cachedColumns==grid.Columns && cachedRows==grid.Rows && cachedPattern==choice)
                return generated;
            cachedPattern=choice;
            cachedColumns=grid.Columns;
            cachedRows=grid.Rows;
            float radius=Mathf.Min(grid.Columns,grid.Rows)*EclipseGrid.Dy;
            if(choice==Pattern.Aisle)
            {
                // Parallel to the threshold-to-centre line. Leave the middle lane free.
                generated=new Vector2[6];
                for(int j=0;j<6;j++)
                {
                    float u=(j/2-1)*.47f;
                    float v=j%2==0 ? -.42f : .42f;
                    generated[j]=new Vector2((u-v)*EclipseGrid.Dx,(u+v)*EclipseGrid.Dy)
                        *(radius/(2*EclipseGrid.Dy));
                }
            }
            else
            {
                generated=new Vector2[8];
                for(int j=0;j<8;j++)
                {
                    float angle=(j+.5f)*Mathf.PI/4;
                    generated[j]=new Vector2(1.26f*Mathf.Cos(angle),.525f*Mathf.Sin(angle))*radius;
                }
            }
            return generated;
        }

        public bool Validate(out string error) => Validate(pattern,out error);

        static bool Unit(float value) => value>=0 && value<=1;

        public bool Validate(Pattern choice,out string error)
        {
            error=null;
            var points=Positions(choice);
            if (!Grid.Valid || accents<0 || accents>20 || (!Custom &&
                (!System.Enum.IsDefined(typeof(Span),columns) || !System.Enum.IsDefined(typeof(Span),rows)))) error="房间尺寸或铺砖参数无效";
            else if ((uint)choice>(uint)Pattern.Ring) error="未知柱阵预设";
            else if (litter<0 || litter>100 || !Unit(breeze) || (uint)set>(uint)Set.Plinths) error="装饰参数无效";
            else if(!EclipseSkin.Available(this,out error)) return false;
            else if(!Unit(mist) || !Unit(lightPower) || !Unit(motes) || !Unit(footsteps) ||
                !Unit(windVolume) || !Unit(stepVolume)) error="环境效果和音量应在 0 到 1 之间";
            else if (points==null || points.Length>MaxPosts) error="水晶柱最多 16 根";
            else for (int i=0;i<points.Length;i++)
            {
                if (!Grid.Inside(points[i],Custom ? 0 : 70)) error=$"第 {i+1} 根柱子太靠近墙边，可用下方按钮收回柱子";
                else for (int j=0;j<i;j++)
                    if (Vector2.Distance(points[i],points[j])<Clearance*2)
                    {
                        error=$"第 {i+1} 和 {j+1} 根柱子间距不足";
                        break;
                    }
                if (error!=null) break;
            }
            error??=EclipsePlacement.Check(this,points);
            if(error==null && Custom) error=plan.Check(this,points);
            return error==null;
        }
    }
}
