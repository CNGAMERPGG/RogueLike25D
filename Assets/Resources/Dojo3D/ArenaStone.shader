Shader "Moonwell/Dojo3D/ArenaStone"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Flash ("Impact", Range(0,1)) = 0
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
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Flash;
            CBUFFER_END

            struct Input
            {
                float4 p : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 p : SV_POSITION;
                half4 color : COLOR;
                float3 world : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings Vert(Input i)
            {
                Varyings o;
                o.world = TransformObjectToWorld(i.p.xyz);
                o.p = TransformWorldToHClip(o.world);
                o.color = i.color;
                o.uv = i.uv;
                return o;
            }

            float Hash(float2 p)
            {
                float3 v = frac(p.xyx * float3(.1301,.1029,.1233));
                v += dot(v, v.yzx + 31.17);
                return frac((v.x + v.z) * v.y);
            }

            // A common palette for the stone, inlaid metal, cedar and glazed tiles.
            // Mesh channels carry sRGB swatches, so decode once at the end.
            half4 Frag(Varyings i) : SV_Target
            {
                float3 c = i.color.rgb;
                float2 p = i.world.xz;
                float t = _Time.y;
                float mode = i.uv.x;
                if (mode > 0.5 && mode < 1.5)
                {
                    float2 uv = float2(p.x + p.y, p.x - p.y) * .541;
                    float2 d = frac(uv);
                    float a = min(d.x,d.y);
                    float b = 1 - max(d.x,d.y);
                    float2 pixel = floor(p * 22);
                    float chip = step(.947,Hash(pixel)) * .033;
                    c *= .939 + .112*Hash(floor(uv));
                    c += (Hash(floor(pixel*.28))-.5)*.012 + (Hash(pixel)-.5)*.015;
                    c *= .79 + .21 * (1-smoothstep(4.8,15,length(p)));
                    c *= .945 + .055*smoothstep(.025,.08,min(a,b));
                    c += step(a,.033+chip)*.038;
                    c *= lerp(.73,1,step(.011+chip*.42,min(a,b)));
                    c -= .027*step(b,.022);
                    // Warm reflected light from the six lamps flanking the court.
                    float2 lamp = abs(p)-float2(10.7,8.24);
                    float2 lamp2 = abs(p)-float2(13.25,0);
                    c += float3(.20,.085,.017)*exp(-min(dot(lamp,lamp),dot(lamp2,lamp2))*.45);
                }
                else if (mode > 1.5 && mode < 2.5)
                {
                    float2 q = floor(p*19)/19;
                    float shine = sin(q.x*4+q.y*7+t)+.66*sin(q.y*10-q.x*2-t*.8);
                    float stripe = Hash(float2(floor(q.x*2 + t*.52),floor(q.y*15)));
                    // Water detail stays world-aligned, but the shoreline belongs to the rotated platform.
                    float2 bank = TransformWorldToObject(i.world).xz;
                    float shore = max(abs(bank.x)-13.65,abs(bank.y)-9.65);
                    c *= .88 + .09*floor(shine*1.25);
                    c += float3(.08,.27,.26)*step(.86,stripe)*step(.09,shine);
                    c += float3(.08,.16,.15)*(1-smoothstep(.05,1.3,abs(shore)));
                    c += float3(.16,.42,.44)*step(abs(shore+.066*sin(q.x*4+q.y*3+t*2)),.062);
                    c *= 1-.70*smoothstep(1,11,shore);
                }
                else if (mode > 2.5 && mode < 3.5)
                {
                    float q = floor(i.world.x*16);
                    float stream = frac(i.world.y*.42+t*(.93+.35*Hash(q.xx))+Hash(q.xx));
                    c *= .77 + .24*Hash(q.xx);
                    c += float3(.29,.40,.39)*step(.78,stream);
                }
                else if (mode > 3.5 && mode < 4.5)
                    c += .044*sin(t*2.1+i.world.x*2.4+i.world.z);
                c = lerp(c, float3(1,.96,.82), saturate(_Flash));
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    c = SRGBToLinear(saturate(c));
                #endif
                return half4(c*_BaseColor.rgb,1);
            }
            ENDHLSL
        }
    }
}
