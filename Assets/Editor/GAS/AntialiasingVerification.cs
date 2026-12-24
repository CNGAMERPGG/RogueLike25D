using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using RogueLike25D.GAS;
namespace RogueLike25D.Editor
{
    public static class AntialiasingVerification
    {
        public static void Verify(Action<bool,string> check)
        {
            var camera=Camera.main;var data=camera.GetUniversalAdditionalCameraData();var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            check(data.renderPostProcessing&&data.antialiasing==AntialiasingMode.SubpixelMorphologicalAntiAliasing&&data.antialiasingQuality==AntialiasingQuality.High,"camera uses high-quality spatial antialiasing");
            check(pipeline&&Mathf.Abs(pipeline.renderScale-1.25f)<.001f&&pipeline.msaaSampleCount==4,"PC renders at 125 percent with four MSAA samples");
            bool post=data.renderPostProcessing,msaa=camera.allowMSAA;float scale=pipeline.renderScale;
            InkUI.Canvas(null,"Antialiasing pixel fixture",500,out var root);root.GetComponent<CanvasScaler>().uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
            var backdrop=InkUI.Rect(root,"Black fixture",Vector2.zero,Vector2.zero);backdrop.anchorMin=Vector2.zero;backdrop.anchorMax=Vector2.one;var background=backdrop.gameObject.AddComponent<Image>();background.color=Color.black;background.raycastTarget=false;
            var diamond=InkUI.Shape(root,"Pixel diamond",new Vector2(-170,20),new Vector2(120,120),Color.white,InkGraphic.Form.Diamond);
            var circle=InkUI.Shape(root,"Pixel circle",new Vector2(0,20),new Vector2(120,120),Color.white,InkGraphic.Form.Circle);
            var ring=InkUI.Shape(root,"Pixel ring",new Vector2(170,20),new Vector2(120,120),Color.white,InkGraphic.Form.Ring);ring.thickness=5;
            var labelRect=InkUI.Rect(root,"Glyph density fixture",new Vector2(0,-110),new Vector2(590,80));var font=InkUI.Font();
            var old=labelRect.gameObject.AddComponent<Text>();old.font=font;old.fontSize=26;old.color=InkUI.Cream;old.alignment=TextAnchor.MiddleCenter;old.text="升级 · Lv.13   攻击力 28 → 36";
            try
            {
                data.renderPostProcessing=false;camera.allowMSAA=false;pipeline.renderScale=1;
                diamond.smoothEdges=circle.smoothEdges=ring.smoothEdges=false;diamond.SetAllDirty();circle.SetAllDirty();ring.SetAllDirty();
                var before=Capture("edges-before.png");
                UnityEngine.Object.DestroyImmediate(old);var high=labelRect.gameObject.AddComponent<InkText>();high.font=font;high.fontSize=26;high.color=InkUI.Cream;high.alignment=TextAnchor.MiddleCenter;high.text="升级 · Lv.13   攻击力 28 → 36";
                diamond.smoothEdges=circle.smoothEdges=ring.smoothEdges=true;diamond.SetAllDirty();circle.SetAllDirty();ring.SetAllDirty();
                var after=Capture("edges-after.png");
                var point=RectTransformUtility.WorldToScreenPoint(camera,diamond.transform.position);int x=Mathf.RoundToInt(point.x),y=Mathf.RoundToInt(point.y);
                int hard=Coverage(before,x,y),smooth=Coverage(after,x,y);
                check(smooth>hard+40,"native edge mesh creates subpixel coverage: "+hard+" -> "+smooth+" edge pixels");
                check(after.GetPixel(x,y).r>.95f&&after.GetPixel(x+70,y).r<.05f,"edge antialiasing preserves opaque centres and clear outer background");
                var hole=RectTransformUtility.WorldToScreenPoint(camera,ring.transform.position);check(after.GetPixel(Mathf.RoundToInt(hole.x),Mathf.RoundToInt(hole.y)).r<.05f,"smoothed ring retains its transparent centre");
                check(font.GetCharacterInfo('升',out _,52)&&font.material.mainTexture.filterMode==FilterMode.Bilinear,"Chinese glyph is rasterized at twice output size with linear filtering");
                UnityEngine.Object.DestroyImmediate(before);UnityEngine.Object.DestroyImmediate(after);
            }
            finally{data.renderPostProcessing=post;camera.allowMSAA=msaa;pipeline.renderScale=scale;UnityEngine.Object.DestroyImmediate(root.gameObject);UnityEngine.Object.DestroyImmediate(font);}
        }
        private static int Coverage(Texture2D texture,int cx,int cy)
        {
            int count=0;for(int y=Mathf.Max(0,cy-70);y<Mathf.Min(texture.height,cy+70);y++)for(int x=Mathf.Max(0,cx-70);x<Mathf.Min(texture.width,cx+70);x++){float value=texture.GetPixel(x,y).r;if(value>.03f&&value<.97f)count++;}return count;
        }
        private static Texture2D Capture(string name)
        {
            int w=Mathf.Max(640,Screen.width),h=Mathf.Max(480,Screen.height);var rt=new RenderTexture(w,h,24);var output=new Texture2D(w,h,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try{rt.Create();Canvas.ForceUpdateCanvases();RenderPipeline.SubmitRenderRequest(Camera.main,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;output.ReadPixels(new Rect(0,0,w,h),0,0);output.Apply();Directory.CreateDirectory("Verification/Antialiasing");File.WriteAllBytes("Verification/Antialiasing/"+name,output.EncodeToPNG());return output;}
            finally{RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);}
        }
    }
}
