using System;
using System.IO;
using System.Linq;
using MoonForge;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;

namespace RogueLike25D.Editor
{
    [Serializable]
    internal sealed class MoonForgeWindow : IDisposable
    {
        [SerializeField] Recipe recipe=EclipseRoom.FirstRun();
        [SerializeField] int selected;
        [SerializeField] string json="";
        readonly Modules modules=Routes.Playable();
        readonly MoonForgeCompare compare=new MoonForgeCompare();
        public void Dispose() => compare.Dispose();
        Route route;
        Vector2 scroll,view;
        string notice="";
        bool transfer,settings;
        [SerializeField] string[] paused=Array.Empty<string>();
        public void Enable()
        {
            foreach(var name in paused)
                if(modules.Modes.Contains(name)) modules.Enable(name,false);
        }

        void Play(EclipseRoom room,int index)
        {
            if(!room.StartJourney(route,index)) throw new InvalidDataException("路线载入失败");
            observed=selected=index;
            notice="已开始新路线，沿铺毯石桥直接走入相邻房间";
        }
        void Rebuild()
        {
            observed=-1;
            route=modules.Generate(recipe);
            selected=Mathf.Clamp(selected,0,route.房间.Length-1);
        }

        internal static EclipseLayout Template(Route data,int id,bool painted)=>EclipseRoom.Chamber(data,id);

        int observed=-1;
        [SerializeField] bool pinned;
        public bool Sync()
        {
            if(!Application.isPlaying || route==null) return false;
            var room=UnityEngine.Object.FindAnyObjectByType<EclipseRoom>();
            if(!room || room.Journey!=route || observed==room.RoomIndex) return false;
            observed=selected=room.RoomIndex;
            return true;
        }

        static readonly string[] Levels={"少","适中","多","自定义"};
        static readonly int[] Rates={20,55,85};
        bool precise;
        public void Draw(float height,Action<EclipseLayout> edit)
        {
            var names=modules.Modes.Where(modules.Enabled).ToArray();
            using(new EditorGUILayout.HorizontalScope())
            {
                using(new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true)))
                {
                    if(route==null && names.Contains(recipe.模式)) Rebuild();
                    if(route!=null && modules.Enabled(route.配置.模式)) Graph(height);
                    else EditorGUILayout.HelpBox("请在右侧选择可用的生成模式。",MessageType.Info);
                }
                using var pane=new EditorGUILayout.ScrollViewScope(scroll,GUILayout.Width(245),GUILayout.Height(height));
                scroll=pane.scrollPosition;
                float old=EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth=76;
                try
                {
                    EditorGUILayout.LabelField("生成设置",EditorStyles.boldLabel);
                    EditorGUI.BeginChangeCheck();
                    int mode=EditorGUILayout.Popup("模式",Array.IndexOf(names,recipe.模式),names);
                    if(mode>=0)
                    {
                        recipe.模式=names[mode];
                        recipe.算法版本=modules.Version(recipe.模式);
                    }
                    recipe.房间数=EditorGUILayout.IntSlider("房间数",recipe.房间数,8,36);
                    int i=Array.IndexOf(Rates,recipe.分支率);
                    int level=EditorGUILayout.Popup("分支",precise || i<0 ? 3 : i,Levels);
                    precise=level==3;
                    recipe.分支率=precise ? EditorGUILayout.IntSlider("分支率",recipe.分支率,0,100) : Rates[level];
                    recipe.种子=Mathf.Clamp(EditorGUILayout.DelayedIntField("种子",recipe.种子),0,999999);
                    bool changed=EditorGUI.EndChangeCheck();
                    pinned=EditorGUILayout.Toggle("固定种子",pinned);
                    using(new EditorGUI.DisabledScope(mode<0))
                    if(GUILayout.Button(pinned ? "按原种子生成" : "换一张地图",GUILayout.Height(28)))
                    {
                        if(!pinned) recipe.种子=(recipe.种子+new System.Random().Next(1,1000000))%1000000;
                        changed=true;
                    }
                    if(changed && mode>=0) { Rebuild(); selected=0; notice=""; }
                    if(mode>=0 && route!=null)
                    {
                        var node=route.房间[selected];
                        var room=Application.isPlaying ? UnityEngine.Object.FindAnyObjectByType<EclipseRoom>() : null;
                        EditorGUILayout.Space(12);
                        EditorGUILayout.LabelField($"房间 {selected+1}  ·  {node.类型}",EditorStyles.boldLabel);
                        foreach(int id in node.出口)
                            if(GUILayout.Button(EclipseRoom.Facing(route,selected,id)+"   →   "+(id+1)+" "+route.房间[id].类型))
                                selected=id;
                        if(GUILayout.Button("复制到房间编辑"))
                        {
                            var l=EclipseRoom.Chamber(route,selected);
                            try { edit(l); } finally { UnityEngine.Object.DestroyImmediate(l); }
                        }
                        using(new EditorGUI.DisabledScope(!room))
                            if(GUILayout.Button("从这里试玩",GUILayout.Height(28))) Play(room,selected);
                        if(!room) EditorGUILayout.HelpBox("在 EclipseRoom 进入 Play 后可试玩。",MessageType.Info);
                        if(room && room.Journey==route) EditorGUILayout.LabelField($"实机房间 {room.RoomIndex+1}    {(room.HasKey ? "持有月钥" : "")}");
                    }
                    if(!string.IsNullOrEmpty(notice)) EditorGUILayout.HelpBox(notice,MessageType.Info);
                    EditorGUILayout.Space(12);
                    settings=EditorGUILayout.Foldout(settings,"开发者工具",true);
                    if(settings) DeveloperTools();
                }
                finally { EditorGUIUtility.labelWidth=old; }
            }
        }

        void DeveloperTools()
        {
            foreach(string id in modules.Modes)
            {
                bool enabled=EditorGUILayout.ToggleLeft(id+"   v"+modules.Version(id),modules.Enabled(id));
                if(enabled==modules.Enabled(id)) continue;
                modules.Enable(id,enabled);
                paused=modules.Modes.Where(name=>!modules.Enabled(name)).ToArray();
            }
            if(route==null || !modules.Enabled(route.配置.模式)) return;
            compare.Draw(Application.isPlaying ? UnityEngine.Object.FindAnyObjectByType<EclipseRoom>() : null);
            transfer=EditorGUILayout.Foldout(transfer,"路线 JSON",true);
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

        void Graph(float available)
        {
            var cells=EclipseDistrict.Coordinates(route);
            var nodes=route.房间.Select((n,i)=>new Node(cells[i].x-cells[i].y,cells[i].x+cells[i].y){类型=n.类型,出口=n.出口}).ToArray();
            int minX=nodes.Min(n=>n.x),minY=nodes.Min(n=>n.y);
            float width=(nodes.Max(n=>n.x)-minX+1)*92,height=(nodes.Max(n=>n.y)-minY+1)*60;
            Vector2 Center(Node n)=>new((n.x-minX)*92+46,(n.y-minY)*60+30);
            using var canvas=new EditorGUILayout.ScrollViewScope(view,GUILayout.Height(available));
            view=canvas.scrollPosition;
            Rect rect=GUILayoutUtility.GetRect(width,height,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
            var offset=new Vector2((rect.width-width)*.5f,(rect.height-height)*.5f);
            EditorGUI.DrawRect(rect,new Color(.085f,.07f,.13f));
            Handles.BeginGUI();
            var old=Handles.color;
            for(int i=0;i<nodes.Length;i++)
            foreach(int to in nodes[i].出口)
            {
                bool hot=i==selected || to==selected;
                Handles.color=hot ? new Color(1,.77f,.38f) : new Color(.51f,.44f,.65f);
                Handles.DrawAAPolyLine(hot ? 3 : 2,rect.position+offset+Center(nodes[i]),rect.position+offset+Center(nodes[to]));
            }
            Handles.color=old;
            Handles.EndGUI();
            Color bg=GUI.backgroundColor;
            for(int i=0;i<nodes.Length;i++)
            {
                GUI.backgroundColor=i==selected ? new Color(1,.73f,.32f) :
                    nodes[i].类型=="首领" ? new Color(.95f,.32f,.45f) : new Color(.62f,.54f,.85f);
                var box=new Rect(rect.position+offset+Center(nodes[i])-new Vector2(35,15),new Vector2(70,30));
                if(GUI.Button(box,(i+1)+" "+nodes[i].类型)) selected=i;
            }
            GUI.backgroundColor=bg;
        }
    }
}
