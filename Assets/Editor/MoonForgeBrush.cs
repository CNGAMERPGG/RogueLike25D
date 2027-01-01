using System;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;

namespace RogueLike25D.Editor
{
    internal sealed class MoonForgeBrush
    {
        static readonly string[] Tools={"选择","挖空","铺地","门","开关","事件","追兵","擦标记"};
        static readonly string[] Directions={"左上","右上","右下","左下"};
        int tool;
        Vector2Int last;
        bool expanded=true;
        public bool Active=>tool!=0;

        public bool Toolbar(EclipseLayout l)
        {
            using var line=new EditorGUILayout.HorizontalScope();
            if(!l.Custom)
            {
                if(!GUILayout.Button(l.plan!=null && l.plan.Width>0 ? "继续编辑自由轮廓" : "启用自由轮廓和房间标记")) return false;
                if(l.plan==null || l.plan.Width<16) l.plan=EclipsePlan.Rectangle(l.Grid.Columns,l.Grid.Rows);
                l.plan.启用=true;
                return true;
            }
            tool=GUILayout.Toolbar(tool,Tools);
            if(!GUILayout.Button(new GUIContent("标准","暂存自由轮廓，切回标准墙体"),GUILayout.Width(48))) return false;
            tool=0;
            l.plan.启用=false;
            return true;
        }

        internal static void Resize(EclipsePlan p,int w,int h)
        {
            var rows=new string[h];
            for(int y=0;y<h;y++)
                rows[y]=y<p.Height ? p.地形[y].PadRight(w,'.').Substring(0,w) : new string('.',w);
            p.地形=rows;
        }

        public bool Settings(EclipsePlan p)
        {
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.LabelField("自由轮廓 · 左上角为原点，缩小会裁掉末行或末列",EditorStyles.boldLabel);
            using(new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("列",GUILayout.Width(22));
                int w=Mathf.Clamp(EditorGUILayout.DelayedIntField(p.Width),16,96);
                GUILayout.Label("行",GUILayout.Width(22));
                int h=Mathf.Clamp(EditorGUILayout.DelayedIntField(p.Height),16,96);
                if(w!=p.Width || h!=p.Height) Resize(p,w,h);
                p.固定镜头=GUILayout.Toggle(p.固定镜头,"固定镜头");
            }
            p.镜头半高=EditorGUILayout.Slider("镜头半高",p.镜头半高,220,1250);
            expanded=EditorGUILayout.Foldout(expanded,"标记与连接点 · "+p.标记.Length,true);
            if(expanded)
            for(int i=0;i<p.标记.Length;i++)
            {
                using var box=new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
                var m=p.标记[i];
                using(new EditorGUILayout.HorizontalScope())
                {
                    m.名称=EditorGUILayout.TextField(m.类型+"  名称",m.名称);
                    if(GUILayout.Button("移除",GUILayout.Width(48)))
                    {
                        ArrayUtility.RemoveAt(ref p.标记,i);
                        GUI.changed=true;
                        break;
                    }
                }
                var cell=EditorGUILayout.Vector2IntField("列 / 行（从 0 起）",m.Cell);
                m.列=cell.x; m.行=cell.y;
                if(m.类型=="门")
                {
                    m.朝向=Directions[EditorGUILayout.Popup("朝向",Math.Max(0,Array.IndexOf(Directions,m.朝向)),Directions)];
                    m.门宽=EditorGUILayout.IntSlider("门宽",m.门宽,1,8);
                    m.封门=EditorGUILayout.Toggle("初始封门",m.封门);
                    m.开关=EditorGUILayout.TextField("解封开关名称",m.开关);
                }
                p.标记[i]=m;
            }
            return EditorGUI.EndChangeCheck();
        }

        public bool Apply(EclipsePlan p,Vector2Int cell,bool drag)
        {
            if(!Active || (drag && tool>=3 && tool<=6)) return false;
            var start=drag ? last : cell;
            last=cell;
            if(cell.x<0 || cell.y<0 || cell.x>=p.Width || cell.y>=p.Height) return false;
            if(start.x<0 || start.y<0 || start.x>=p.Width || start.y>=p.Height) start=cell;
            int steps=Math.Max(1,Math.Max(Math.Abs(start.x-cell.x),Math.Abs(start.y-cell.y)));
            bool changed=false;
            for(int i=1;i<=steps;i++)
            {
                var c=Vector2Int.RoundToInt(Vector2.Lerp(start,cell,(float)i/steps));
                changed|=Paint(p,c,Tools[tool]);
            }
            return changed;
        }

        internal static bool Paint(EclipsePlan p,Vector2Int c,string action)
        {
            int x=c.x,y=c.y;
            if(x<0 || y<0 || x>=p.Width || y>=p.Height) return false;
            if(action=="挖空" || action=="铺地")
            {
                char ch=action=="挖空" ? '#' : '.';
                if(p.地形[y][x]==ch) return false;
                var row=p.地形[y].ToCharArray();
                row[x]=ch;
                p.地形[y]=new string(row);
                return true;
            }
            for(int i=0;i<p.标记.Length;i++)
            {
                var m=p.标记[i];
                for(int k=0;k<(m.类型=="门" ? m.门宽 : 1);k++)
                {
                    if(m.Part(k)!=c) continue;
                    if(action!="擦标记") return false;
                    ArrayUtility.RemoveAt(ref p.标记,i);
                    return true;
                }
            }
            if(action=="擦标记" || !p.Has(c) || p.标记.Length>=64) return false;
            int id=1;
            while(Array.Exists(p.标记,m=>m.名称==action+id)) id++;
            var mark=new EclipsePoint{类型=action,名称=action+id,列=x,行=y};
            if(action=="门")
            {
                mark.门宽=1;
                foreach(string dir in Directions)
                {
                    mark.朝向=dir;
                    if(!p.Has(c+mark.Normal)) break;
                }
            }
            ArrayUtility.Add(ref p.标记,mark);
            return true;
        }
    }
}
