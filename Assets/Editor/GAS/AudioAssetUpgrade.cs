using System;
using UnityEditor;
using UnityEngine;
namespace RogueLike25D.Editor
{
    public static class AudioAssetUpgrade
    {
        public static void Apply()
        {
            foreach(string guid in AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Resources/Audio"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);var importer=(AudioImporter)AssetImporter.GetAtPath(path);bool music=path.EndsWith("ForestBgm.wav");
                importer.forceToMono=!music;importer.loadInBackground=false;var serialized=new SerializedObject(importer);var normalize=serialized.FindProperty("m_Normalize");if(normalize==null)throw new Exception("Audio normalization setting missing.");normalize.boolValue=false;serialized.ApplyModifiedPropertiesWithoutUndo();
                var settings=importer.defaultSampleSettings;settings.preloadAudioData=!music;settings.loadType=music?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat=music?AudioCompressionFormat.Vorbis:AudioCompressionFormat.PCM;settings.quality=.7f;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
                importer.defaultSampleSettings=settings;importer.SaveAndReimport();
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);if(!clip||clip.length<=.1f||clip.length>61)throw new Exception("Invalid game audio asset: "+path);
            }
            AssetDatabase.SaveAssets();Debug.Log("[AUDIO] Eight PCM combat cues and streamed original forest BGM imported.");
        }
    }
}