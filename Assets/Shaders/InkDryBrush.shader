Shader "RogueLike25D/InkDryBrush"
{
    Properties {
        _MainTex("Dry brush RGBA",2D)="white"{}
        _BrushUVRect("Occupied UV rect",Vector)=(0,0,1,1)
    }
    SubShader {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10"}
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass {
            Tags {"LightMode"="SRPDefaultUnlit"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _BrushUVRect;
            CBUFFER_END
            struct Input {float4 positionOS:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
            struct Output {float4 positionCS:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
            Output Vert(Input v){Output o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.color=v.color;o.uv=v.uv;return o;}
            half4 Frag(Output i):SV_Target {
                float2 local=float2(frac(i.uv.x),saturate(i.uv.y));
                half4 brush=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,_BrushUVRect.xy+local*_BrushUVRect.zw);
                // Flatten paper grain into a clear ivory body; keep the artist's ink hatching and alpha tears.
                half paper=smoothstep(.065,.62,dot(brush.rgb,half3(.299,.587,.114)));
                half3 rgb=lerp(half3(.105,.10,.09),half3(.96,.93,.85),paper)*i.color.rgb;
                return half4(rgb,brush.a*i.color.a);
            }
            ENDHLSL
        }
    }
}