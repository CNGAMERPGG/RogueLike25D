using System.Collections.Generic;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;

namespace RogueLike25D.Editor
{
    internal sealed class MoonForgeCanvas
    {
        readonly HashSet<int> selected=new();
        bool showGrid=true,showPosts=true,showSpawn=true,showLimits=true,showZones=true,snap=true;
        float zoom=1;
        Vector2 pan,origin;
        int anchor;
        bool panning;
        Vector2[] before;
        Vector2[] team;
        EclipseReserve[] zones;
        Vector2 spawn;
        // Posts use their array index. Negative IDs hold P1..P4 followed by reserved zones.
        const int Spawn=-1, FirstZone=Spawn-EclipsePlacement.MaxPlayers, None=int.MinValue;

        public bool Dragging=>before!=null;
        public void Reset(bool keepView=false)
        {
            selected.Clear();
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
                if(i>=0) layout.posts[i]=position;
                else if(i==Spawn) layout.spawn=position;
                else if(i<=FirstZone) layout.reserves[FirstZone-i].center=position;
                else layout.teammates[-2-i]=position;
            }
        }

        internal static Vector2 ZoomPan(Vector2 original,Vector2 cursor,float ratio) =>
            cursor-(cursor-original)*ratio;

        public bool Draw(EclipseLayout layout,float height)
        {
            var grid=layout.Grid;
            if(!grid.Valid) return false;
            bool manual=layout.pattern==EclipseLayout.Pattern.Manual;
            var points=layout.Positions(layout.pattern);
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                showGrid=GUILayout.Toggle(showGrid,"格线",EditorStyles.toolbarButton);
                showPosts=GUILayout.Toggle(showPosts,"柱位",EditorStyles.toolbarButton);
                showSpawn=GUILayout.Toggle(showSpawn,"出生",EditorStyles.toolbarButton);
                showZones=GUILayout.Toggle(showZones,"禁放",EditorStyles.toolbarButton);
                showLimits=GUILayout.Toggle(showLimits,"碰撞",EditorStyles.toolbarButton);
                snap=GUILayout.Toggle(snap,"吸附",EditorStyles.toolbarButton);
                GUILayout.FlexibleSpace();
                GUILayout.Label(zoom.ToString("0.0")+"×");
                if(GUILayout.Button("居中",EditorStyles.toolbarButton)) Reset();
            }
            int players=Mathf.Min(layout.PlayerCount,EclipsePlacement.MaxPlayers);
            int zoneCount=Mathf.Min(layout.reserves.Length,EclipsePlacement.MaxZones);
            selected.RemoveWhere(i=>i>=0 ? !manual || !showPosts || i>=points.Length :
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
            float scale=Mathf.Max(.01f,Mathf.Min((area.width-34)/grid.Width,(area.height-34)/grid.Height))*zoom;
            Vector2 At(Vector2 p)=>rect.center+pan+p*scale;
            int hit=None;
            float nearest=11;
            Handles.BeginGUI();
            Color previous=Handles.color;
            Handles.color=new Color(.235f,.199f,.31f);
            Handles.DrawAAConvexPolygon(At(grid.North),At(grid.East),At(-grid.North),At(-grid.East));
            if(showGrid)
            {
                Handles.color=new Color(.85f,.8f,1,.14f);
                for(int i=1;i<grid.Columns;i++) Handles.DrawLine(At(grid.Corner(i,0)),At(grid.Corner(i,grid.Rows)));
                for(int j=1;j<grid.Rows;j++) Handles.DrawLine(At(grid.Corner(0,j)),At(grid.Corner(grid.Columns,j)));
            }
            if(layout.stairs)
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
                if((manual || player) && d<=nearest) { hit=i; nearest=d; }
                Handles.color=player ? new Color(.4f,1,.7f) : new Color(.79f,.66f,1);
                if(!player && showLimits) Handles.DrawWireDisc(p,Vector3.forward,EclipseLayout.Clearance*scale);
                Handles.DrawSolidDisc(p,Vector3.forward,5);
                if(selected.Contains(i))
                {
                    Handles.color=Color.yellow;
                    Handles.DrawWireDisc(p,Vector3.forward,9);
                }
                GUI.Label(new Rect(p.x+8,p.y-10,32,20),player ? "P"+(-i) : (i+1).ToString());
            }
            Handles.color=previous;
            Handles.EndGUI();
            bool done=false;
            if(over && e.type==EventType.MouseDown && (e.button==0 || e.button==2))
            {
                panning=e.button==2 || hit==None;
                if(panning)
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
                        before=(Vector2[])layout.posts.Clone();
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
                    if(panning) pan+=e.delta;
                    else if(Dragging) Move(layout,selected,before,spawn,anchor,(e.mousePosition-origin)/scale,snap,team,zones);
                    e.Use();
                }
                if(e.rawType==EventType.MouseUp || e.type==EventType.Ignore)
                {
                    done=Dragging;
                    before=null;
                    GUIUtility.hotControl=0;
                    if(e.type!=EventType.Ignore) e.Use();
                }
            }
            GUI.EndGroup();
            EditorGUILayout.LabelField("已选 "+selected.Count+"    ·    滚轮缩放，拖空白平移，Shift 多选，拖动黄圈整组移动",EditorStyles.miniLabel);
            return done;
        }
    }
}
