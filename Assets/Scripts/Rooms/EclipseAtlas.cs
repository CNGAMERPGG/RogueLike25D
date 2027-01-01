using System;
using System.IO;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    [Serializable]
    public sealed class EclipseAtlas
    {
        [Serializable]
        public sealed class Slice
        {
            public string 用途;
            public int 左,上,宽,高;
            public Rect UV(int w,int h) => new Rect((float)左/w,1-(float)(上+高)/h,(float)宽/w,(float)高/h);
        }

        public int 版本,图宽,图高;
        public string 图像;
        public Slice[] 切片;
        public bool 自定义柱脚;
        public float 柱脚横向,柱脚纵向,柱灯增亮;
        public EclipseTheme 场景;
        [NonSerialized] public Texture2D Texture;
        public const string Root="EclipseRoom/";
        public const string Prefix="Atlas-";
        public static string Role(int index) => index switch {0=>"柱灯",1=>"地毯",2=>"挂旗",3=>"碎石",_=>throw new ArgumentOutOfRangeException()};
        public static bool ValidName(string name)
        {
            if(string.IsNullOrWhiteSpace(name) || name.Length>80) return false;
            foreach(char c in name) if(!char.IsLetterOrDigit(c) && c!='-' && c!='_') return false;
            return true;
        }

        public static EclipseAtlas Load(string name,int count)
        {
            if(!ValidName(name)) throw new InvalidDataException("图集名称只能使用文字、数字、短横线和下划线");
            var data=Resources.Load<TextAsset>(Root+Prefix+name);
            if(!data) throw new InvalidDataException("缺少图集配置 "+name);
            EclipseAtlas atlas;
            try { atlas=JsonUtility.FromJson<EclipseAtlas>(data.text); }
            catch(ArgumentException) { throw new InvalidDataException("图集 JSON 无效 "+name); }
            if(atlas==null) throw new InvalidDataException("空图集 "+name);
            atlas.Validate(count);
            return atlas;
        }

        public void Validate(int count)
        {
            场景?.Resolve();
            if(版本!=1 || !ValidName(图像) || 图宽<=0 || 图高<=0 || 切片==null || 切片.Length!=count)
                throw new InvalidDataException($"图集格式无效，需要版本 1 和 {count} 个切片");
            Texture=Resources.Load<Texture2D>(Root+图像);
            if(!Texture) throw new InvalidDataException("缺少图集纹理 "+图像);
            bool Unit(float v)=>v>=0 && v<=1;
            if(!Unit(柱灯增亮) || (自定义柱脚 && (!Unit(柱脚横向) || !Unit(柱脚纵向))))
                throw new InvalidDataException("柱脚坐标及增亮应在 0 至 1 之间");
            for(int i=0;i<count;i++)
            {
                var s=切片[i];
                if(s==null || string.IsNullOrWhiteSpace(s.用途) || (count==4 && s.用途!=Role(i)))
                    throw new InvalidDataException("切片用途错误，序号 "+(i+1));
                if(s.左<0 || s.上<0 || s.宽<=0 || s.高<=0 || s.宽>图宽-s.左 || s.高>图高-s.上)
                    throw new InvalidDataException(s.用途+" 切片越界或为空");
            }
            // Import scaling is fine if it preserves proportions.
            if(Math.Abs((double)Texture.width*图高/图宽-Texture.height)>1)
                throw new InvalidDataException("图集长宽比与纹理不符 "+图像);
        }
    }
}
