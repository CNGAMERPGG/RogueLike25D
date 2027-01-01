using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;

namespace RogueLike25D.Editor
{
    [CustomEditor(typeof(EclipseLayout))]
    public sealed class EclipseLayoutInspector : UnityEditor.Editor
    {
        int selected = -2;

        [MenuItem("MoonForge/Select Sanctuary Layout")]
        static void SelectLayout() => Selection.activeObject=Resources.Load<EclipseLayout>("EclipseRoom/Layout");

        public override void OnInspectorGUI()
        {
            var layout=(EclipseLayout)target;
            EditorGUILayout.LabelField("月蚀圣堂 · 布局",EditorStyles.boldLabel);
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
