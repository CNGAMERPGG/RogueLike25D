using UnityEngine;
using UnityEngine.UI;
namespace RogueLike25D.GAS
{
    // Rasterize glyphs at twice the final pixel density, keeping the original layout.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class InkText : Text
    {
        public const float SampleScale=2;
        private readonly UIVertex[] quad=new UIVertex[4];
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();if(!font)return;
            m_DisableFontTextureRebuiltCallback=true;
            try
            {
                var settings=GetGenerationSettings(rectTransform.rect.size);settings.scaleFactor*=SampleScale;
                cachedTextGenerator.PopulateWithErrors(text,settings,gameObject);
                if(font.material&&font.material.mainTexture)font.material.mainTexture.filterMode=FilterMode.Bilinear;
                var vertices=cachedTextGenerator.verts;float unit=1/(pixelsPerUnit*SampleScale);
                for(int i=0;i<vertices.Count;i++)
                {
                    int n=i&3;quad[n]=vertices[i];quad[n].position*=unit;
                    if(n==3)mesh.AddUIVertexQuad(quad);
                }
            }
            finally{m_DisableFontTextureRebuiltCallback=false;}
        }
    }
}
