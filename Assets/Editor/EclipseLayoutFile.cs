using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;

namespace RogueLike25D.Editor
{
    // Serializable DTOs keep editor references and transient preview state out of the file.
    [Serializable, DataContract]
    internal sealed class EclipseLayoutFile
    {
        const int Schema=1;
        static readonly string[] Patterns={"手工布局","空旷大厅","双列长廊","环形祭坛"};

        [Serializable, DataContract]
        public struct Point
        {
            [DataMember(IsRequired=true)] public float x;
            [DataMember(IsRequired=true)] public float y;
            public Point(Vector2 p) { x=p.x; y=p.y; }
            public Vector2 Value => new(x,y);
        }

        [DataMember(IsRequired=true)] public int 版本;
        [DataMember(IsRequired=true)] public int 左墙格数;
        [DataMember(IsRequired=true)] public int 右墙格数;
        [DataMember(IsRequired=true)] public string 柱阵;
        [DataMember(IsRequired=true)] public Point 出生点;
        [Serializable, DataContract]
        public struct Zone
        {
            [DataMember(IsRequired=true)] public Point 中心;
            [DataMember(IsRequired=true)] public float 半径;
        }
        [DataMember] public Point[] 队友出生点;
        [DataMember] public Zone[] 禁放区;
        [DataMember] public EclipsePlan 房间设计;
        [DataMember(IsRequired=true)] public Point[] 手工柱位;
        [DataMember(IsRequired=true)] public int 铺砖种子;
        [DataMember(IsRequired=true)] public int 雕花比例;
        [DataMember(IsRequired=true)] public int 装饰种子;
        [DataMember(IsRequired=true)] public bool 入口地毯;
        [DataMember] public string 右下出口;
        [DataMember(IsRequired=true)] public bool 挂旗;
        [DataMember(IsRequired=true)] public float 旗摆;
        [DataMember(IsRequired=true)] public int 碎石落叶;
        [DataMember] public bool 固定落叶;
        [DataMember] public bool 翡翠手绘装饰;
        [DataMember] public string 装饰图集;
        [DataMember] public string 柱位拆件组;
        static readonly string[] Sets={"水晶柱","商店","精英","首领","通道","门洞","墙角","平台","台座"};
        [DataMember(IsRequired=true)] public float 云雾;
        [DataMember(IsRequired=true)] public float 月光;
        [DataMember(IsRequired=true)] public float 光尘;
        [DataMember(IsRequired=true)] public float 脚步尘屑;
        [DataMember(IsRequired=true)] public float 风声;
        [DataMember(IsRequired=true)] public float 脚步声;

        internal static string Export(EclipseLayout l)
        {
            if(!l.Validate(out var error)) throw new InvalidDataException(error);
            string json=JsonUtility.ToJson(new EclipseLayoutFile {
                版本=Schema,左墙格数=(int)l.rows,右墙格数=(int)l.columns,柱阵=Patterns[(int)l.pattern],
                翡翠手绘装饰=l.jade,装饰图集=l.atlas ?? "",柱位拆件组=Sets[(int)l.set],
                出生点=new Point(l.spawn),手工柱位=l.posts.Select(p=>new Point(p)).ToArray(),
                队友出生点=l.teammates.Select(p=>new Point(p)).ToArray(),
                房间设计=l.plan,
                禁放区=l.reserves.Select(z=>new Zone{中心=new Point(z.center),半径=z.radius}).ToArray(),
                铺砖种子=l.pavingSeed,雕花比例=l.accents,装饰种子=l.decorSeed,入口地毯=l.carpet,右下出口=l.stairs ? "石阶" : "栏杆",
                挂旗=l.banners,旗摆=l.breeze,碎石落叶=l.litter,固定落叶=!l.disturbLeaves,云雾=l.mist,月光=l.lightPower,
                光尘=l.motes,脚步尘屑=l.footsteps,风声=l.windVolume,脚步声=l.stepVolume
            },true);
            // JsonUtility promotes Single to Double. Shorten only floating point values,
            // never seed integers. Use the culture-independent round-trip format.
            return Regex.Replace(json,@"(?<=: )-?\d+\.\d+(?:[eE][+-]?\d+)?",m=>
                float.Parse(m.Value,CultureInfo.InvariantCulture).ToString("R",CultureInfo.InvariantCulture));
        }

        void Fill(EclipseLayout l)
        {
            if(版本!=Schema) throw new InvalidDataException("仅支持月蚀圣堂布局版本 1");
            int index=Array.IndexOf(Patterns,柱阵);
            if(index<0) throw new InvalidDataException("无法识别柱阵名称");
            if(手工柱位==null || 手工柱位.Length>EclipseLayout.MaxPosts)
                throw new InvalidDataException("手工柱位应为最多 16 个坐标组成的数组");
            l.rows=(EclipseLayout.Span)左墙格数;
            l.columns=(EclipseLayout.Span)右墙格数;
            l.pattern=(EclipseLayout.Pattern)index;
            l.spawn=出生点.Value;
            l.plan=房间设计 ?? new EclipsePlan();
            l.plan.房间名??="";
            if(string.IsNullOrWhiteSpace(l.plan.房间类型)) l.plan.房间类型="战斗";
            l.plan.物件规则??=Array.Empty<EclipsePostRule>();
            l.plan.标记??=Array.Empty<EclipsePoint>();
            l.plan.地形??=Array.Empty<string>();
            l.plan.区域??=Array.Empty<string>();
            if(!l.Custom && !EclipseDressing.Valid(l.plan)) throw new InvalidDataException("暂存区域图无效");
            if(!l.Custom && l.plan.Height>0 && (!l.plan.Grid.Valid || l.plan.地形.Any(row=>row==null || row.Length!=l.plan.Width)))
                throw new InvalidDataException("暂存轮廓的尺寸或行宽无效");
            l.teammates=队友出生点?.Select(p=>p.Value).ToArray() ?? Array.Empty<Vector2>();
            l.reserves=禁放区?.Select(z=>new EclipseReserve{center=z.中心.Value,radius=z.半径}).ToArray() ?? Array.Empty<EclipseReserve>();
            l.posts=手工柱位.Select(p=>p.Value).ToArray();
            l.pavingSeed=铺砖种子;
            l.accents=雕花比例;
            l.decorSeed=装饰种子;
            l.carpet=入口地毯;
            if(右下出口!=null && 右下出口!="石阶" && 右下出口!="栏杆")
                throw new InvalidDataException("右下出口可选石阶或栏杆");
            l.stairs=右下出口!="栏杆";
            l.banners=挂旗;
            l.breeze=旗摆;
            l.litter=碎石落叶;
            l.disturbLeaves=!固定落叶;
            l.jade=翡翠手绘装饰;
            l.atlas=装饰图集 ?? "";
            l.set=(EclipseLayout.Set)Array.IndexOf(Sets,柱位拆件组 ?? "水晶柱");
            l.mist=云雾;
            l.lightPower=月光;
            l.motes=光尘;
            l.footsteps=脚步尘屑;
            l.windVolume=风声;
            l.stepVolume=脚步声;
        }

        internal static EclipseLayout Read(string text)
        {
            if(string.IsNullOrWhiteSpace(text) || text.Length>65536)
                throw new InvalidDataException("请提供 1 至 65536 个字符的布局 JSON");
            using var stream=new MemoryStream(Encoding.UTF8.GetBytes(text));
            var serializer=new DataContractJsonSerializer(typeof(EclipseLayoutFile));
            var file=serializer.ReadObject(stream) as EclipseLayoutFile;
            if(file==null) throw new InvalidDataException("布局为空");
            var test=ScriptableObject.CreateInstance<EclipseLayout>();
            try
            {
                file.Fill(test);
                if(!test.Validate(out var error)) throw new InvalidDataException(error);
                return test;
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(test);
                throw;
            }
        }

        internal static void Import(string text,EclipseLayout target,EclipseRoom tryInRoom=null)
        {
            var test=Read(text);
            try
            {
                if(tryInRoom)
                {
                    if(!tryInRoom.TryLayout(test)) throw new InvalidDataException("当前房间无法使用此布局");
                    return;
                }
                Undo.RecordObject(target,"导入月蚀圣堂布局");
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(test),target);
                EditorUtility.SetDirty(target);
            }
            finally { UnityEngine.Object.DestroyImmediate(test); }
        }
    }
}
