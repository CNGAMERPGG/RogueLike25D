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
            texture.maxTextureSize = 2048;
            texture.mipmapEnabled = true;
            texture.filterMode = UnityEngine.FilterMode.Trilinear;
            texture.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        }
    }
}
