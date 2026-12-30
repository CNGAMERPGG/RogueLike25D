Shader "Moonwell/Dojo3D/Cat"
{
 Properties { _Hurt ("Hit flash", Range(0,1)) = 0 }
 SubShader
 {
  Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
   half _Hurt;
   struct V {float4 pos:POSITION;float3 normal:NORMAL;float4 color:COLOR;};
   struct F {float4 pos:SV_POSITION;float3 n:TEXCOORD0;half3 color:COLOR;};
   F Vert(V v)
   {
    F o; o.pos=TransformObjectToHClip(v.pos.xyz);
    o.n=TransformObjectToWorldNormal(v.normal);o.color=v.color.rgb;
    return o;
   }
   half4 Frag(F i):SV_Target
   {
    float3 n=normalize(i.n);
    float d=dot(n,normalize(float3(-.42,.83,-.46)));
    float rim=1-abs(dot(n,GetWorldSpaceNormalizeViewDir(float3(0,0,0))));
    half3 ink=i.color*(.55+.39*step(.06,d)+.30*step(.64,d));
    ink+=half3(.032,.065,.10)*step(.65,rim)*step(.1,n.y);
    ink+=half3(.008,.008,.014);
    ink=lerp(ink,half3(1,.045,.025),_Hurt);
    #if defined(UNITY_COLORSPACE_GAMMA)
    ink=LinearToSRGB(ink);
    #endif
    return half4(ink,1);
   }
   ENDHLSL
  }
 }
}
