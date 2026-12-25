Shader "RogueLike25D/PaperGroundShadow"
{
    Properties {
        _Opacity("Soft ink opacity",Range(0,1))=.58
        _ContactStrength("Foot contact strength",Range(0,1))=1
        _ShadowColor("Warm charcoal ink",Color)=(.10,.095,.08,1)
    }
    SubShader {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-100"}
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass {
            Tags {"LightMode"="SRPDefaultUnlit"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _ShadowColor;float _Opacity;float _ContactStrength;
            CBUFFER_END
            struct Input {float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
            struct Output {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
            Output Vert(Input v){Output o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;return o;}
            half4 Frag(Output i):SV_Target {
                float2 p=i.uv*2-1;float r=length(p);
                // Low-amplitude edge breakup gives soft dry-brush feathering; the fill stays clean.
                float wobble=(sin(p.x*23+p.y*4)*.014+sin(p.x*41-p.y*7)*.007)*smoothstep(.3,.85,r);
                float body=pow(saturate(1-smoothstep(.20,1.0,r+wobble)),1.55)*.50;
                float stroke=.86+.14*(.5+.5*sin(p.y*73+sin(p.x*11)*1.7));body*=lerp(1,stroke,smoothstep(.4,.9,r));
                float2 sole=(p-float2(0,-.025))/float2(.46,.20);
                float contact=exp(-dot(sole,sole)*2.6)*.92*_ContactStrength;
                float alpha=max(body,contact)*_Opacity;
                return half4(_ShadowColor.rgb,alpha*_ShadowColor.a);
            }
            ENDHLSL
        }
    }
}