using UnityEngine;using UnityEngine.UI;
namespace RogueLike25D.GAS
{
    [RequireComponent(typeof(CanvasRenderer))]public sealed class GunnerIconGraphic:MaskableGraphic
    {
        public int kind;private Sprite icon;public override Texture mainTexture=>icon?icon.texture:base.mainTexture;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(icon){var r=rectTransform.rect;float aspect=icon.rect.width/icon.rect.height;Vector2 size=new Vector2(r.width,Mathf.Min(r.height,r.width/aspect));size.x=Mathf.Min(r.width,size.y*aspect);Vector2 c=r.center;var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(icon);vh.AddVert(new Vector3(c.x-size.x/2,c.y-size.y/2),Color.white,new Vector2(uv.x,uv.y));vh.AddVert(new Vector3(c.x-size.x/2,c.y+size.y/2),Color.white,new Vector2(uv.x,uv.w));vh.AddVert(new Vector3(c.x+size.x/2,c.y+size.y/2),Color.white,new Vector2(uv.z,uv.w));vh.AddVert(new Vector3(c.x+size.x/2,c.y-size.y/2),Color.white,new Vector2(uv.z,uv.y));vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);return;}if(kind==2){Box(vh,.28f,.2f,.72f,.8f,InkUI.Rust);Box(vh,.22f,.27f,.78f,.34f,InkUI.Charcoal);Box(vh,.22f,.65f,.78f,.73f,InkUI.Charcoal);Box(vh,.48f,.8f,.54f,.95f,InkUI.Gold);}
            else if(kind==3){Box(vh,.18f,.3f,.82f,.44f,InkUI.Cream);Box(vh,.35f,.4f,.52f,.68f,InkUI.Gold);Box(vh,.48f,.61f,.88f,.73f,InkUI.Rust);Box(vh,.15f,.2f,.3f,.4f,InkUI.Gold);Box(vh,.65f,.2f,.8f,.4f,InkUI.Gold);}
            else{Box(vh,.12f,.45f,.9f,.57f,InkUI.Cream);Box(vh,.13f,.29f,.28f,.52f,InkUI.Rust);Box(vh,.43f,.34f,.52f,.51f,InkUI.Gold);if(kind==0){Box(vh,.54f,.24f,.72f,.46f,InkUI.Gold);Box(vh,.47f,.59f,.72f,.64f,InkUI.Rust);}else{Box(vh,.35f,.6f,.94f,.66f,InkUI.Cream);Box(vh,.3f,.48f,.5f,.6f,InkUI.Rust);}}
        }
        private void Box(VertexHelper vh,float x0,float y0,float x1,float y1,Color col){var r=rectTransform.rect;int n=vh.currentVertCount;vh.AddVert(new Vector3(Mathf.Lerp(r.xMin,r.xMax,x0),Mathf.Lerp(r.yMin,r.yMax,y0)),col,Vector2.zero);vh.AddVert(new Vector3(Mathf.Lerp(r.xMin,r.xMax,x0),Mathf.Lerp(r.yMin,r.yMax,y1)),col,Vector2.zero);vh.AddVert(new Vector3(Mathf.Lerp(r.xMin,r.xMax,x1),Mathf.Lerp(r.yMin,r.yMax,y1)),col,Vector2.zero);vh.AddVert(new Vector3(Mathf.Lerp(r.xMin,r.xMax,x1),Mathf.Lerp(r.yMin,r.yMax,y0)),col,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
        public static void Replace(Image image,bool gun,int kind)
        {
            var child=image.transform.Find("Gunner symbol");if(!child){var rect=InkUI.Rect(image.transform,"Gunner symbol",Vector2.zero,image.rectTransform.sizeDelta);var g=rect.gameObject.AddComponent<GunnerIconGraphic>();g.raycastTarget=false;child=rect;}
            image.enabled=!gun;child.gameObject.SetActive(gun);var symbol=child.GetComponent<GunnerIconGraphic>();symbol.kind=kind;var art=Resources.Load<GunnerArtLibrary>("Characters/Gunner/MG/ArtLibrary");symbol.icon=art&&art.icons!=null&&kind>=0&&kind<art.icons.Length?art.icons[kind]:null;symbol.SetAllDirty();
        }
    }
}
