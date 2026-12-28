Shader "Hidden/Moonwell/Disarm"
{
    Properties { _MainTex("Pose sheet", 2D) = "white" {} }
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
            float _Running;
            // Mask the baked blade at the wrist in the authored 1774 x 887 pose atlas.
            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 p = float2(input.uv.x,1-input.uv.y)*float2(1774,887);
                fixed4 c = tex2D(_MainTex, input.uv);
                if (_Running > .5)
                {
                    float col = floor(p.x / 443.5);
                    float x = p.x - col * 443.5;
                    float y = p.y - (p.y > 443 ? 443 : 0);
                    float wrist = col == 0 ? 187 : col == 1 ? 191 : col == 2 ? 186 : 183;
                    if (x < wrist && y > 263 - (x-wrist)*.23 && y < 356 - max(0,x-107)*.86)
                        c.a = 0;
                }
                else
                {
                    if (p.y < 443 && p.x < 440 && p.x > 278 - clamp(p.y - 308,-60,6)*.3) c.a = 0;
                    if (p.y > 443 && p.x > 887 && p.x < 1332 && p.x > 1164 - min(p.y-751,14)*.39 && p.y > 705) c.a = 0;
                    if (p.y > 443 && p.x > 1332 && p.x > 1604 - min(p.y-747,9)*.22 && p.y > 720) c.a = 0;
                }
                return c;
            }
            ENDCG
        }
    }
}
