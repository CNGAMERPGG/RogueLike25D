using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace RogueLike25D.GAS
{
    public static class RenderQuality
    {
        public static void Configure(Camera camera)
        {
            if(!camera)return;
            camera.allowMSAA=true;camera.allowDynamicResolution=false;
            var data=camera.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;
            data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality=AntialiasingQuality.High;
        }
    }
}
