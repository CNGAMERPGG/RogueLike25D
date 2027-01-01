Shader "MoonForge/SanctuaryLayer"
{
    Properties
    {
        _MainTex ("Image", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Soft ("Radial falloff", Float) = 0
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
            float4 _Color;
            float _Soft;
            struct Varyings { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings vert(float4 position:POSITION, float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(position);
                o.uv = uv;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv) * _Color;
                float2 p = i.uv * 2 - 1;
                if (_Soft > 0) c.a *= pow(saturate(1 - dot(p,p)), _Soft);
                return c;
            }
            ENDCG
        }
    }
}
