Shader "MoonForge/SanctuaryLayer"
{
    Properties
    {
        _MainTex ("Image", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Soft ("Radial falloff", Float) = 0
        _Cast ("Ground projection", Vector) = (0,0,0,0)
        _AtlasAdjust ("Anchor offset and light", Vector) = (0,0,0,0)
        _Mortar ("Stone joints", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float4 _Cast;
            float4 _AtlasAdjust;
            float _Soft;
            float _Mortar;
            struct Varyings { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float2 cell:TEXCOORD1; };
            Varyings vert(float4 position:POSITION, float2 uv:TEXCOORD0, float2 cell:TEXCOORD1)
            {
                Varyings o;
                position.xy += _AtlasAdjust.xy;
                if(_Cast.z>0) position.xy=float2(position.x*.69,0)+position.y*_Cast.xy;
                o.position = UnityObjectToClipPos(position);
                o.uv = TRANSFORM_TEX(uv,_MainTex);
                o.cell=cell;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv) * _Color;
                c.rgb += c.rgb*c.rgb*_AtlasAdjust.z;
                if(_Mortar>0)
                {
                    float2 edge=min(i.cell,1-i.cell);
                    float d=min(edge.x,edge.y);
                    c.rgb*=d<.028 ? .50 : (d<.058 && min(i.cell.x,i.cell.y)<.058 ? 1.28 : 1);
                }
                float2 p = i.uv * 2 - 1;
                if (_Soft > 0) c.a *= pow(saturate(1 - dot(p,p)), _Soft);
                return c;
            }
            ENDCG
        }
    }
}
