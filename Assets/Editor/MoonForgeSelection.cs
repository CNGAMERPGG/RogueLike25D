using System;
using System.Linq;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;

namespace RogueLike25D.Editor
{
    internal sealed partial class MoonForgeCanvas
    {
        static readonly string[] Kinds={"战斗","商店","事件","精英","首领","起点","宝箱","密室","钥匙"};
        static readonly int[] Sizes={16,20,32,48,64};
        static readonly string[] SizeLabels={"微型 16","小型 20","中型 32","大型 48","巨型 64","自定义"};
        int mark=-1;
        bool movingMark,markChanged,customSize;
        string tip;
        public void Tools(EclipseLayout l)
        {
            using var bar=new EditorGUILayout.VerticalScope(GUILayout.Width(63));
            GUILayout.Space(4);
            using(new EditorGUI.DisabledScope(!l.Custom))
                for(int i=0;i<MoonForgeBrush.Tools.Length;i++)
                {
                    bool active=Brush.Tool==i;
                    if(GUILayout.Toggle(active,MoonForgeBrush.Tools[i],"Button",GUILayout.Height(28)) && !active)
                    {
                        Brush.Tool=i;
                        ClearSelection();
                        tip=null;
                        if(Brush.Action=="禁放区") showZones=true;
                        if(Brush.Action=="出生点") showSpawn=true;
                        if(Brush.Action=="灯柱") showPosts=true;
                    }
                }
        }

        void ClearSelection() { selected.Clear(); mark=-1; }
        void Pick(int id) { ClearSelection(); selected.Add(id); Brush.Tool=0; }
        static void Manual(EclipseLayout l)
        {
            if(l.pattern==EclipseLayout.Pattern.Manual) return;
            l.posts=(Vector2[])l.Positions(l.pattern).Clone();
            l.pattern=EclipseLayout.Pattern.Manual;
        }

        internal static bool RemovePost(EclipseLayout l,int id)
        {
            if(l.plan.Rule(id).锁定) return false;
            Manual(l);
            ArrayUtility.RemoveAt(ref l.posts,id);
            if(id<l.plan.物件规则.Length) ArrayUtility.RemoveAt(ref l.plan.物件规则,id);
            return true;
        }

        bool Remove(EclipseLayout l,int id,int point)
        {
            if(point>=0) MoonForgeBrush.RemoveMark(l.plan,point);
            else if(id==None || id==Spawn) return false;
            else if(id>=0)
            {
                if(!RemovePost(l,id)) { tip="请先解锁灯柱"; return false; }
            }
            else if(id<=FirstZone) ArrayUtility.RemoveAt(ref l.reserves,FirstZone-id);
            else ArrayUtility.RemoveAt(ref l.teammates,-2-id);
            ClearSelection();
            return true;
        }

        bool Paint(EclipseLayout l,Vector2Int c,int hit,int point,bool drag)
        {
            var p=l.plan;
            string action=Brush.Action;
            if(action=="铺地" || action=="挖空") return Brush.Stroke(p,c,drag);
            if(drag) return false;
            tip=null;
            if(action=="橡皮") return Remove(l,hit,point);
            if(!p.Has(c) && action!="门") return false;
            Vector2 v=p.Center(c);
            if(action=="灯柱")
            {
                if(l.Positions(l.pattern).Length>=EclipseLayout.MaxPosts) { tip="已达 16 根灯柱上限"; return false; }
                Manual(l);
                ArrayUtility.Add(ref l.posts,v);
                Pick(l.posts.Length-1);
            }
            else if(action=="出生点")
            {
                if(l.PlayerCount>=4) { tip="已有四个出生点，可用选择工具移动"; return false; }
                ArrayUtility.Add(ref l.teammates,v);
                Pick(-l.PlayerCount);
            }
            else if(action=="禁放区")
            {
                if(l.reserves.Length>=16) { tip="已达 16 个禁放区上限"; return false; }
                ArrayUtility.Add(ref l.reserves,new EclipseReserve{center=v,radius=64});
                Pick(FirstZone-l.reserves.Length+1);
            }
            else
            {
                if(!MoonForgeBrush.Paint(p,c,action))
                {
                    tip=action=="门" ? "请点空闲的墙边，门会自动吸附" : "请选择空闲地格";
                    return false;
                }
                ClearSelection();
                mark=p.标记.Length-1;
                Brush.Tool=0;
            }
            return true;
        }

        public bool Properties(EclipseLayout l,string title,ref int seat)
        {
            if(!l.Custom)
            {
                EditorGUILayout.LabelField("旧版房间",EditorStyles.boldLabel);
                EditorGUILayout.HelpBox("转为自由轮廓后可在画布编辑，原文件保留。",MessageType.Info);
                if(!GUILayout.Button("启用像素编辑")) return false;
                if(l.plan==null || l.plan.Width<16) l.plan=EclipsePlan.Rectangle(l.Grid.Columns,l.Grid.Rows);
                l.plan.启用=true;
                return true;
            }
            if(!string.IsNullOrEmpty(tip)) EditorGUILayout.HelpBox(tip,MessageType.Info);
            var p=l.plan;
            if(mark>=p.标记.Length) mark=-1;
            if(mark>=0)
            {
                var m=p.标记[mark];
                EditorGUILayout.LabelField(m.名称,EditorStyles.boldLabel);
                if(m.类型=="门")
                {
                    EditorGUILayout.LabelField("朝向",m.朝向+" · 自动");
                    var width=EditorGUILayout.IntSlider("门宽",m.门宽,1,8);
                    if(width!=m.门宽)
                    {
                        var next=m; next.门宽=width;
                        if(MoonForgeBrush.SnapDoor(p,ref next,m.Cell)) m=next;
                    }
                    m.封门=EditorGUILayout.Toggle("封门",m.封门);
                    if(m.封门)
                    {
                        var choices=new[]{"外部事件"}.Concat(p.标记.Where(a=>a.类型=="开关").Select(a=>a.名称)).ToArray();
                        int i=Math.Max(0,Array.IndexOf(choices,m.开关));
                        int next=EditorGUILayout.Popup("解锁",i,choices);
                        if(next!=i) m.开关=next==0 ? "" : choices[next];
                    }
                    else m.开关="";
                }
                EditorGUILayout.HelpBox("拖动标记可移动，点空白返回房间属性。",MessageType.None);
                if(GUILayout.Button("移除"+m.类型)) return Remove(l,None,mark);
                if(m.Equals(p.标记[mark])) return false;
                p.标记[mark]=m;
                return true;
            }
            if(selected.Count>1)
            {
                EditorGUILayout.LabelField($"已选 {selected.Count} 个对象",EditorStyles.boldLabel);
                if(GUILayout.Button("取消选择")) ClearSelection();
                return false;
            }
            if(selected.Count==1)
            {
                int id=selected.First();
                if(id>=0)
                {
                    EditorGUILayout.LabelField("灯柱 "+(id+1),EditorStyles.boldLabel);
                    var rule=p.Rule(id);
                    rule.允许通行=!EditorGUILayout.Toggle("阻挡移动",!rule.允许通行);
                    rule.弹道穿透=!EditorGUILayout.Toggle("阻挡弹道",!rule.弹道穿透);
                    rule.锁定=EditorGUILayout.Toggle("锁定位置",rule.锁定);
                    if(!p.Rule(id).Equals(rule))
                    {
                        if(p.物件规则.Length<=id) Array.Resize(ref p.物件规则,id+1);
                        p.物件规则[id]=rule;
                        tip=null;
                        return true;
                    }
                    using(new EditorGUI.DisabledScope(rule.锁定))
                        if(GUILayout.Button("移除灯柱")) return Remove(l,id,-1);
                }
                else if(id<=FirstZone)
                {
                    EditorGUILayout.LabelField("禁放区",EditorStyles.boldLabel);
                    int i=FirstZone-id;
                    float radius=EditorGUILayout.Slider("半径",l.reserves[i].radius,10,600);
                    if(radius!=l.reserves[i].radius) { l.reserves[i].radius=radius; return true; }
                    if(GUILayout.Button("移除禁放区")) return Remove(l,id,-1);
                }
                else
                {
                    EditorGUILayout.LabelField("出生点 P"+(-id),EditorStyles.boldLabel);
                    if(GUILayout.Button("设为试玩位置")) seat=-id-1;
                    if(id!=Spawn && GUILayout.Button("移除出生点")) return Remove(l,id,-1);
                    if(Complete(l)) return true;
                }
                return false;
            }
            EditorGUILayout.LabelField("房间属性",EditorStyles.boldLabel);
            string name=EditorGUILayout.DelayedTextField("名称",title);
            bool changed=false;
            if(name!=title && !string.IsNullOrWhiteSpace(name)) { p.房间名=name.Trim(); changed=true; }
            int type=EditorGUILayout.Popup("类型",Array.IndexOf(Kinds,p.房间类型),Kinds);
            if(type>=0 && Kinds[type]!=p.房间类型) { p.房间类型=Kinds[type]; changed=true; }
            int preset=p.Width==p.Height ? Array.IndexOf(Sizes,p.Width) : -1;
            int selectedSize=customSize || preset<0 ? Sizes.Length : preset;
            int size=EditorGUILayout.Popup("大小",selectedSize,SizeLabels);
            if(size!=selectedSize) customSize=size==Sizes.Length;
            int w=p.Width,h=p.Height;
            if(size==Sizes.Length)
            {
                w=Mathf.Clamp(EditorGUILayout.DelayedIntField("列",w),16,96);
                h=Mathf.Clamp(EditorGUILayout.DelayedIntField("行",h),16,96);
            }
            else w=h=Sizes[size];
            if(w!=p.Width || h!=p.Height)
            {
                Brush.Blocked=!MoonForgeBrush.Resize(p,w,h);
                changed|=!Brush.Blocked;
            }
            if(Brush.Blocked) EditorGUILayout.HelpBox("缩小会裁掉锁定区域，已保留原尺寸。",MessageType.Warning);
            EditorGUILayout.Space(10);
            if(Complete(l)) changed=true;
            if(p.标记.Length>0)
            {
                int next=EditorGUILayout.Popup(0,new[]{"定位门或事件…"}.Concat(p.标记.Select(m=>m.名称)).ToArray());
                if(next>0) { mark=next-1; Brush.Tool=0; }
            }
            return changed;
        }

        bool Complete(EclipseLayout l)
        {
            if(l.PlayerCount==4 || !GUILayout.Button("补齐四人出生点")) return false;
            return EclipsePlacement.Complete(l,out tip);
        }
    }
}
