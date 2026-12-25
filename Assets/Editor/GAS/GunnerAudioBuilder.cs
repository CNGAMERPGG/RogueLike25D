using UnityEditor;using UnityEngine;
namespace RogueLike25D.Editor
{
    public static class GunnerAudioBuilder
    {
        public static void Build()
        {
            foreach(var name in new[]{"machine-gun","shotgun"}){var path="Assets/Resources/Audio/Combat/"+name+".wav";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(AudioImporter)AssetImporter.GetAtPath(path);importer.forceToMono=true;importer.loadInBackground=false;var sample=importer.defaultSampleSettings;sample.preloadAudioData=true;sample.loadType=AudioClipLoadType.DecompressOnLoad;sample.compressionFormat=AudioCompressionFormat.PCM;sample.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;importer.defaultSampleSettings=sample;importer.SaveAndReimport();}
        }
    }
}
