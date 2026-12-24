using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Media;
namespace RogueLike25D.Editor
{
    public static class PlayerActionVideo
    {
        public static void Encode()
        {
            try
            {
                var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-player-action-frames");
                if(index<0||index+1>=args.Length)throw new Exception("Missing player action frames.");
                string folder=args[index+1],output=Path.Combine(Path.GetDirectoryName(folder),"player-skills-preview.mp4");
                var video=new VideoTrackAttributes{width=1440,height=900,frameRate=new MediaRational(12,1),includeAlpha=false};
                var decoded=new Texture2D(1440,900,TextureFormat.RGBA32,false);var frame=new Texture2D(1440,900,TextureFormat.RGBA32,false);
                using(var encoder=new MediaEncoder(output,video))
                {
                    for(int i=0;i<120;i++)
                    {
                        if(!decoded.LoadImage(File.ReadAllBytes(Path.Combine(folder,"frame-"+i.ToString("D3")+".png"))))throw new Exception("Invalid player action frame.");
                        frame.SetPixels32(decoded.GetPixels32());frame.Apply(false);
                        if(!encoder.AddFrame(frame))throw new Exception("Encoder rejected player frame "+i);
                    }
                }
                UnityEngine.Object.DestroyImmediate(decoded);UnityEngine.Object.DestroyImmediate(frame);
                if(!File.Exists(output)||new FileInfo(output).Length<1024)throw new Exception("Empty player animation preview.");
                Debug.Log("[PlayerActions] Preview saved "+output);EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
