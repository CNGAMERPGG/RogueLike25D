using UnityEditor;
using UnityEngine;

namespace RogueLike25D.Editor
{
    internal sealed class SwordDojoImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/SwordDojo/", System.StringComparison.Ordinal)) return;
            var asset = (TextureImporter)assetImporter;
            asset.textureType = TextureImporterType.Default;
            asset.textureCompression = TextureImporterCompression.Uncompressed;
            asset.maxTextureSize = 2048;
            asset.npotScale = TextureImporterNPOTScale.None;
            asset.alphaIsTransparency = false;
            asset.mipmapEnabled = false;
            asset.isReadable = false;
            asset.wrapMode = TextureWrapMode.Clamp;
            asset.filterMode = FilterMode.Point;
        }
    }
}
