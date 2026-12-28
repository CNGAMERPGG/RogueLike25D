Shader "Hidden/Moonwell/CourtLayers"
{
    Properties { _MainTex ("Court", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Ponds;
            float _Scale;
            // Coordinates in the authored floor plan, with Y measured downwards.
            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 extent = float2(1672,941);
                float2 pos = float2(input.uv.x,1-input.uv.y)*extent;
                float2 center = pos.x<836 ? _Ponds.xy : _Ponds.zw;
                float2 local = (pos-center)/_Scale;
                float2 a = abs(local);
                float edge = max(max(a.x-90,a.y-78), (a.x+a.y-142)*.7071);
                fixed4 floorColor = tex2D(_MainTex,input.uv);
                float2 uv = (center+local)/extent;
                fixed4 pool = tex2D(_MainTex,float2(uv.x,1-uv.y));
                return lerp(pool,floorColor,smoothstep(0,11,edge));
            }
            ENDCG
        }
    }
}
