Shader "RogueLike25D/GunnerPaper"
{
    Properties
    {
        [MainTexture] _BaseMap("Puppet artwork",2D)="white"{}
        [MainColor] _BaseColor("Tint",Color)=(1,1,1,1)
        _Cutoff("Cutout",Range(0,1))=0.12
        _HitFlash("White hit flash",Range(0,1))=0
        _Dissolve("Death dissolve",Range(0,1))=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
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
                float4 _BaseMap_ST;half4 _BaseColor;half _Cutoff;half _HitFlash;half _Dissolve;
            CBUFFER_END
            struct Attributes{float4 positionOS:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct Varyings{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            Varyings Vert(Attributes v){Varyings o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=TRANSFORM_TEX(v.uv,_BaseMap);o.color=v.color;return o;}
            half4 Frag(Varyings i):SV_Target
            {
                half4 art=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_BaseColor*i.color;
                half coverage=saturate((art.a-_Cutoff)/max(fwidth(art.a),0.0039)+0.5);
                clip(coverage-0.001);
                float2 cell=floor(i.uv*512);
                float noise=frac(sin(dot(cell,float2(12.9898,78.233)))*43758.5453);
                float mask=i.uv.y*0.65+noise*0.35;
                clip(mask-_Dissolve);
                half edge=(1-smoothstep(0,0.05,mask-_Dissolve))*step(0.001,_Dissolve);
                half3 color=lerp(art.rgb,half3(1,0.61,0.14),edge*0.8);
                return half4(lerp(color,half3(1,.10,.08),saturate(_HitFlash)*0.95),coverage);
            }
            ENDHLSL
        }
    }
}
