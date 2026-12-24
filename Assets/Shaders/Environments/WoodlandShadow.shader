Shader "RogueLike25D/WoodlandShadow"
{
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" "RenderType"="Transparent"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   Tags {"LightMode"="SRPDefaultUnlit"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct A{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};struct V{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
   V Vert(A input){V output;output.positionCS=TransformObjectToHClip(input.positionOS.xyz);output.uv=input.uv;return output;}
   half4 Frag(V input):SV_Target{float distance=length((input.uv-0.5)*2);return half4(0.12,0.12,0.08,saturate(1-distance)*0.22);}
   ENDHLSL
  }
 }
}
