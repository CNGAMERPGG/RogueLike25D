using System;
using System.IO;
using System.Linq;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RogueLike25D.Editor
{
    internal sealed class MoonForgeAtlasPanel
    {
        const string Folder="Assets/Resources/EclipseRoom/";
        bool expanded,cutting;
        string[] names;
        string choice="",title="";
        Texture2D source;
        int grid,padding=3,active;
        EclipseAtlas preview;
        string error="";
        bool themeOpen;

        internal static EclipseAtlas Slice(Texture2D texture,int columns,int padding)
        {
            if(!texture || (columns!=1 && columns!=2 && columns!=4) || padding<0 || padding>32)
                throw new InvalidDataException("请选择有效图像和切片参数");
            var path=AssetDatabase.GetAssetPath(texture);
            if(!EclipseAtlas.ValidName(texture.name) || path!=Folder+texture.name+".png")
                throw new InvalidDataException("请把 PNG 放在 "+Folder+" 下，文件名只用文字、数字、短横线和下划线");
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!importer) throw new InvalidDataException("无法读取原始尺寸");
            importer.GetSourceTextureWidthAndHeight(out int width,out int height);
            if((long)width*height>16777216) throw new InvalidDataException("原图请控制在 1677 万像素以内");
            // Decode a temporary copy so slicing never flips Read/Write on the source asset.
            var image=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if(!image.LoadImage(File.ReadAllBytes(path))) throw new InvalidDataException("无法读取 PNG");
                var pixels=image.GetPixels32();
                int w=image.width,h=image.height,rows=4/columns;
                var result=new EclipseAtlas{版本=1,图像=texture.name,图宽=w,图高=h,切片=new EclipseAtlas.Slice[4]};
                for(int i=0;i<4;i++)
                {
                    int x=i%columns,y=i/columns;
                    int left=x*w/columns,right=(x+1)*w/columns,top=y*h/rows,bottom=(y+1)*h/rows;
                    int l=right,r=left,t=bottom,b=top;
                    for(int v=top;v<bottom;v++)
                    for(int u=left;u<right;u++)
                    {
                        if(pixels[(h-1-v)*w+u].a<=50) continue;
                        l=Math.Min(l,u); r=Math.Max(r,u+1);
                        t=Math.Min(t,v); b=Math.Max(b,v+1);
                    }
                    if(l>=r || t>=b) throw new InvalidDataException(EclipseAtlas.Role(i)+" 区域没有可见像素");
                    l=Math.Max(l-padding,left); t=Math.Max(t-padding,top);
                    r=Math.Min(r+padding,right); b=Math.Min(b+padding,bottom);
                    result.切片[i]=new EclipseAtlas.Slice{用途=EclipseAtlas.Role(i),左=l,上=t,宽=r-l,高=b-t};
                }
                result.Validate(4);
                return result;
            }
            finally { Object.DestroyImmediate(image); }
        }

        internal static string Save(EclipseAtlas atlas,string id)
        {
            if(!EclipseAtlas.ValidName(id)) throw new InvalidDataException("图集名称限 1～80 个文字、数字、短横线或下划线");
            atlas.Validate(4);
            var path=Folder+EclipseAtlas.Prefix+id+".json";
            if(File.Exists(path) || File.Exists(path+".meta")) throw new IOException("同名图集已存在，请另取名称");
            using(var stream=File.Open(path,FileMode.CreateNew))
            using(var writer=new StreamWriter(stream)) writer.Write(JsonUtility.ToJson(atlas,true));
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            EclipseAtlas.Load(id,4);
            return path;
        }

        void Refresh()
        {
            names=new[]{"原版素材"}.Concat(Directory.GetFiles(Folder,"Atlas-*.json")
                .Select(p=>Path.GetFileNameWithoutExtension(p).Substring(EclipseAtlas.Prefix.Length))
                .Where(s=>s!="Architecture" && s!="Chambers").OrderBy(s=>s)).ToArray();
        }

        void Select(string name)
        {
            choice=name;
            preview=null;
            if(name!="") preview=EclipseAtlas.Load(name,4);
        }

        void Adjust(EclipseAtlas atlas)
        {
            active=GUILayout.Toolbar(active,new[]{"柱灯","地毯","挂旗","碎石"});
            var cut=atlas.切片[active];
            var area=GUILayoutUtility.GetRect(100,204,GUILayout.ExpandWidth(true));
            float scale=Mathf.Min(area.width/atlas.图宽,area.height/atlas.图高);
            var size=new Vector2(atlas.图宽,atlas.图高)*scale;
            var image=new Rect(area.center-size*.5f,size);
            EditorGUI.DrawRect(image,new Color(.09f,.08f,.13f));
            GUI.DrawTexture(image,atlas.Texture);
            foreach(var s in atlas.切片)
            {
                var r=new Rect(image.x+s.左*scale,image.y+s.上*scale,s.宽*scale,s.高*scale);
                var color=s==cut ? new Color(1,.75f,.25f) : new Color(.53f,.84f,1);
                EditorGUI.DrawRect(new Rect(r.x,r.y,r.width,1),color);
                EditorGUI.DrawRect(new Rect(r.x,r.yMax-1,r.width,1),color);
                EditorGUI.DrawRect(new Rect(r.x,r.y,1,r.height),color);
                EditorGUI.DrawRect(new Rect(r.xMax-1,r.y,1,r.height),color);
                if(s==atlas.切片[0] && atlas.自定义柱脚)
                    EditorGUI.DrawRect(new Rect(r.x+r.width*atlas.柱脚横向-3,r.y+r.height*atlas.柱脚纵向-3,6,6),Color.green);
            }
            var p=EditorGUILayout.Vector2IntField("左上角",new Vector2Int(cut.左,cut.上));
            cut.左=Mathf.Clamp(p.x,0,atlas.图宽-1);
            cut.上=Mathf.Clamp(p.y,0,atlas.图高-1);
            var extent=EditorGUILayout.Vector2IntField("宽高",new Vector2Int(cut.宽,cut.高));
            cut.宽=Mathf.Clamp(extent.x,1,atlas.图宽-cut.左);
            cut.高=Mathf.Clamp(extent.y,1,atlas.图高-cut.上);
            if(active==0)
            {
                bool custom=EditorGUILayout.Toggle("自定义柱脚",atlas.自定义柱脚);
                if(custom && !atlas.自定义柱脚) { atlas.柱脚横向=.5f; atlas.柱脚纵向=.93f; }
                atlas.自定义柱脚=custom;
                if(custom)
                {
                    atlas.柱脚横向=EditorGUILayout.Slider("从左向右",atlas.柱脚横向,0,1);
                    atlas.柱脚纵向=EditorGUILayout.Slider("从上向下",atlas.柱脚纵向,0,1);
                }
                atlas.柱灯增亮=EditorGUILayout.Slider("柱灯增亮",atlas.柱灯增亮,0,1);
            }
        }

        static string Slot(string label,string key)
        {
            var old=string.IsNullOrEmpty(key) ? null : Resources.Load<Texture2D>(EclipseAtlas.Root+key);
            var next=(Texture2D)EditorGUILayout.ObjectField(label,old,typeof(Texture2D),false);
            if(next==old) return key;
            if(!next) return "";
            if(!EclipseAtlas.ValidName(next.name) || AssetDatabase.GetAssetPath(next)!=Folder+next.name+".png")
                throw new InvalidDataException("请选择 "+Folder+" 内的 PNG");
            return next.name;
        }

        void Theme(EclipseAtlas atlas)
        {
            themeOpen=EditorGUILayout.Foldout(themeOpen,"场景组合 · 墙地、灯色和动画",true);
            if(!themeOpen) return;
            var t=atlas.场景??=new EclipseTheme();
            EditorGUILayout.HelpBox("空位沿用原图，石阶默认跟随地砖。左右墙需 3:1，前栏需 2:1，并保持原图透视和透明边。",MessageType.None);
            t.地砖=Slot("地砖",t.地砖);
            t.左墙=Slot("左墙 · 拱门",t.左墙);
            t.右墙=Slot("右墙 · 浮雕",t.右墙);
            t.前栏=Slot("前栏",t.前栏);
            t.石阶=Slot("石阶",t.石阶);
            t.刻砖缝=EditorGUILayout.Toggle("刻砖缝",t.刻砖缝);
            string Tint(string label,string hex,Color fallback)
            {
                EditorGUI.BeginChangeCheck();
                Color c=EditorGUILayout.ColorField(new GUIContent(label),EclipseTheme.Parse(hex,fallback),true,false,false);
                return EditorGUI.EndChangeCheck() ? "#"+ColorUtility.ToHtmlStringRGB(c) : hex;
            }
            t.建筑色=Tint("建筑色",t.建筑色,Color.white);
            t.灯光色=Tint("灯光色",t.灯光色,new Color(.71f,.34f,1));
            t.火焰=Slot("柱灯动画",t.火焰);
            if(string.IsNullOrEmpty(t.火焰)) return;
            if(t.帧数==0)
            {
                t.列数=t.行数=2; t.帧数=4; t.每秒帧数=8;
                t.火焰尺寸=88; t.高度偏移=-14; t.光晕=.36f;
            }
            var size=EditorGUILayout.Vector2IntField("列数和行数",new Vector2Int(t.列数,t.行数));
            t.列数=Mathf.Clamp(size.x,1,32);
            t.行数=Mathf.Clamp(size.y,1,32);
            t.帧数=EditorGUILayout.IntSlider("播放帧数",t.帧数,1,t.列数*t.行数);
            t.每秒帧数=EditorGUILayout.Slider("每秒帧数",t.每秒帧数,1,60);
            t.火焰尺寸=EditorGUILayout.Slider("火焰尺寸",t.火焰尺寸,8,200);
            t.高度偏移=EditorGUILayout.Slider("高度偏移",t.高度偏移,-100,100);
            t.光晕=EditorGUILayout.Slider("光晕",t.光晕,0,1);
        }

        static void Thumbnails(EclipseAtlas atlas)
        {
            using var row=new EditorGUILayout.HorizontalScope();
            foreach(var cut in atlas.切片)
            {
                using var cell=new EditorGUILayout.VerticalScope();
                Rect box=GUILayoutUtility.GetRect(64,76,GUILayout.ExpandWidth(true));
                EditorGUI.DrawRect(box,new Color(.105f,.09f,.15f));
                float k=Mathf.Min((box.width-6)/cut.宽,(box.height-6)/cut.高);
                var size=new Vector2(cut.宽,cut.高)*k;
                GUI.DrawTextureWithTexCoords(new Rect(box.center-size*.5f,size),atlas.Texture,cut.UV(atlas.图宽,atlas.图高));
                GUILayout.Label(cut.用途+" "+cut.宽+"×"+cut.高,EditorStyles.centeredGreyMiniLabel);
            }
        }

        internal bool Draw(EclipseLayout layout)
        {
            bool wasOpen=expanded;
            expanded=EditorGUILayout.Foldout(expanded,"装饰图集 · 预览和批量切片",true);
            if(!expanded) return false;
            try
            {
                if(!wasOpen || names==null)
                {
                    Refresh();
                    cutting=false;
                    error="";
                    Select(layout.DecorationId);
                }
                GUILayout.Label("草稿使用  "+(layout.DecorationId=="" ? "原版素材" : layout.DecorationId),EditorStyles.miniLabel);
                bool create=GUILayout.Toggle(cutting,"制作新图集",EditorStyles.miniButton);
                if(create!=cutting)
                {
                    cutting=create; error=""; preview=null;
                    if(!cutting) Select(layout.DecorationId);
                }
                if(cutting)
                {
                    EditorGUILayout.HelpBox("从 Assets/Resources/EclipseRoom 选择 PNG。按从左到右、从上到下排列柱灯、地毯、挂旗、碎石。",MessageType.None);
                    EditorGUI.BeginChangeCheck();
                    source=(Texture2D)EditorGUILayout.ObjectField("图像",source,typeof(Texture2D),false);
                    grid=EditorGUILayout.Popup("排列",grid,new[]{"2 列 × 2 行","4 列 × 1 行","1 列 × 4 行"});
                    padding=EditorGUILayout.IntSlider("透明留边",padding,0,32);
                    if(EditorGUI.EndChangeCheck()) { preview=null; error=""; }
                    if(GUILayout.Button("按透明度切片"))
                    {
                        preview=null;
                        preview=Slice(source,grid==0 ? 2 : grid==1 ? 4 : 1,padding);
                        title=source.name+"-切片";
                        error="";
                    }
                    if(preview!=null)
                    {
                        Adjust(preview);
                        Thumbnails(preview);
                        Theme(preview);
                        title=EditorGUILayout.TextField("新图集名称",title);
                        if(GUILayout.Button("创建新配置并预览"))
                        {
                            Save(preview,title);
                            Refresh();
                            cutting=false;
                            Select(title);
                            error="";
                        }
                    }
                }
                else
                {
                    int current=choice=="" ? 0 : Array.IndexOf(names,choice);
                    int index=EditorGUILayout.Popup("候选图集",current,names);
                    if(index>=0 && index!=current)
                    {
                        error="";
                        Select(index==0 ? "" : names[index]);
                    }
                    if(preview!=null)
                    {
                        Thumbnails(preview);
                        var t=preview.场景;
                        if(t!=null && !string.IsNullOrEmpty(t.火焰))
                            EditorGUILayout.LabelField($"地砖  {t.地砖}    ·    柱灯  {t.火焰}    ·    {t.帧数} 帧 / 每秒 {t.每秒帧数} 帧");
                        if(GUILayout.Button("复制切片并微调"))
                        {
                            source=preview.Texture;
                            title=choice+"-副本";
                            cutting=true;
                            active=0;
                        }
                    }
                    if(layout.set!=EclipseLayout.Set.Default)
                        EditorGUILayout.HelpBox("当前拆件组占用柱位。石阶灯仍使用装饰图集。",MessageType.None);
                    using(new EditorGUI.DisabledScope(choice!="" && preview==null))
                    if(GUILayout.Button("应用到当前草稿"))
                    {
                        layout.jade=choice=="Jade";
                        layout.atlas=layout.jade ? "" : choice;
                        error="";
                        return true;
                    }
                }
            }
            catch(Exception ex) when(!(ex is ExitGUIException)) { error=ex.Message; }
            if(error!="") EditorGUILayout.HelpBox(error,MessageType.Error);
            return false;
        }
    }
}
