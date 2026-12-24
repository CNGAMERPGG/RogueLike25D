Shader "RogueLike25D/PaperGroundShadow"
{
    Properties {_MainTex("Cutout alpha",2D)="white"{} _Opacity("Opacity",Float)=.3 _GroundY("Ground",Float)=0 _LightDirection("Light ray",Vector)=(.3,-.8,.4,0) _Flip("Sprite flip",Vector)=(1,1,0,0)}
    SubShader {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-100"}
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        // A shared stencil bit prevents overlapping paper limbs from darkening twice.
        Stencil {Ref 32 ReadMask 32 WriteMask 32 Comp NotEqual Pass Replace}
        Pass {
            Tags {"LightMode"="SRPDefaultUnlit"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _LightDirection;float4 _Flip;float _GroundY;float _Opacity;
            CBUFFER_END
            struct Input {float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
            struct Output {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
            Output Vert(Input v){Output o;v.positionOS.xy*=_Flip.xy;float3 p=TransformObjectToWorld(v.positionOS.xyz);float h=max(0,p.y-_GroundY);p.xz-=_LightDirection.xz*h/min(-.15,_LightDirection.y);p.y=_GroundY+.024;o.positionCS=TransformWorldToHClip(p);o.uv=v.uv;return o;}
            half4 Frag(Output i):SV_Target {half a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a;clip(a-.015);return half4(.055,.052,.045,a*_Opacity);}
            ENDHLSL
        }
    }
}