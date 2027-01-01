using System;
using System.IO;
using System.Linq;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;

namespace RogueLike25D.Editor
{
    public sealed class MoonForgeWorkspace : EditorWindow
    {
        [MenuItem("MoonForge/地图编辑器",false,1)]
        static void Open()=>GetWindow<MoonForgeWorkspace>("月铸地图");
        static readonly string[] Pages={"房间编辑","地图生成"};
        [SerializeField] int page;
        [SerializeField] MoonForgeWindow routes=new();
        readonly MoonForgeCanvas canvas=new();
        MoonForgeDrafts drafts;
        string notice="";
        Vector2 scroll;
        string[] files=Array.Empty<string>();
        bool error,needsCheck=true;
        string reason;
        double flushAt;
        int seat;
        static string Rooms=>Path.GetFullPath(Path.Combine(Application.dataPath,"../Design/MapEditor/Rooms"));

        void OnEnable()
        {
            wantsMouseMove=true;
            minSize=new Vector2(710,470);
            routes.Enable();
            try
            {
                string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Library/MoonForge"));
                bool fresh=!File.Exists(Path.Combine(folder,"drafts.json")) && !File.Exists(Path.Combine(folder,"drafts.json.bak"));
                drafts=new MoonForgeDrafts(folder);
                if(fresh)
                {
                    drafts.Layout.plan=EclipsePlan.Rectangle(24,24);
                    drafts.Layout.posts=Array.Empty<Vector2>();
                    Record();
                }
                RefreshFiles();
                if(drafts.Recovered) Info("草稿异常，已从上一版恢复。原文件会单独保留。");
            }
            catch(Exception ex) { Fail(ex); }
        }

        void OnDisable()
        {
            if(drafts==null) return;
            try { drafts.Record(); drafts.Flush(); }
            catch(Exception ex) { Debug.LogError("房间草稿写入失败 "+ex.Message); }
            routes.Dispose();
            canvas.Dispose();
            drafts.Dispose();
            drafts=null;
        }

        void RefreshFiles()=>files=Directory.Exists(Rooms)
            ? Directory.GetFiles(Rooms,"*.json").OrderBy(s=>s).ToArray() : Array.Empty<string>();
        void Info(string text) { notice=text; error=false; }
        void Fail(Exception ex) { notice=ex.Message; error=true; }

        void Update()
        {
            if(canvas.Dragging || (page==1 && routes.Sync())) Repaint();
            if(drafts==null || !drafts.Pending || EditorApplication.timeSinceStartup<flushAt) return;
            try { drafts.Flush(); }
            catch(Exception ex) { Fail(ex); flushAt=EditorApplication.timeSinceStartup+3; }
            Repaint();
        }

        void Record()
        {
            needsCheck=true;
            canvas.InvalidateOutline();
            drafts.Record();
            flushAt=EditorApplication.timeSinceStartup+.45;
            Info("");
        }

        void ResetView(string text,bool keepView=false)
        {
            needsCheck=true;
            canvas.Reset(keepView);
            GUI.FocusControl(null);
            seat=0;
            Info(text);
            Repaint();
        }

        void OnGUI()
        {
            try
            {
                if(drafts!=null) Draw();
            }
            catch(Exception ex) when(!(ex is ExitGUIException)) { Fail(ex); }
            if(error) EditorGUILayout.HelpBox(notice,MessageType.Error);
        }

        void Command(Action action)
        {
            try { action(); }
            catch(Exception ex) when(!(ex is ExitGUIException)) { Fail(ex); }
            Repaint();
        }

        void NewRoom()
        {
            var fresh=CreateInstance<EclipseLayout>();
            try
            {
                fresh.plan=EclipsePlan.Rectangle(24,24);
                fresh.posts=Array.Empty<Vector2>();
                fresh.plan.房间名="房间 "+(drafts.Names.Length+1);
                Add(fresh);
            }
            finally { DestroyImmediate(fresh); }
        }

        void Add(EclipseLayout l)
        {
            string title=l.Custom && !string.IsNullOrWhiteSpace(l.plan.房间名) ? l.plan.房间名 : "新房间";
            drafts.Add(title,l);
            page=0;
            ResetView("已加入草稿");
        }

        void FileMenu()
        {
            RefreshFiles();
            var menu=new GenericMenu();
            void Item(string name,Action action)=>menu.AddItem(new GUIContent(name),false,()=>Command(action));
            Item("新建房间",NewRoom);
            Item("复制草稿",()=>{
                var copy=Instantiate(drafts.Layout);
                try
                {
                    if(copy.Custom) copy.plan.房间名=drafts.Title+" 副本";
                    drafts.Add(drafts.Title+" 副本",copy);
                    ResetView("已复制");
                }
                finally { DestroyImmediate(copy); }
            });
            foreach(string path in files)
                Item("打开/"+Path.GetFileNameWithoutExtension(path),()=>{
                    if(new FileInfo(path).Length>262144) throw new InvalidDataException("房间文件过大");
                    var parsed=EclipseLayoutFile.Read(File.ReadAllText(path));
                    try { drafts.Add(Path.GetFileNameWithoutExtension(path),parsed); }
                    finally { DestroyImmediate(parsed); }
                    ResetView("已打开为独立草稿");
                });
            menu.AddSeparator("");
            Item("从游戏布局复制",()=>{
                var saved=Resources.Load<EclipseLayout>("EclipseRoom/Layout");
                if(!saved) throw new FileNotFoundException("没有找到游戏布局");
                drafts.Add("游戏布局",saved);
                ResetView("已复制");
            });
            if(drafts.HasBackup && !drafts.Pending) Item("恢复整个工作区上版",()=>{
                drafts.RestoreBackup(); ResetView("已恢复工作区，再点一次可还原");
            });
            menu.ShowAsContext();
        }

        void Draw()
        {
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                int next=GUILayout.Toolbar(page,Pages,EditorStyles.toolbarButton,GUILayout.Width(190));
                if(next!=page) { page=next; if(page==1) canvas.Dispose(); GUI.FocusControl(null); Info(""); }
                if(page==0)
                {
                    if(GUILayout.Button("文件 ▾",EditorStyles.toolbarDropDown,GUILayout.Width(54))) FileMenu();
                    int index=EditorGUILayout.Popup(drafts.Index,drafts.Names,EditorStyles.toolbarPopup,GUILayout.MinWidth(90));
                    if(index!=drafts.Index) { drafts.Switch(index); ResetView(""); }
                    using(new EditorGUI.DisabledScope(!drafts.CanUndo))
                        if(GUILayout.Button("撤销",EditorStyles.toolbarButton)) { drafts.History(false); ResetView("已撤销",true); }
                    using(new EditorGUI.DisabledScope(!drafts.CanRedo))
                        if(GUILayout.Button("重做",EditorStyles.toolbarButton)) { drafts.History(true); ResetView("已重做",true); }
                    if(GUILayout.Button(new GUIContent("保存","在房间目录保存新版本，保留原文件"),EditorStyles.toolbarButton))
                        Info("已保存 "+Path.GetFileName(drafts.Publish(Rooms)));
                    var room=Application.isPlaying ? UnityEngine.Object.FindAnyObjectByType<EclipseRoom>() : null;
                    int players=Mathf.Clamp(drafts.Layout.PlayerCount,1,4);
                    seat=EditorGUILayout.Popup(Mathf.Clamp(seat,0,players-1),Enumerable.Range(1,players).Select(n=>"P"+n).ToArray(),EditorStyles.toolbarPopup,GUILayout.Width(42));
                    using(new EditorGUI.DisabledScope(!room))
                        if(GUILayout.Button(new GUIContent("▶ 试玩","在 EclipseRoom 进入 Play 后载入草稿"),EditorStyles.toolbarButton))
                        {
                            if(!room.TryLayout(drafts.Layout,seat)) throw new InvalidDataException(reason ?? "请先修正房间");
                            Info($"正在试玩 P{seat+1}，R 复位，1 返回像素起点");
                        }
                }
            }
            float height=Mathf.Max(240,position.height-(error ? 104 : 63));
            if(page==1) { routes.Draw(height,Add); return; }
            var l=drafts.Layout;
            if(needsCheck) { l.Validate(out reason); needsCheck=false; }
            using(new EditorGUILayout.HorizontalScope(GUILayout.Height(height)))
            {
                canvas.Tools(l);
                using(new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true)))
                {
                    if(canvas.Draw(l,height-30,reason==null)) Record();
                }
                using var pane=new EditorGUILayout.ScrollViewScope(scroll,GUILayout.Width(Mathf.Clamp(position.width*.21f,200,256)),GUILayout.Height(height));
                scroll=pane.scrollPosition;
                float old=EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth=68;
                try
                {
                    if(canvas.Properties(l,drafts.Title,ref seat)) Record();
                    if(reason!=null) EditorGUILayout.HelpBox(reason,MessageType.Warning);
                }
                finally { EditorGUIUtility.labelWidth=old; }
            }
            if(Event.current.type==EventType.MouseMove && canvas.Brush.Active) Repaint();
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label($"{l.Grid.Columns} × {l.Grid.Rows}    ·    {l.PlayerCount} 个出生点    ·    {(l.Custom ? l.plan.标记.Count(m=>m.类型=="门") : 0)} 扇门");
                GUILayout.FlexibleSpace();
                GUILayout.Label(reason!=null ? "待修正" : drafts.Pending ? "草稿写入中" : "草稿已保存");
            }
            if(!error) EditorGUILayout.LabelField(string.IsNullOrEmpty(notice) ?
                (Application.isPlaying ? "中键平移 · 滚轮缩放 · Shift 多选" : "中键平移 · 滚轮缩放 · 在 EclipseRoom 进入 Play 后可试玩") : notice,EditorStyles.miniLabel);
        }
    }
}
