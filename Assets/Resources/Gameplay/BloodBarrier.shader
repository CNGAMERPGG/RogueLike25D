Shader "RogueLike25D/BloodBarrier" {
Properties{_Phase("Phase",Float)=0 _Pulse("Impact",Range(0,1))=0}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+12"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
Pass{Tags{"LightMode"="SRPDefaultUnlit"}
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
CBUFFER_START(UnityPerMaterial)
float _Phase,_Pulse;
CBUFFER_END
struct In{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};struct Out{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
Out Vert(In v){Out o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;return o;}
half4 Frag(Out i):SV_Target{
float2 p=i.uv*2-1;float r=length(p),a=atan2(p.y,p.x);float rough=.009*sin(a*17+_Phase*.4)+.005*sin(a*31);r+=rough;
float edge=1-smoothstep(.985,1.025,r);float rim=smoothstep(.84-_Pulse*.025,.885,r);float outer=smoothstep(.958,.98,r);float chalk=(1-smoothstep(.865,.878,r))*smoothstep(.848,.86,r);
half3 red=half3(.74,.14,.11);half3 color=lerp(red,half3(.12,.08,.07),outer);color=lerp(color,half3(.98,.90,.72),chalk*.95);color+=_Pulse*rim*half3(.12,.05,.025);
float hatch=step(.80,frac(a*10+r*22+_Phase*.08));float inner=(.055+.025*hatch)*(1-rim);float opacity=max(inner,rim*(.9+.1*_Pulse))*edge;return half4(color,opacity);
}
ENDHLSL
}}}