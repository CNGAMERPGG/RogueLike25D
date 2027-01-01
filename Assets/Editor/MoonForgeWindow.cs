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
        [SerializeField] Recipe recipe=EclipseRoom.FirstRun();
        [SerializeField] int selected;
        [SerializeField] string json="";
        readonly Modules modules=Routes.Playable();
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
            if(!room.StartJourney(route,index)) throw new InvalidDataException("路线载入失败");
            observed=selected=index;
            notice="已开始新路线，在门槛按 E 切换房间";
        }
        [MenuItem("MoonForge/路线工坊")]
        static void Open() => GetWindow<MoonForgeWindow>("路线工坊");

        void Rebuild()
        {
            observed=-1;
            route=modules.Generate(recipe);
            selected=Mathf.Clamp(selected,0,route.房间.Length-1);
        }

        internal static EclipseLayout Template(Route data,int id,bool painted)=>EclipseRoom.Chamber(data,id);

        int observed=-1;
        void Update()
        {
            if(!Application.isPlaying || route==null) return;
            var room=UnityEngine.Object.FindAnyObjectByType<EclipseRoom>();
            if(!room || room.Journey!=route || observed==room.RoomIndex) return;
            observed=selected=room.RoomIndex;
            Repaint();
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
            GUILayout.Label(recipe.模式!="冒险路线" ? "沿箭头按 E 往返 · 回环地牢先拾取月钥再进红门" : "从左向右前进，分支会重新汇合",EditorStyles.miniLabel);
            Graph();
            var node=route.房间[selected];
            var room=Application.isPlaying ? UnityEngine.Object.FindAnyObjectByType<EclipseRoom>() : null;
            GUILayout.Label($"房间 {selected+1}  ·  {node.类型}    坐标 ({node.x}, {node.y})",EditorStyles.boldLabel);
            using(new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("出口",GUILayout.Width(36));
                foreach(int id in node.出口)
                    if(GUILayout.Button(EclipseRoom.Facing(route,selected,id)+" · "+(id+1)+" "+route.房间[id].类型))
                    {
                        selected=id;
                    }
                if(node.出口.Length==0) GUILayout.Label("已抵达终点");
            }
            if(room && room.Journey==route)
                EditorGUILayout.LabelField($"实机房间 {room.RoomIndex+1}    {(room.HasKey ? "持有月钥" : "")}");
            using(new EditorGUI.DisabledScope(!room))
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("从选中房间开始新路线")) Play(room,selected);
                if(GUILayout.Button("回到路线起点")) Play(room,0);
            }
            if(!room) EditorGUILayout.HelpBox("在 EclipseRoom 场景按 Play 后可临时试玩。",MessageType.None);
            else EditorGUILayout.HelpBox("点图或出口切换选择。新路线重置钥匙，实机过门保留钥匙。",MessageType.None);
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
                    observed=-1;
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
            bool grid=recipe.模式!="冒险路线";
            var nodes=route.房间.Select(n=>grid ? new Node(n.x-n.y,n.x+n.y){类型=n.类型,出口=n.出口} : n).ToArray();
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
