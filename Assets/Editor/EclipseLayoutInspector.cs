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
            EditorGUILayout.HelpBox("拖动绿色出生点或紫色水晶柱。Play 时实时生效，R 返回出生点。修改会保存在布局资源中。", MessageType.Info);
            var rect=GUILayoutUtility.GetAspectRect(EclipseLayout.HalfWidth/EclipseLayout.HalfHeight);
            EditorGUI.DrawRect(rect,new Color(.09f,.08f,.14f));
            var scale=rect.width/(2*EclipseLayout.HalfWidth);
            Vector2 ToPanel(Vector2 p) => rect.center+p*scale;
            var evt=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive);
            Handles.BeginGUI();
            Color previous=Handles.color;
            Handles.color=new Color(.32f,.26f,.41f);
            Handles.DrawAAConvexPolygon(new Vector2(rect.center.x,rect.y),new Vector2(rect.xMax,rect.center.y),
                new Vector2(rect.center.x,rect.yMax),new Vector2(rect.x,rect.center.y));
            for(int i=-1;i<layout.posts.Length;i++)
            {
                Vector2 p=ToPanel(i<0 ? layout.spawn : layout.posts[i]);
                Handles.color=i<0 ? Color.green : new Color(.84f,.67f,1);
                Handles.DrawSolidDisc(p,Vector3.forward,6);
                if(i>=0) GUI.Label(new Rect(p.x+7,p.y-10,26,20),(i+1).ToString());
                if(evt.type==EventType.MouseDown && evt.button==0 && Vector2.Distance(evt.mousePosition,p)<9)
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
            DrawDefaultInspector();
            if(!layout.Validate(out string error))
                EditorGUILayout.HelpBox(error+"。游戏将保留上一次有效布局，请调整或撤销。",MessageType.Warning);
        }
    }
}
