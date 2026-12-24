Shader "RogueLike25D/WoodlandGround"
{
 Properties { [MainTexture] _BaseMap("Soil",2D)="white"{} _TileSize("World tile size",Float)=18 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
  Pass
  {
   Tags {"LightMode"="SRPDefaultUnlit"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;float _TileSize;
   CBUFFER_END
   struct A{float4 positionOS:POSITION;};
   struct V{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;};
   V Vert(A input){V output;output.world=TransformObjectToWorld(input.positionOS.xyz);output.positionCS=TransformWorldToHClip(output.world);return output;}
   half4 Frag(V input):SV_Target
   {
    float2 uv=input.world.xz/max(1,_TileSize);
    half3 a=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
    half3 b=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,float2(-uv.y,uv.x)*0.63+float2(0.37,0.61)).rgb;
    return half4(lerp(a,b,0.35),1);
   }
   ENDHLSL
  }
 }
}
