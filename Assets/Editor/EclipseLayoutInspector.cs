using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;

namespace RogueLike25D.Editor
{
    [CustomEditor(typeof(EclipseLayout))]
    public sealed class EclipseLayoutInspector : UnityEditor.Editor
    {
        int selected = -2;
        bool transfer;
        string json="",notice="";
        Vector2 jsonScroll;
        bool failed;
        string[] files,names;
        EclipseRoom playingRoom;

        void Transfer(EclipseLayout layout)
        {
            bool wasOpen=transfer;
            transfer=EditorGUILayout.Foldout(transfer,"保存和载入布局 · JSON",true);
            if(!transfer) return;
            if(!wasOpen) files=null;
            EditorGUILayout.HelpBox("导出后可复制下方文字或保存为新文件。粘贴或读取文件后，点应用才会改动布局，可撤销。",MessageType.Info);
            var folder=System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../Design/MapEditor/Rooms"));
            try
            {
                using(new EditorGUILayout.HorizontalScope())
                {
                    if(GUILayout.Button("导出到文本"))
                    {
                        json=EclipseLayoutFile.Export(layout);
                        failed=false;
                        notice="已导出当前布局";
                    }
                    if(GUILayout.Button("保存新文件"))
                    {
                        var data=EclipseLayoutFile.Export(layout);
                        System.IO.Directory.CreateDirectory(folder);
                        string name=System.DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".json";
                        using(var file=new System.IO.FileStream(System.IO.Path.Combine(folder,name),System.IO.FileMode.CreateNew))
                        using(var writer=new System.IO.StreamWriter(file)) writer.Write(data);
                        files=null;
                        failed=false;
                        notice="已保存到 Design/MapEditor/Rooms/"+name;
                    }
                }
                if(files==null)
                {
                    files=System.IO.Directory.Exists(folder) ? System.IO.Directory.GetFiles(folder,"*.json") : System.Array.Empty<string>();
                    System.Array.Sort(files,System.StringComparer.Ordinal);
                    names=new string[files.Length+1];
                    names[0]="选择布局文件以读取到文本";
                    for(int i=0;i<files.Length;i++) names[i+1]=System.IO.Path.GetFileName(files[i]);
                }
                int choice=EditorGUILayout.Popup(0,names);
                if(choice>0)
                {
                    var path=files[choice-1];
                    if(new System.IO.FileInfo(path).Length>262144) throw new System.IO.InvalidDataException("布局文件过大");
                    json=System.IO.File.ReadAllText(path);
                    failed=false;
                    notice="已读取 "+names[choice]+"，尚未应用";
                }
                using(var scroll=new EditorGUILayout.ScrollViewScope(jsonScroll,GUILayout.Height(190)))
                {
                    jsonScroll=scroll.scrollPosition;
                    json=EditorGUILayout.TextArea(json,GUILayout.ExpandHeight(true));
                }
                using(new EditorGUI.DisabledScope(!playingRoom || string.IsNullOrWhiteSpace(json)))
                {
                    if(GUILayout.Button("Play 临时试用文本 · 不改资源"))
                    {
                        EclipseLayoutFile.Import(json,layout,playingRoom);
                        failed=false;
                        notice="未写入布局资源";
                    }
                }
                if(GUILayout.Button("应用文本中的布局"))
                {
                    EclipseLayoutFile.Import(json,layout);
                    if(playingRoom) playingRoom.Preview(null);
                    failed=false;
                    notice="已应用，可撤销";
                }
            }
            catch(System.Exception ex) when(!(ex is ExitGUIException))
            {
                notice=ex.Message;
                failed=true;
            }
            if(notice.Length>0) EditorGUILayout.HelpBox(notice,failed ? MessageType.Error : MessageType.Info);
        }

        [MenuItem("MoonForge/Select Sanctuary Layout")]
        static void SelectLayout() => Selection.activeObject=Resources.Load<EclipseLayout>("EclipseRoom/Layout");

        public override void OnInspectorGUI()
        {
            var layout=(EclipseLayout)target;
            if(!Application.isPlaying) playingRoom=null;
            else if(!playingRoom) playingRoom=Object.FindAnyObjectByType<EclipseRoom>();
            EditorGUILayout.LabelField("月蚀圣堂 · 布局",EditorStyles.boldLabel);
            if(playingRoom && playingRoom.TryingLayout)
            {
                EditorGUILayout.HelpBox("正在试用临时房间。下方参数和保存按钮对应原布局资源。",MessageType.Warning);
                if(GUILayout.Button("结束试用，返回原布局  [1]")) playingRoom.Preview(null);
            }
            Transfer(layout);
            if(layout.Custom)
            {
                int count=0;
                foreach(var row in layout.plan.地形)
                    foreach(char cell in row) if(cell=='.') count++;
                EditorGUILayout.LabelField($"自由轮廓 {layout.plan.Width} × {layout.plan.Height} · 地面 {count} 格 · 标记 {layout.plan.标记.Length}");
                EditorGUILayout.HelpBox("在房间工作区点「从游戏布局复制」编辑轮廓和标记，再通过上方 JSON 应用。",MessageType.Info);
                if(GUILayout.Button("打开房间工作区")) EditorApplication.ExecuteMenuItem("MoonForge/房间工作区");
                return;
            }
            EditorGUILayout.HelpBox("拖动绿色出生点，手工模式可拖动紫色水晶柱。修改会保存在布局资源中。Play 临时预览按 2 空旷、3 双列、4 环形，1 返回保存的布局。",MessageType.Info);
            var points=layout.Positions(layout.pattern);
            bool manual=layout.pattern==EclipseLayout.Pattern.Manual;
            var grid=layout.Grid;
            if(!grid.Valid) { DrawDefaultInspector(); return; }
            var rect=GUILayoutUtility.GetAspectRect(grid.Width/grid.Height);
            EditorGUI.DrawRect(rect,new Color(.09f,.08f,.14f));
            var scale=rect.width/grid.Width;
            Vector2 ToPanel(Vector2 p) => rect.center+p*scale;
            var evt=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive);
            Handles.BeginGUI();
            Color previous=Handles.color;
            Handles.color=new Color(.32f,.26f,.41f);
            Handles.DrawAAConvexPolygon(ToPanel(grid.North),ToPanel(grid.East),ToPanel(-grid.North),ToPanel(-grid.East));
            if(layout.stairs)
            {
                Handles.color=new Color(.94f,.74f,.43f);
                Handles.DrawAAPolyLine(4,ToPanel(grid.OnSteps(0,-EclipseGrid.HalfOpening)),
                    ToPanel(grid.OnSteps(0,EclipseGrid.HalfOpening)));
            }
            Handles.color=new Color(.8f,.7f,1,.16f);
            for(int i=2;i<grid.Columns;i+=2)
                Handles.DrawLine(ToPanel(grid.Corner(i,0)),ToPanel(grid.Corner(i,grid.Rows)));
            for(int i=2;i<grid.Rows;i+=2)
                Handles.DrawLine(ToPanel(grid.Corner(0,i)),ToPanel(grid.Corner(grid.Columns,i)));
            for(int i=-1;i<points.Length;i++)
            {
                Vector2 p=ToPanel(i<0 ? layout.spawn : points[i]);
                Handles.color=i<0 ? Color.green : new Color(.84f,.67f,1);
                Handles.DrawSolidDisc(p,Vector3.forward,6);
                if(i>=0) GUI.Label(new Rect(p.x+7,p.y-10,26,20),(i+1).ToString());
                if((manual || i<0) && evt.type==EventType.MouseDown && evt.button==0 && Vector2.Distance(evt.mousePosition,p)<9)
                {
                    selected=i;
                    GUIUtility.hotControl=id;
                    evt.Use();
                }
            }
            Handles.color=previous;
            Handles.EndGUI();
            if(GUIUtility.hotControl==id)
            {
                if(evt.type==EventType.MouseDrag && selected>=-1 && selected<layout.posts.Length)
                {
                    Vector2 p=Vector2Int.RoundToInt((evt.mousePosition-rect.center)/scale);
                    Undo.RecordObject(layout,"移动圣堂布局点");
                    if(selected==-1) layout.spawn=p;
                    else layout.posts[selected]=p;
                    EditorUtility.SetDirty(layout);
                    evt.Use();
                }
                if(evt.type==EventType.MouseUp)
                {
                    selected=-2;
                    GUIUtility.hotControl=0;
                    evt.Use();
                }
            }
            serializedObject.Update();
            if(manual) DrawPropertiesExcluding(serializedObject,"m_Script");
            else DrawPropertiesExcluding(serializedObject,"m_Script","posts");
            serializedObject.ApplyModifiedProperties();
            EditorGUILayout.LabelField($"地面共 {layout.Grid.Columns*layout.Grid.Rows} 格");
            if(!layout.Validate(out string error))
            {
                EditorGUILayout.HelpBox(error+"。游戏将保留上一次有效布局，请调整或撤销。",MessageType.Warning);
                if(GUILayout.Button("把越界点收回室内"))
                {
                    Undo.RecordObject(layout,"收回越界点");
                    layout.spawn=layout.Grid.Clamp(layout.spawn,68);
                    if(manual)
                        for(int i=0;i<layout.posts.Length;i++) layout.posts[i]=layout.Grid.Clamp(layout.posts[i],75);
                    EditorUtility.SetDirty(layout);
                }
            }
        }
    }
}
