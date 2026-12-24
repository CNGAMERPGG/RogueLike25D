Shader "RogueLike25D/LowHealthVignette"
{
    Properties
    {
        [PerRendererData] _MainTex("UI Texture", 2D) = "white" {}
        _Severity("Low health severity", Range(0,1)) = 0
        _Pulse("Heartbeat pulse", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Severity;
                half _Pulse;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = abs(input.uv * 2 - 1);
                float edge = pow(pow(uv.x, 4) + pow(uv.y, 4), 0.25);
                half redBand = smoothstep(0.52, 0.90, edge);
                half darkRim = smoothstep(0.88, 1.00, edge);
                half3 color = lerp(half3(0.28, 0.0, 0.006), half3(0.006, 0.001, 0.003), darkRim);
                half opacity = saturate((redBand * 0.90 + darkRim * 0.10) * sqrt(saturate(_Severity)) * (0.94 + 0.06 * _Pulse));
                return half4(color, opacity * input.color.a);
            }
            ENDHLSL
        }
    }
}
