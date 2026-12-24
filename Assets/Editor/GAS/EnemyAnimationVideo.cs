using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Media;
namespace RogueLike25D.Editor
{
    public static class EnemyAnimationVideo
    {
        public static void Encode()
        {
            try
            {
                var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-enemy-animation-frames");
                if(index<0||index+1>=args.Length)throw new Exception("Missing preview frame directory.");
                string folder=args[index+1],output=Path.Combine(Path.GetDirectoryName(folder),"enemy-animation-preview.mp4");
                var video=new VideoTrackAttributes{width=1440,height=900,frameRate=new MediaRational(12,1),includeAlpha=false};
                var texture=new Texture2D(1440,900,TextureFormat.RGBA32,false);
                var frame=new Texture2D(1440,900,TextureFormat.RGBA32,false);
                using(var encoder=new MediaEncoder(output,video))
                {
                    for(int i=0;i<48;i++)
                    {
                        if(!texture.LoadImage(File.ReadAllBytes(Path.Combine(folder,"frame-"+i.ToString("D3")+".png"))))throw new Exception("Invalid preview frame.");
                        frame.SetPixels32(texture.GetPixels32());frame.Apply(false);
                        if(!encoder.AddFrame(frame))throw new Exception("Video encoder rejected frame "+i);
                    }
                }
                UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(frame);
                if(!File.Exists(output)||new FileInfo(output).Length<1024)throw new Exception("Video encoder produced an empty file.");
                Debug.Log("[EnemyAnimation] Video saved "+output);EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
