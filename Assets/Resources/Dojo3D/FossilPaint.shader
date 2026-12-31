Shader "Moonwell/Dojo3D/FossilPaint"
{
    Properties
    {
        _MainTex ("Fossil Rim", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Figures[13];
                int _Count;
            CBUFFER_END

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
            };

            Varyings Vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(vertex.xyz);
                o.world = TransformObjectToWorld(vertex.xyz);
                o.uv = uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 ink = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                if (i.world.y > 0)
                {
                    // The floor and the relief share the same painted UVs.
                    // Feather the depth mask above occluded feet, leaving
                    // visible pixels of the rock unchanged outside the figure.
                    float2 plane = (i.uv - .5) * float2(33.44,18.82);
                    float gap = 2;
                    [loop] for (int j=0; j<_Count; j++)
                    {
                        float3 f = _Figures[j].xyz;
                        float2 d = (f.xy-plane) / float2(1.05,1.24);
                        if(f.z > i.world.z) gap = min(gap, dot(d,d));
                    }
                    float screen = frac(dot(floor(i.uv*float2(836,470)),float2(.625,.375)));
                    clip(gap - .86 - screen*.58);
                }
                return half4(ink,1);
            }
            ENDHLSL
        }
    }
}
