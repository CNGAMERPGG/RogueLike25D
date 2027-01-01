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
        [MenuItem("MoonForge/房间工作区")]
        static void Open()=>GetWindow<MoonForgeWorkspace>("房间工作区");

        readonly MoonForgeCanvas canvas=new();
        readonly MoonForgeAtlasPanel atlasPanel=new();
        MoonForgeDrafts drafts;
        SerializedObject fields;
        string titleText="新房间",notice="";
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
            minSize=new Vector2(480,570);
            try
            {
                string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Library/MoonForge"));
                bool fresh=!File.Exists(Path.Combine(folder,"drafts.json")) && !File.Exists(Path.Combine(folder,"drafts.json.bak"));
                drafts=new MoonForgeDrafts(folder);
                if(fresh) { drafts.Layout.plan=EclipsePlan.Rectangle(24,24); Record(); }
                fields=new SerializedObject(drafts.Layout);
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
            fields?.Dispose();
            drafts.Dispose();
            drafts=null;
        }

        void RefreshFiles()=>files=Directory.Exists(Rooms)
            ? Directory.GetFiles(Rooms,"*.json").OrderBy(s=>s).ToArray() : Array.Empty<string>();
        void Info(string text) { notice=text; error=false; }
        void Fail(Exception ex) { notice=ex.Message; error=true; }

        void Update()
        {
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
            fields.Update();
            Info(text);
            Repaint();
        }

        void OnGUI()
        {
            try
            {
                if(drafts!=null && fields!=null) Draw();
            }
            catch(Exception ex) when(!(ex is ExitGUIException)) { Fail(ex); }
            if(notice.Length!=0) EditorGUILayout.HelpBox(notice,error ? MessageType.Error : MessageType.Info);
        }

        void Draw()
        {
            var layout=drafts.Layout;
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                int next=EditorGUILayout.Popup(drafts.Index,drafts.Names,EditorStyles.toolbarPopup);
                if(next!=drafts.Index)
                {
                    drafts.Switch(next);
                    ResetView("已切换草稿");
                }
                GUILayout.Label(drafts.Pending ? "待写入" : "本地草稿",EditorStyles.miniLabel);
                using(new EditorGUI.DisabledScope(!drafts.CanUndo))
                    if(GUILayout.Button("撤销",EditorStyles.toolbarButton)) { drafts.History(false); ResetView("已撤销",true); }
                using(new EditorGUI.DisabledScope(!drafts.CanRedo))
                    if(GUILayout.Button("重做",EditorStyles.toolbarButton)) { drafts.History(true); ResetView("已重做",true); }
                using(new EditorGUI.DisabledScope(!drafts.HasBackup || drafts.Pending))
                    if(GUILayout.Button(new GUIContent("恢复工作区上版","切换所有草稿到上一次本地写入前的状态，再点一次可还原"),EditorStyles.toolbarButton))
                    {
                        drafts.RestoreBackup();
                        ResetView("已恢复整个工作区。再点一次可切回。");
                    }
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                titleText=EditorGUILayout.TextField(titleText,GUILayout.MinWidth(60));
                if(GUILayout.Button("新建"))
                {
                    var fresh=CreateInstance<EclipseLayout>();
                    try { fresh.plan=EclipsePlan.Rectangle(24,24); drafts.Add(titleText,fresh); }
                    finally { DestroyImmediate(fresh); }
                    ResetView("已新建像素房间");
                }
                if(GUILayout.Button("复制草稿")) { drafts.Add(titleText,layout); ResetView("已复制"); }
                if(GUILayout.Button("从游戏布局复制"))
                {
                    var saved=Resources.Load<EclipseLayout>("EclipseRoom/Layout");
                    if(!saved) throw new FileNotFoundException("没有找到游戏布局");
                    drafts.Add("游戏布局",saved);
                    ResetView("已复制到工作区，原资源不受影响");
                }
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                string[] options=new[]{"从 JSON 打开为新草稿"}.Concat(files.Select(f=>Path.GetFileName(f))).ToArray();
                int i=EditorGUILayout.Popup(0,options);
                if(i>0)
                {
                    var file=files[i-1];
                    if(new FileInfo(file).Length>262144) throw new InvalidDataException("布局文件过大");
                    var parsed=EclipseLayoutFile.Read(File.ReadAllText(file));
                    try { drafts.Add(Path.GetFileNameWithoutExtension(file),parsed); }
                    finally { DestroyImmediate(parsed); }
                    ResetView("已读取，保存会生成新文件");
                }
                if(GUILayout.Button("刷新",GUILayout.Width(48))) RefreshFiles();
                if(GUILayout.Button("另存房间",GUILayout.Width(90)))
                {
                    string file=drafts.Publish(Rooms);
                    RefreshFiles();
                    Info("已保存 "+Path.GetFileName(file));
                }
            }
            if(canvas.Brush.Toolbar(layout)) Record();
            if(layout.Custom) canvas.Brush.ZoneBar();
            if(canvas.Draw(layout,Mathf.Clamp(position.height*.39f,156,480))) Record();
            using(new EditorGUILayout.HorizontalScope())
            {
                using(new EditorGUI.DisabledScope(layout.PlayerCount>=EclipsePlacement.MaxPlayers))
                if(GUILayout.Button("补齐四人出生点"))
                {
                    if(EclipsePlacement.Complete(layout,out var errorMessage)) Record();
                    else { notice=errorMessage; error=true; }
                }
                using(new EditorGUI.DisabledScope(layout.reserves.Length>=EclipsePlacement.MaxZones))
                if(GUILayout.Button("添加禁放区"))
                {
                    if(EclipsePlacement.AddReserve(layout,out var reasonText)) Record();
                    else { notice=reasonText; error=true; }
                }
                int players=Mathf.Min(layout.PlayerCount,EclipsePlacement.MaxPlayers);
                seat=Mathf.Clamp(seat,0,players-1);
                seat=EditorGUILayout.Popup(seat,Enumerable.Range(1,players).Select(i=>"试玩 P"+i).ToArray(),GUILayout.Width(90));
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                if(layout.pattern!=EclipseLayout.Pattern.Manual && GUILayout.Button("将预设转为可编辑柱位"))
                {
                    layout.posts=(Vector2[])layout.Positions(layout.pattern).Clone();
                    layout.pattern=EclipseLayout.Pattern.Manual;
                    Record();
                }
                var room=Application.isPlaying ? UnityEngine.Object.FindAnyObjectByType<EclipseRoom>() : null;
                using(new EditorGUI.DisabledScope(!room))
                {
                    if(GUILayout.Button("Play 临时试玩"))
                    {
                        if(!room.TryLayout(layout,seat)) throw new InvalidDataException("布局无效，请按下方提示修正");
                        Info(layout.Custom ? $"P{seat+1} · 踩开关解封，空格试射，门口按 E 出门，R 重置" : $"从 P{seat+1} 出生点试玩，按 R 返回该点");
                    }
                    if(GUILayout.Button("返回像素起点"))
                    {
                        if(!room.StartJourney(MoonForge.Routes.Playable().Generate(EclipseRoom.FirstRun()))) throw new InvalidDataException("起点无效");
                        Info("已回到四向起点");
                    }
                }
            }
            if(layout.Custom && Event.current.type==EventType.MouseMove) Repaint();
            if(needsCheck) { layout.Validate(out reason); needsCheck=false; }
            if(reason!=null) EditorGUILayout.HelpBox(reason+"。可保留草稿，修正后才能另存或试玩。",MessageType.Warning);
            using var pane=new EditorGUILayout.ScrollViewScope(scroll);
            scroll=pane.scrollPosition;
            if(layout.Custom && canvas.Brush.Settings(layout.plan)) Record();
            if(!layout.Custom && atlasPanel.Draw(layout)) Record();
            fields.Update();
            var p=fields.GetIterator();
            bool enter=true;
            while(p.NextVisible(enter))
            {
                enter=false;
                if(layout.Custom && p.propertyPath is "columns" or "rows" or "set" or "stairs" or "carpet" or "banners" or "breeze") continue;
                if(p.propertyPath=="m_Script" || p.propertyPath=="atlas" || p.propertyPath=="jade" ||
                    (p.propertyPath=="posts" && layout.pattern!=EclipseLayout.Pattern.Manual)) continue;
                EditorGUILayout.PropertyField(p,true);
            }
            if(fields.ApplyModifiedPropertiesWithoutUndo()) Record();
        }
    }
}
