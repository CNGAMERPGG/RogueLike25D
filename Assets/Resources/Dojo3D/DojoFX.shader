Shader "Moonwell/Dojo Ink"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+40" "RenderType"="Transparent" }
        Pass
        {
            Name "Cut"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 tint : COLOR;
            };
            Varyings Vert(float3 position : POSITION, half4 tint : COLOR)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.tint = tint;
                return o;
            }
            half4 Frag(Varyings v) : SV_Target
            {
                // The artist palette is authored in sRGB, even in linear projects.
                half4 c = v.tint;
                c.rgb = floor(c.rgb * 24.0h + 0.5h) / 24.0h;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    c.rgb = SRGBToLinear(c.rgb);
                #endif
                return c;
            }
            ENDHLSL
        }
    }
}
