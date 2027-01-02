Shader "MoonForge/SanctuaryLayer"
{
    Properties
    {
        _MainTex ("Image", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Soft ("Radial falloff", Float) = 0
        _MistFoot ("Support base fade", Float) = 0
        _Cast ("Ground projection", Vector) = (0,0,0,0)
        _AtlasAdjust ("Anchor offset and light", Vector) = (0,0,0,0)
        _Flagstone ("Wet flagstones", Float) = 0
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
            float4 _Grille, _Portal, _Cutaway;
            float4 _Rooms, _Source, _Target;
            float _Soft, _MistFoot;
            float _Mortar, _Flagstone;
            float stoneNoise(float2 v)
            {
                float2 cell=floor(v), f=frac(v);
                f=f*f*(3-2*f);
                float4 h=frac(sin(dot(cell,float2(17.19,41.13))+float4(0,17.19,41.13,58.32))*4375.54);
                return lerp(lerp(h.x,h.y,f.x),lerp(h.z,h.w,f.x),f.y);
            }
            struct Varyings { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float2 cell:TEXCOORD1; float3 zone:TEXCOORD2; float foreground:TEXCOORD3; float2 stone:TEXCOORD4; };
            Varyings vert(float4 position:POSITION, float2 uv:TEXCOORD0, float2 cell:TEXCOORD1, float2 room:TEXCOORD2, float2 shadowUV:TEXCOORD3)
            {
                Varyings o;
                position.xy += _AtlasAdjust.xy;
                if(_Cast.z>0) position.xy=float2(position.x*.69,0)+position.y*_Cast.xy;
                o.position = UnityObjectToClipPos(position);
                o.uv = TRANSFORM_TEX(uv,_MainTex);
                o.cell=cell;
                o.foreground=room.y;
                // Floor, characters and other shared-material meshes have no shadow data.
                o.stone=float2(shadowUV.y<-.5 ? clamp(shadowUV.x,0,.34) : 0,step(1.5,shadowUV.y));
                // Door leaves have a moving local origin. Reconstruct the same coordinates as the wall mesh.
                o.zone=_Portal.z>0 ? float3(position.x*_Portal.w+_Portal.x,_Portal.y-position.y,_Portal.z)
                                    : float3(position.x,-position.y,room.x);
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float fade=1;
                if(_Rooms.x>0)
                {
                    bool here=abs(i.zone.z-_Rooms.x)<.25;
                    bool there=abs(i.zone.z-_Rooms.y)<.25 && _Rooms.y>0;
                    bool path=abs(i.zone.z-_Rooms.z)<.25 && _Rooms.z<0;
                    if(!here && !there && !path) discard;
                    if(path) fade=_Rooms.w;
                    else
                    {
                        float4 front=here ? _Source : _Target;
                        float2 p=floor(i.zone.xy*.5)*2;
                        float d=length((p-front.xy)*float2(.74,1.28));
                        d+=17*sin(p.x*.025+p.y*.019+_Time.y)+8*cos(p.y*.05-_Time.y);
                        // Every overlapping course, face and support uses the same coverage at a pixel.
                        fade=1-smoothstep(front.z-140,front.z,d);
                    }
                }
                if(_Rooms.x>0 && fade<1)
                {
                    float2 pixel=floor(i.position.xy*.5);
                    float threshold=frac(52.982*frac(dot(pixel,float2(.06711,.00584))));
                    clip(fade-threshold-.0001);
                    fade=1;
                }
                if(_Grille.x>0)
                {
                    float v=(i.uv.y-_Grille.z)/_Grille.w-_Grille.y;
                    clip(v);
                    i.uv.y=_Grille.z+v*_Grille.w;
                }
                half4 c = tex2D(_MainTex, i.uv) * _Color;
                c.rgb += c.rgb*c.rgb*_AtlasAdjust.z;
                c.rgb*=1-i.stone.x;
                if(_Flagstone>0)
                {
                    float2 world=floor(i.zone.xy*.5)*2;
                    float2 q=world/float2(126,54);
                    float pool=stoneNoise(q)*.72+stoneNoise(q*3.1)*.22+stoneNoise(q*9)*.06;
                    float wet=smoothstep(.759,.781,pool);
                    float rim=saturate(1-abs(pool-.77)*96);
                    float glint=smoothstep(.79,.94,stoneNoise(world/float2(36,5)+float2(.06,-.11)*_Time.y));
                    float lum=dot(c.rgb,float3(.25,.60,.15));
                    c.rgb=lerp(c.rgb,lum*float3(.98,.94,1.17),.36)*(1-.48*wet);
                    c.rgb+=float3(.045,.048,.074)*(glint*wet+rim*.42);
                    if(i.stone.y>.5)
                    {
                        float grit=stoneNoise(world/float2(5,3));
                        float fleck=step(.85,grit)*step(.49,pool);
                        c.rgb=c.rgb*(1-.23*smoothstep(.31,.73,pool))+fleck*float3(.078,.071,.09);
                    }
                }
                if(_Mortar>0)
                {
                    float2 edge=min(i.cell,1-i.cell);
                    float d=min(edge.x,edge.y);
                    c.rgb*=d<.028 ? .50 : (d<.058 && min(i.cell.x,i.cell.y)<.058 ? 1.28 : 1);
                }
                float2 p = i.uv * 2 - 1;
                if (_Soft > 0) c.a *= pow(saturate(1 - dot(p,p)), _Soft);
                if(_MistFoot>0)
                {
                    float height=(i.uv.y-_MainTex_ST.w)/max(.0001,_MainTex_ST.y);
                    c.a*=smoothstep(0,_MistFoot,height);
                }
                if(_Cutaway.z>0 && (i.foreground>.5 || _Cutaway.w>.5))
                {
                    float2 delta=i.zone.xy-_Cutaway.xy;
                    // A shared screen-space threshold keeps all overlapping layers in phase.
                    float2 body=(delta+float2(0,52))/float2(61,76);
                    float coverage=(1-smoothstep(.68,1,dot(body,body)))*(1-smoothstep(-4,6,delta.y));
                    if(_Cutaway.w>.5 || i.foreground>1.5)
                        c.a*=1-.82*coverage*_Cutaway.z;
                    else
                    {
                        float2 cell=floor(i.position.xy*.5);
                        clip(1-.82*coverage*_Cutaway.z-frac(52.982*frac(dot(cell,float2(.06711,.00584)))));
                    }
                }
                c.a*=fade;
                return c;
            }
            ENDCG
        }
    }
}
