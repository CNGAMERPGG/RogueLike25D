using System;
using System.IO;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    // Additional art slots. Empty values inherit the sanctuary's original layers.
    [Serializable]
    public sealed class EclipseTheme
    {
        public string 地砖,左墙,右墙,前栏,石阶,建筑色,灯光色,火焰;
        public bool 刻砖缝;
        public int 列数,行数,帧数;
        public float 每秒帧数,火焰尺寸,高度偏移,光晕;
        [NonSerialized] public Texture2D Flame;
        [NonSerialized] public Color Stone,Light;

        public static Color Parse(string html,Color fallback)
        {
            if(string.IsNullOrEmpty(html)) return fallback;
            if(html.Length!=7 || html[0]!='#' || !ColorUtility.TryParseHtmlString(html,out var result))
                throw new InvalidDataException("颜色请使用 #RRGGBB");
            return result;
        }

        static Texture2D Texture(string id,string fallback)
        {
            var name=string.IsNullOrEmpty(id) ? fallback : id;
            if(!EclipseAtlas.ValidName(name)) throw new InvalidDataException("无效纹理名称 "+name);
            var texture=Resources.Load<Texture2D>(EclipseAtlas.Root+name);
            if(!texture) throw new InvalidDataException("缺少主题纹理 "+name);
            return texture;
        }

        public Texture2D Surface(int slot)
        {
            switch(slot)
            {
                case 0: return Texture(地砖,"floor");
                case 1: return Texture(左墙,"gate");
                case 2: return Texture(右墙,"moon");
                case 3: case 4: return Texture(前栏,"rail");
                case 5: return Texture(string.IsNullOrEmpty(石阶) ? 地砖 : 石阶,"floor");
                default: throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }

        public void Resolve()
        {
            Stone=Parse(建筑色,Color.white);
            Light=Parse(灯光色,new Color(.71f,.34f,1));
            if(!string.IsNullOrEmpty(地砖)) Surface(0);
            if(!string.IsNullOrEmpty(石阶)) Surface(5);
            for(int i=1;i<=3;i++)
            {
                string id=i==1 ? 左墙 : i==2 ? 右墙 : 前栏;
                if(string.IsNullOrEmpty(id)) continue;
                var tex=Surface(i);
                float ratio=i==3 ? 2 : 3;
                if(Mathf.Abs((float)tex.width/tex.height-ratio)>.02f)
                    throw new InvalidDataException(id+" 需要沿用原有透视和透明边，宽高比 "+ratio+" 比 1");
            }
            Flame=null;
            if(string.IsNullOrEmpty(火焰)) return;
            Flame=Texture(火焰,null);
            if(列数<1 || 行数<1 || 列数>32 || 行数>32 || 帧数<1 || 帧数>列数*行数 ||
                Flame.width<列数 || Flame.height<行数 || !(每秒帧数>=1 && 每秒帧数<=60) ||
                !(火焰尺寸>=8 && 火焰尺寸<=200) || !(Mathf.Abs(高度偏移)<=100) || !(光晕>=0 && 光晕<=1))
                throw new InvalidDataException("请检查火焰的行列、帧数、速度、尺寸、偏移与光晕");
        }

        public Rect Frame(int index)
        {
            int frame=index%帧数;
            return new Rect((frame%列数)/(float)列数,1-(frame/列数+1)/(float)行数,1f/列数,1f/行数);
        }

        internal void BindSurface(MeshRenderer layer,int slot,float brightness=1)
        {
            var material=layer.sharedMaterial;
            material.mainTexture=Surface(slot);
            var tint=Stone*brightness;
            tint.a=1;
            material.color=tint;
            material.SetFloat("_Mortar",刻砖缝 && (slot==0 || slot==5) ? 1 : 0);
        }
    }
}
