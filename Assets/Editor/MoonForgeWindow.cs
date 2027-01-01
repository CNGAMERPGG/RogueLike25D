using System;
using System.IO;
using System.Linq;
using MoonForge;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;

namespace RogueLike25D.Editor
{
    public sealed class MoonForgeWindow : EditorWindow
    {
        [SerializeField] Recipe recipe=new Recipe();
        [SerializeField] int selected;
        [SerializeField] string json="";
        [SerializeField] bool jade;
        readonly Modules modules=Routes.Create();
        readonly MoonForgeCompare compare=new MoonForgeCompare();
        void OnDisable() => compare.Dispose();
        Route route;
        Vector2 scroll,view;
        string notice="";
        bool transfer,settings;
        [SerializeField] string[] paused=Array.Empty<string>();
        void OnEnable()
        {
            foreach(var name in paused)
                if(modules.Modes.Contains(name)) modules.Enable(name,false);
        }

        void Play(EclipseRoom room,int index)
        {
            var layout=Template(route,index,jade);
            try
            {
                if(!room.TryLayout(layout)) throw new InvalidDataException("无法载入，请检查图集");
                selected=index;
                notice="临时试玩房间 "+(selected+1);
            }
            finally { DestroyImmediate(layout); }
        }
        [MenuItem("MoonForge/路线工坊")]
        static void Open() => GetWindow<MoonForgeWindow>("路线工坊");

        void Rebuild()
        {
            route=modules.Generate(recipe);
            selected=Mathf.Clamp(selected,0,route.房间.Length-1);
        }

        internal static EclipseLayout Template(Route data,int id,bool painted)
        {
            var layout=CreateInstance<EclipseLayout>();
            layout.pavingSeed=data.配置.种子+id*317;
            layout.decorSeed=data.配置.种子+id*673;
            layout.jade=painted;
            layout.set=data.房间[id].类型 switch {
                "商店" or "宝箱"=>EclipseLayout.Set.Shop,
                "精英"=>EclipseLayout.Set.Elite,
                "首领"=>EclipseLayout.Set.Boss,
                "起点" or "事件"=>EclipseLayout.Set.Passage,
                _=>EclipseLayout.Set.Default
            };
            if(layout.set==EclipseLayout.Set.Default) layout.pattern=EclipseLayout.Pattern.Aisle;
            else layout.posts=new Vector2[]{new(-280,-120),new(280,-120),new(-280,120),new(280,120)};
            return layout;
        }

        void OnGUI()
        {
            try { Draw(); }
            catch(Exception ex) when(!(ex is ExitGUIException)) { notice=ex.Message; }
            if(!string.IsNullOrEmpty(notice)) EditorGUILayout.HelpBox(notice,MessageType.Info);
        }

        void Draw()
        {
            using var page=new EditorGUILayout.ScrollViewScope(scroll);
            scroll=page.scrollPosition;
            GUILayout.Label("月铸工坊   /   房间路线",EditorStyles.boldLabel);
            settings=EditorGUILayout.Foldout(settings,"算法模块",true);
            if(settings)
            foreach(string id in modules.Modes)
            {
                bool enabled=EditorGUILayout.ToggleLeft(id+"   v"+modules.Version(id),modules.Enabled(id));
                if(enabled==modules.Enabled(id)) continue;
                modules.Enable(id,enabled);
                paused=modules.Modes.Where(name=>!modules.Enabled(name)).ToArray();
                notice=enabled ? "已恢复 "+id : "已停用 "+id+"，原设置仍保留";
            }
            if(!modules.Modes.Contains(recipe.模式) || !modules.Enabled(recipe.模式))
                EditorGUILayout.HelpBox("当前生成器已停用。恢复模块可继续，切换模式会沿用生成参数。",MessageType.Warning);
            var names=modules.Modes.Where(modules.Enabled).ToArray();
            if(names.Length==0) return;
            EditorGUI.BeginChangeCheck();
            int mode=EditorGUILayout.Popup("生成方式",Array.IndexOf(names,recipe.模式),names);
            if(mode>=0)
            {
                recipe.模式=names[mode];
                recipe.算法版本=modules.Version(recipe.模式);
            }
            recipe.种子=Mathf.Clamp(EditorGUILayout.IntField("种子",recipe.种子),0,999999);
            recipe.房间数=EditorGUILayout.IntSlider("房间数",recipe.房间数,8,36);
            recipe.分支率=EditorGUILayout.IntSlider("分支率 %",recipe.分支率,0,100);
            bool changed=EditorGUI.EndChangeCheck();
            if(mode<0) return;
            if(changed || route==null) Rebuild();
            if(changed) notice="";
            GUILayout.Label(recipe.模式=="网格地牢" ? "相邻房间可往返" : "从左向右前进，分支会重新汇合",EditorStyles.miniLabel);
            Graph();
            var node=route.房间[selected];
            var room=Application.isPlaying ? UnityEngine.Object.FindAnyObjectByType<EclipseRoom>() : null;
            GUILayout.Label($"房间 {selected+1}  ·  {node.类型}    坐标 ({node.x}, {node.y})",EditorStyles.boldLabel);
            using(new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("出口",GUILayout.Width(36));
                foreach(int id in node.出口)
                    if(GUILayout.Button((id+1)+" "+route.房间[id].类型))
                    {
                        if(room) Play(room,id);
                        else selected=id;
                    }
                if(node.出口.Length==0) GUILayout.Label("已抵达终点");
            }
            jade=EditorGUILayout.ToggleLeft("翡翠手绘装饰",jade);
            using(new EditorGUI.DisabledScope(!room))
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("Play 试玩选中房间")) Play(room,selected);
                if(GUILayout.Button("返回原布局")) room.Preview(null);
            }
            if(!room) EditorGUILayout.HelpBox("在 EclipseRoom 场景按 Play 后可临时试玩。",MessageType.None);
            else EditorGUILayout.HelpBox("点图中节点只选中，点出口直接试玩相邻房间。",MessageType.None);
            compare.Draw(room);
            transfer=EditorGUILayout.Foldout(transfer,"导入导出路线 · JSON",true);
            if(!transfer) return;
            if(GUILayout.Button("当前路线写入文本框")) json=modules.Export(route);
            json=EditorGUILayout.TextArea(json,GUILayout.Height(92));
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("校验并导入文本"))
                {
                    var next=modules.Import(json);
                    route=next;
                    recipe=next.配置.Copy();
                    selected=0;
                    notice="已核对节点和全部出口";
                }
                if(GUILayout.Button("另存当前路线"))
                {
                    var dir=Directory.CreateDirectory("Design/MapEditor/Routes");
                    var path=Path.Combine(dir.FullName,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".json");
                    using(var stream=File.Open(path,FileMode.CreateNew))
                    using(var writer=new StreamWriter(stream)) writer.Write(modules.Export(route));
                    notice="已保存 "+path;
                }
            }
            if(Directory.Exists("Design/MapEditor/Routes"))
            {
                var files=Directory.GetFiles("Design/MapEditor/Routes","*.json").OrderBy(n=>n).ToArray();
                var options=new[]{"读取文件到文本框"}.Concat(files.Select(f=>Path.GetFileName(f))).ToArray();
                int i=EditorGUILayout.Popup(0,options);
                if(i>0)
                {
                    if(new FileInfo(files[i-1]).Length>262144) throw new InvalidDataException("路线文件过大");
                    json=File.ReadAllText(files[i-1]);
                }
            }
        }

        void Graph()
        {
            var nodes=route.房间;
            int minX=nodes.Min(n=>n.x),minY=nodes.Min(n=>n.y);
            float width=(nodes.Max(n=>n.x)-minX+1)*92,height=(nodes.Max(n=>n.y)-minY+1)*60;
            Vector2 Center(Node n)=>new((n.x-minX)*92+46,(n.y-minY)*60+30);
            using var canvas=new EditorGUILayout.ScrollViewScope(view,GUILayout.Height(Mathf.Clamp(height+22,140,340)));
            view=canvas.scrollPosition;
            Rect rect=GUILayoutUtility.GetRect(width,height,GUILayout.ExpandWidth(false));
            EditorGUI.DrawRect(rect,new Color(.085f,.07f,.13f));
            Handles.BeginGUI();
            var old=Handles.color;
            for(int i=0;i<nodes.Length;i++)
            foreach(int to in nodes[i].出口)
            {
                bool hot=i==selected || to==selected;
                Handles.color=hot ? new Color(1,.77f,.38f) : new Color(.51f,.44f,.65f);
                Handles.DrawAAPolyLine(hot ? 3 : 2,rect.position+Center(nodes[i]),rect.position+Center(nodes[to]));
            }
            Handles.color=old;
            Handles.EndGUI();
            Color bg=GUI.backgroundColor;
            for(int i=0;i<nodes.Length;i++)
            {
                GUI.backgroundColor=i==selected ? new Color(1,.73f,.32f) :
                    nodes[i].类型=="首领" ? new Color(.95f,.32f,.45f) : new Color(.62f,.54f,.85f);
                var box=new Rect(rect.position+Center(nodes[i])-new Vector2(35,15),new Vector2(70,30));
                if(GUI.Button(box,(i+1)+" "+nodes[i].类型)) selected=i;
            }
            GUI.backgroundColor=bg;
        }
    }
}
