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
        private bool atlasChanged;
        protected override void OnEnable(){base.OnEnable();Font.textureRebuilt+=AtlasRebuilt;atlasChanged=true;}
        protected override void OnDisable(){Font.textureRebuilt-=AtlasRebuilt;base.OnDisable();}
        private void AtlasRebuilt(Font rebuilt){if(rebuilt==font)atlasChanged=true;}
        private void LateUpdate()
        {
            // Text's immediate callback is suppressed while a mesh is being populated.
            // Defer a second refresh so oversampled glyph UVs survive atlas repacking.
            if(!atlasChanged)return;atlasChanged=false;cachedTextGenerator.Invalidate();SetAllDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();if(!font)return;
            m_DisableFontTextureRebuiltCallback=true;
            try
            {
                var settings=GetGenerationSettings(rectTransform.rect.size);settings.scaleFactor*=SampleScale;
                cachedTextGenerator.PopulateWithErrors(text,settings,gameObject);
                // Atlas callbacks may populate another Text using the shared VertexHelper.
                // Clear after generation, matching UGUI Text, before adding our own glyphs.
                mesh.Clear();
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
