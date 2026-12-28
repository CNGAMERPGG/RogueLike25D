using UnityEditor;

namespace RogueLike25D.Editor
{
    public sealed class MoonwellImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Moonwell/")) return;
            var texture = (TextureImporter)assetImporter;
            texture.textureType = TextureImporterType.Default;
            texture.npotScale = TextureImporterNPOTScale.None;
            texture.alphaIsTransparency = true;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            // Full-height directional combo sheets can exceed 2048. Keep exact pixel pivots.
            texture.maxTextureSize = assetPath.StartsWith("Assets/Resources/Moonwell/Combo") ? 4096 : 2048;
            texture.mipmapEnabled = true;
            texture.filterMode = UnityEngine.FilterMode.Trilinear;
            texture.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        }
    }
}
