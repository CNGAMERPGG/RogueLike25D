using UnityEngine;

namespace RogueLike25D.Rooms
{
    // Rectangles use source pixels measured from top left. Styles never edit world geometry.
    internal static class EclipseSkin
    {
        static readonly RectInt[] Jade={
            new(158,39,308,549),new(796,34,290,546),new(116,672,394,554),new(649,815,571,233)
        };
        static readonly RectInt[] Props={
            new(27,34,255,261),new(350,63,246,215),new(671,31,221,247),new(989,35,216,244),
            new(63,330,190,287),new(372,329,192,288),new(698,331,172,278),new(986,368,225,245),
            new(23,639,271,298),new(355,634,229,303),new(652,634,264,302),new(978,637,255,299),
            new(35,984,241,241),new(395,957,156,277),new(669,973,236,257),new(1026,955,183,284),
            new(46,0,231,363),new(360,0,231,363),new(672,0,231,363),new(979,2,241,355),
            new(24,370,270,283),new(338,369,269,284),new(651,370,269,283),new(965,370,269,283),
            new(21,687,274,220),new(332,685,277,223),new(645,687,276,219),new(958,685,280,222),
            new(18,952,278,260),new(334,951,274,264),new(647,948,274,266),new(961,952,282,262)
        };
        const string Root="EclipseRoom/";
        public static bool Available(EclipseLayout l,out string error)
        {
            if(l.jade && !Resources.Load<Texture>(Root+"Jade")) error="缺少手绘包 Jade";
            else if(l.set>=EclipseLayout.Set.Doors && !Resources.Load<Texture>(Root+"Architecture")) error="缺少建筑拆件 Architecture";
            else if(l.set>EclipseLayout.Set.Default && l.set<EclipseLayout.Set.Doors && !Resources.Load<Texture>(Root+"Chambers")) error="缺少房间拆件 Chambers";
            else { error=null; return true; }
            return false;
        }
        public static void Bind(MeshRenderer renderer,string original,int slot,bool jade,int prop=-1)
        {
            var m=renderer.sharedMaterial;
            var tex=Resources.Load<Texture>(Root+(prop>=16 ? "Architecture" : prop>=0 ? "Chambers" : jade ? "Jade" : original));
            m.mainTexture=tex;
            if(prop<0 && !jade)
            {
                m.mainTextureScale=Vector2.one;
                m.mainTextureOffset=Vector2.zero;
                renderer.transform.localScale=Vector3.one;
                return;
            }
            RectInt cut=prop>=0 ? Props[prop] : Jade[slot];
            // Invert the source inset used by the original runner, pennant and rubble meshes.
            Rect uv=slot switch {
                1=>Rect.MinMaxRect(.092f,.02f,.908f,.986f),
                2=>Rect.MinMaxRect(.14f,.05f,.86f,.96f),
                3=>Rect.MinMaxRect(.05f,.23f,.95f,.81f),
                _=>new Rect(0,0,1,1)
            };
            Vector2 scale=new(cut.width/(1254f*uv.width),cut.height/(1254f*uv.height));
            m.mainTextureScale=scale;
            m.mainTextureOffset=new Vector2(cut.x/1254f,1-cut.yMax/1254f)-Vector2.Scale(uv.min,scale);
            if(slot==0)
            {
                float h=Mathf.Min(178,172f*cut.height/cut.width);
                renderer.transform.localScale=new Vector3(h*cut.width/cut.height/174,h/178,1);
            }
        }
    }
}
