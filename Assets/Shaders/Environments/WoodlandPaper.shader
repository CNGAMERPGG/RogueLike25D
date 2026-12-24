Shader "RogueLike25D/WoodlandPaper"
{
 Properties { [MainTexture] _BaseMap("Artwork",2D)="white"{} _Fade("Canopy opacity",Range(0,1))=1 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   Tags {"LightMode"="SRPDefaultUnlit"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;half _Fade;
   CBUFFER_END
   struct A {float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
   struct V {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
   V Vert(A input){V output;output.positionCS=TransformObjectToHClip(input.positionOS.xyz);output.uv=input.uv;return output;}
   half4 Frag(V input):SV_Target{half4 color=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv);half coverage=saturate((color.a-0.5)/max(fwidth(color.a),0.0039)+0.5);clip(coverage-0.001);color.a=coverage*_Fade;return color;}
   ENDHLSL
  }
 }
}
