Shader "RogueLike25D/EnemySurface"
{
    Properties
    {
        [MainColor] _BaseColor("Body color", Color) = (0.6,0.2,0.2,1)
        _HitFlash("White hit flash", Range(0,1)) = 0
        _Dissolve("Death dissolve", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Back
        ZWrite On
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _HitFlash;
                half _Dissolve;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 positionOS:TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.positionOS=v.positionOS.xyz;return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float3 cell=floor(i.positionOS*18);
                float noise=frac(sin(dot(cell,float3(12.9898,78.233,37.719)))*43758.5453);
                float mask=saturate((i.positionOS.y+1)*0.5)*0.65+noise*0.35;
                clip(mask-_Dissolve);
                half edge=(1-smoothstep(0,0.08,mask-_Dissolve))*step(0.001,_Dissolve);
                half3 body=lerp(_BaseColor.rgb,half3(1,0.61,0.14),edge*0.85);
                body=lerp(body,half3(1,1,1),saturate(_HitFlash)*0.95);
                return half4(body,1);
            }
            ENDHLSL
        }
    }
}
