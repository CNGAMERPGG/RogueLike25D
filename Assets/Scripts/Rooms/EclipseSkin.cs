using System.IO;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    internal sealed class EclipseSkin
    {
        readonly EclipseAtlas decorations,props;
        public readonly EclipseTheme Theme;
        public EclipseSkin(EclipseLayout layout)
        {
            string id=layout.DecorationId;
            if(!string.IsNullOrEmpty(id)) decorations=EclipseAtlas.Load(id,4);
            Theme=decorations?.场景;
            if(Theme==null)
            {
                Theme=new EclipseTheme();
                Theme.Resolve();
            }
            if(layout.set!=EclipseLayout.Set.Default)
                props=EclipseAtlas.Load(layout.set>=EclipseLayout.Set.Doors ? "Architecture" : "Chambers",16);
        }

        public static bool Available(EclipseLayout l,out string error)
        {
            try
            {
                _=new EclipseSkin(l);
                if(l.Custom && l.plan.标记!=null)
                {
                    var points=l.plan.标记;
                    if(System.Array.Exists(points,m=>m.类型=="门")) EclipseAtlas.Load("Architecture",16);
                    if(System.Array.Exists(points,m=>m.类型=="开关" || m.类型=="事件")) EclipseAtlas.Load("Chambers",16);
                    if(System.Array.Exists(points,m=>m.类型=="追兵") && !Resources.Load<Texture2D>("Moonwell/melee"))
                        throw new InvalidDataException("缺少追兵图像 Moonwell/melee");
                }
                error=null;
                return true;
            }
            catch(InvalidDataException e) { error=e.Message; return false; }
        }

        public void Bind(MeshRenderer renderer,string original,int slot,int prop=-1)
        {
            var m=renderer.sharedMaterial;
            m.SetVector("_AtlasAdjust",Vector4.zero);
            var atlas=prop>=0 ? props : decorations;
            if(atlas==null)
            {
                m.mainTexture=Resources.Load<Texture>(EclipseAtlas.Root+original);
                m.mainTextureScale=Vector2.one;
                m.mainTextureOffset=Vector2.zero;
                renderer.transform.localScale=Vector3.one;
                return;
            }
            m.mainTexture=atlas.Texture;
            var slice=atlas.切片[prop>=0 ? prop%16 : slot];
            var cut=slice.UV(atlas.图宽,atlas.图高);
            // Invert the source inset used by the original runner, pennant and rubble meshes.
            Rect uv=slot switch {
                1=>Rect.MinMaxRect(.092f,.02f,.908f,.986f),
                2=>Rect.MinMaxRect(.14f,.05f,.86f,.96f),
                3=>Rect.MinMaxRect(.05f,.23f,.95f,.81f),
                _=>new Rect(0,0,1,1)
            };
            Vector2 scale=new(cut.width/uv.width,cut.height/uv.height);
            m.mainTextureScale=scale;
            m.mainTextureOffset=cut.min-Vector2.Scale(uv.min,scale);
            if(slot==0)
            {
                // The pillar and the shorter stair beacon have different local pivots.
                Bounds bounds=renderer.GetComponent<MeshFilter>().sharedMesh.bounds;
                Vector4 adjustment=new(0,0,atlas.柱灯增亮,0);
                if(atlas.自定义柱脚)
                {
                    adjustment.x=-bounds.min.x-bounds.size.x*atlas.柱脚横向;
                    adjustment.y=-bounds.max.y+bounds.size.y*atlas.柱脚纵向;
                }
                m.SetVector("_AtlasAdjust",adjustment);
                float h=Mathf.Min(178,172f*slice.高/slice.宽);
                renderer.transform.localScale=new Vector3(h*slice.宽/slice.高/174,h/178,1);
            }
        }
    }
}
