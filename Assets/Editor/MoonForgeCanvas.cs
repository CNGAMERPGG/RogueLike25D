using System.Collections.Generic;
using System.Linq;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;

namespace RogueLike25D.Editor
{
    internal sealed partial class MoonForgeCanvas : System.IDisposable
    {
        readonly HashSet<int> selected=new();
        bool showGrid,showPosts=true,showSpawn=true,showLimits,showZones=true,snap=true;
        readonly MoonForgePreview artwork=new();
        bool showArt=true;
        public void Dispose()=>artwork.Dispose();
        float zoom=1;
        Vector2 pan,origin;
        int anchor;
        bool panning,painting,painted,showEdges;
        EclipseBorder outline;
        public void InvalidateOutline()
        {
            outline=null;
            artwork.Invalidate();
        }
        public readonly MoonForgeBrush Brush=new();
        Vector2[] before;
        Vector2[] team;
        EclipseReserve[] zones;
        Vector2 spawn;
        // Posts use their array index. Negative IDs hold P1..P4 followed by reserved zones.
        const int Spawn=-1, FirstZone=Spawn-EclipsePlacement.MaxPlayers, None=int.MinValue;

        public bool Dragging=>movingMark || painting || before!=null;
        public void Reset(bool keepView=false)
        {
            InvalidateOutline();
            painting=painted=false;
            ClearSelection();
            movingMark=false;
            Brush.Tool=0;
            Brush.Blocked=customSize=false;
            tip=null;
            before=null;
            if(keepView) return;
            zoom=1;
            pan=Vector2.zero;
        }

        internal static Vector2 Snap(Vector2 point)
        {
            float u=Mathf.Round((point.y/EclipseGrid.Dy+point.x/EclipseGrid.Dx)*.5f);
            float v=Mathf.Round((point.y/EclipseGrid.Dy-point.x/EclipseGrid.Dx)*.5f);
            MoonForge.Geometry.Project(u,v,out float x,out float y);
            return new Vector2(x,y);
        }

        internal static void Move(EclipseLayout layout,IEnumerable<int> ids,Vector2[] start,
            Vector2 initialSpawn,int reference,Vector2 offset,bool align,
            Vector2[] teamStart=null,EclipseReserve[] zoneStart=null)
        {
            Vector2 Initial(int i)=>i>=0 ? start[i] : i==Spawn ? initialSpawn :
                i<=FirstZone ? zoneStart[FirstZone-i].center : teamStart[-2-i];
            Vector2 pivot=Initial(reference);
            Vector2 target=pivot+offset;
            var delta=(align ? Snap(target) : (Vector2)Vector2Int.RoundToInt(target))-pivot;
            foreach(int i in ids)
            {
                var position=Initial(i)+delta;
                if(i>=0)
                {
                    if(!layout.Custom || !layout.plan.Rule(i).锁定) layout.posts[i]=position;
                }
                else if(i==Spawn) layout.spawn=position;
                else if(i<=FirstZone) layout.reserves[FirstZone-i].center=position;
                else layout.teammates[-2-i]=position;
            }
        }

        internal static Vector2 ZoomPan(Vector2 original,Vector2 cursor,float ratio) =>
            cursor-(cursor-original)*ratio;

        void ViewMenu()
        {
            var menu=new GenericMenu();
            menu.AddItem(new GUIContent("实机画面"),showArt,()=>showArt=!showArt);
            menu.AddItem(new GUIContent("格线"),showGrid,()=>showGrid=!showGrid);
            menu.AddItem(new GUIContent("墙线"),showEdges,()=>showEdges=!showEdges);
            menu.AddItem(new GUIContent("碰撞"),showLimits,()=>showLimits=!showLimits);
            menu.AddItem(new GUIContent("出生点"),showSpawn,()=>showSpawn=!showSpawn);
            menu.AddItem(new GUIContent("柱位"),showPosts,()=>showPosts=!showPosts);
            menu.AddItem(new GUIContent("禁放区"),showZones,()=>showZones=!showZones);
            menu.ShowAsContext();
        }

        public bool Draw(EclipseLayout layout,float height,bool valid)
        {
            var grid=layout.Grid;
            if(!grid.Valid) return false;
            bool manual=layout.pattern==EclipseLayout.Pattern.Manual;
            var points=layout.Positions(layout.pattern);
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if(GUILayout.Button("视图",EditorStyles.toolbarDropDown,GUILayout.Width(54))) ViewMenu();
                snap=GUILayout.Toggle(snap,"吸附",EditorStyles.toolbarButton);
                GUILayout.FlexibleSpace();
                GUILayout.Label(!valid ? "修正模式" : showArt ? "实机" : "结构");
                GUILayout.Label(zoom.ToString("0.0")+"×");
                if(GUILayout.Button("居中",EditorStyles.toolbarButton)) Reset();
            }
            int players=Mathf.Min(layout.PlayerCount,EclipsePlacement.MaxPlayers);
            int zoneCount=Mathf.Min(layout.reserves.Length,EclipsePlacement.MaxZones);
            selected.RemoveWhere(i=>i>=0 ? !showPosts || i>=points.Length :
                i<=FirstZone ? !showZones || FirstZone-i>=zoneCount : !showSpawn || -i>players);
            Rect area=GUILayoutUtility.GetRect(100,height,GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(area,new Color(.065f,.056f,.098f));
            GUI.BeginGroup(area);
            Rect rect=new(Vector2.zero,area.size);
            Event e=Event.current;
            int control=GUIUtility.GetControlID(FocusType.Passive);
            bool over=rect.Contains(e.mousePosition);
            if(over && e.type==EventType.ScrollWheel && !Dragging)
            {
                float next=Mathf.Clamp(zoom*Mathf.Pow(1.12f,-e.delta.y/3),.55f,6);
                pan=ZoomPan(pan,e.mousePosition-rect.center,next/zoom);
                zoom=next;
                e.Use();
            }
            bool art=showArt && valid && layout.Custom && !Dragging;
            float scale=Mathf.Max(.01f,Mathf.Min((area.width-34)/grid.Width,(area.height-34)/(grid.Height+330)))*zoom;
            var pivot=rect.center+pan+new Vector2(0,55*scale);
            Vector2 At(Vector2 p)=>pivot+p*scale;
            if(art && e.type==EventType.Repaint && area.width>1 && area.height>1)
            {
                float factor=Mathf.Min(EditorGUIUtility.pixelsPerPoint*2,3072/Mathf.Max(area.width,area.height));
                var tex=artwork.Render(layout,Mathf.RoundToInt(area.width*factor),Mathf.RoundToInt(area.height*factor),
                    (pivot-rect.center)*factor,scale*factor);
                if(tex) GUI.DrawTexture(rect,tex,ScaleMode.StretchToFill,false);
                else art=false;
            }
            int hit=None,point=-1;
            float nearest=11;
            Handles.BeginGUI();
            Color previous=Handles.color;
            Handles.color=new Color(.235f,.199f,.31f);
            if(!art) Handles.DrawAAConvexPolygon(At(grid.North),At(grid.East),At(-grid.North),At(-grid.East));
            if(showGrid)
            {
                Handles.color=new Color(.85f,.8f,1,.14f);
                for(int i=1;i<grid.Columns;i++) Handles.DrawLine(At(grid.Corner(i,0)),At(grid.Corner(i,grid.Rows)));
                for(int j=1;j<grid.Rows;j++) Handles.DrawLine(At(grid.Corner(0,j)),At(grid.Corner(grid.Columns,j)));
            }
            if(layout.Custom)
            {
                var plan=layout.plan;
                Handles.color=new Color(.06f,.05f,.085f);
                if(!art)
                for(int y=0;y<plan.Height;y++)
                for(int x=0;x<plan.Width;x++)
                {
                    if(plan.Has(x,y)) continue;
                    int start=x;
                    while(x+1<plan.Width && !plan.Has(x+1,y)) x++;
                    Handles.DrawAAConvexPolygon(At(grid.Corner(start,y)),At(grid.Corner(x+1,y)),
                        At(grid.Corner(x+1,y+1)),At(grid.Corner(start,y+1)));
                }
                if(showEdges && e.type==EventType.Repaint)
                {
                    if(outline==null || painting) outline=new EclipseBorder(plan);
                    foreach(var edge in outline.Edges)
                    {
                        Handles.color=edge.Opening ? Color.cyan : new Color(.8f,.72f,.94f,.9f);
                        Handles.DrawLine(At(grid.Corner(edge.A.x,edge.A.y)),At(grid.Corner(edge.B.x,edge.B.y)),edge.Opening ? 4 : 2);
                    }
                }
                var cursor=plan.Cell((e.mousePosition-pivot)/scale);
                for(int j=0;j<plan.标记.Length;j++)
                {
                    var m=plan.标记[j];
                    if(m.类型=="追兵") continue;
                    Handles.color=m.封门 ? new Color(1,.42f,.34f) : Color.cyan;
                    var a=At(plan.Center(m.Cell));
                    if(m.类型=="门") a=At(EclipseBorder.DoorCenter(plan,m));
                    if((a-e.mousePosition).sqrMagnitude<121 || m.Cell==cursor) point=j;
                    for(int k=1;k<m.门宽 && k<=8;k++) if(m.Part(k)==cursor) point=j;
                    if(j==mark) Handles.color=Color.yellow;
                    if(!art || j==mark || point==j) Handles.DrawSolidDisc(a,Vector3.forward,5);
                    if(m.类型=="门" && (!art || j==mark || point==j))
                    {
                        var half=new Vector2(EclipseGrid.Dx,m.Normal.x!=0 ? -EclipseGrid.Dy : EclipseGrid.Dy)*(m.门宽*.5f*scale);
                        Handles.DrawAAPolyLine(4,a-half,a+half);
                        Handles.DrawAAPolyLine(2,a,a+(plan.Center(m.Cell+m.Normal)-plan.Center(m.Cell))*scale);
                    }
                    if(!art || j==mark || point==j) GUI.Label(new Rect(a.x+5,a.y-19,125,20),m.名称);
                }
                if(over && Brush.Active)
                {
                    var cell=plan.Cell((e.mousePosition-pivot)/scale);
                    var a=At(plan.Center(cell));
                    Handles.color=Color.yellow;
                    Handles.DrawWireDisc(a,Vector3.forward,6);
                    GUI.Label(new Rect(6,4,140,20),$"列 {cell.x}  行 {cell.y}");
                }
            }
            if(!layout.Custom && layout.stairs)
            {
                Handles.color=new Color(1,.72f,.3f);
                Handles.DrawAAPolyLine(4,At(grid.OnSteps(0,-EclipseGrid.HalfOpening)),At(grid.OnSteps(0,EclipseGrid.HalfOpening)));
            }
            if(showZones)
            for(int z=0;z<zoneCount;z++)
            {
                int id=FirstZone-z;
                var zone=layout.reserves[z];
                var center=At(zone.center);
                float radius=Mathf.Max(1,zone.radius*scale);
                Handles.color=new Color(1,.25f,.13f,.23f);
                Handles.DrawSolidDisc(center,Vector3.forward,radius);
                Handles.color=selected.Contains(id) ? Color.yellow : new Color(1,.52f,.28f);
                Handles.DrawWireDisc(center,Vector3.forward,radius);
                Handles.DrawWireDisc(center,Vector3.forward,7);
                GUI.Label(new Rect(center.x+9,center.y+3,70,20),"禁 "+(z+1));
                float distance=Vector2.Distance(center,e.mousePosition);
                float d=Mathf.Min(distance,Mathf.Abs(distance-radius)+5);
                if(d<nearest) { hit=id; nearest=d; }
            }
            for(int i=-players;i<points.Length;i++)
            {
                bool player=i<0;
                if(player ? !showSpawn : !showPosts) continue;
                Vector2 p=At(player ? layout.StartAt(-i-1) : points[i]);
                float d=Vector2.Distance(p,e.mousePosition);
                if((manual || player || layout.Custom) && d<=nearest) { hit=i; nearest=d; }
                Handles.color=player ? new Color(.4f,1,.7f) : new Color(.79f,.66f,1);
                if(!player && showLimits) Handles.DrawWireDisc(p,Vector3.forward,EclipseLayout.Clearance*scale);
                if(!art || player || selected.Contains(i)) Handles.DrawSolidDisc(p,Vector3.forward,5);
                if(selected.Contains(i))
                {
                    Handles.color=Color.yellow;
                    Handles.DrawWireDisc(p,Vector3.forward,9);
                }
                if(!art || player || selected.Contains(i)) GUI.Label(new Rect(p.x+8,p.y-10,32,20),player ? "P"+(-i) : (i+1).ToString());
            }
            Handles.color=previous;
            Handles.EndGUI();
            bool done=false;
            if(over && e.type==EventType.MouseDown && (e.button==0 || e.button==2))
            {
                painting=e.button==0 && layout.Custom && Brush.Active;
                if(e.button==0 && !painting && layout.Custom && point>=0)
                {
                    ClearSelection();
                    mark=point;
                    movingMark=true;
                    markChanged=false;
                }
                else if(e.button==0 && !painting) mark=-1;
                panning=e.button==2 || hit==None;
                if(movingMark) origin=e.mousePosition;
                else if(painting)
                    painted=Paint(layout,layout.plan.Cell((e.mousePosition-pivot)/scale),hit,point,false);
                else if(!layout.Custom || panning)
                {
                    if(e.button==0 && !e.shift) selected.Clear();
                }
                else
                {
                    if(!e.shift && !selected.Contains(hit)) selected.Clear();
                    if(e.shift && selected.Contains(hit)) selected.Remove(hit);
                    else
                    {
                        selected.Add(hit);
                        anchor=hit;
                        origin=e.mousePosition;
                        before=(Vector2[])points.Clone();
                        team=(Vector2[])layout.teammates.Clone();
                        zones=(EclipseReserve[])layout.reserves.Clone();
                        spawn=layout.spawn;
                    }
                }
                GUIUtility.hotControl=control;
                e.Use();
            }
            if(GUIUtility.hotControl==control)
            {
                if(e.type==EventType.MouseDrag)
                {
                    if(movingMark && over)
                    {
                        var p=layout.plan;
                        var c=p.Cell((e.mousePosition-pivot)/scale);
                        var m=p.标记[mark];
                        if(m.类型=="门") MoonForgeBrush.SnapDoor(p,ref m,c);
                        else if(p.Has(c)) { m.列=c.x; m.行=c.y; }
                        if(!m.Equals(p.标记[mark])) { p.标记[mark]=m; markChanged=true; InvalidateOutline(); }
                    }
                    else if(painting)
                    {
                        if(over) painted|=Paint(layout,layout.plan.Cell((e.mousePosition-pivot)/scale),hit,point,true);
                    }
                    else if(panning) pan+=e.delta;
                    else if(Dragging)
                    {
                        if(!manual && selected.Any(id=>id>=0)) Manual(layout);
                        Move(layout,selected,before,spawn,anchor,(e.mousePosition-origin)/scale,snap,team,zones);
                    }
                    e.Use();
                }
                if(e.rawType==EventType.MouseUp || e.type==EventType.Ignore)
                {
                    done=movingMark ? markChanged : painting ? painted : Dragging;
                    movingMark=false;
                    painting=painted=false;
                    before=null;
                    GUIUtility.hotControl=0;
                    if(e.type!=EventType.Ignore) e.Use();
                }
            }
            GUI.EndGroup();
            if(Dragging) GUI.changed=true;
            return done;
        }
    }
}
