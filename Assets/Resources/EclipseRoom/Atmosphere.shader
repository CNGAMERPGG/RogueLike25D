Shader "MoonForge/SanctuaryAtmosphere"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ ABYSS
            #include "UnityCG.cginc"
            float4 _Hall, _Next, _From, _To;
            float4 _Grid, _Strength, _Travel, _Trails[6];
            struct Varyings { float4 pos:SV_POSITION; float2 p:TEXCOORD0; };
            Varyings vert(float4 pos:POSITION)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(pos);
                o.p=pos.xy*float2(1,-1);
                return o;
            }
            float hash(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            float clouds(float2 p,float t)
            {
                float2 uv=p*float2(.003,.009);
                float n=noise(uv+float2(.055*t,0))*.63+noise(uv*2.43-float2(.08*t,.035*t))*.37;
                return floor(smoothstep(.28,.84,n)*10)/10;
            }
            float glint(float2 p,float t)
            {
                float2 cell=floor(p/120);
                float2 offset=float2(hash(cell),hash(cell+3));
                float2 d=abs(frac(p/120)-.15-offset*.7)*120;
                float pulse=saturate(sin(t*1.7+offset.x*31));
                return pulse*(step(max(d.x,d.y),1.65)+.28*saturate(1-length(d)*.12));
            }
            float cover(float2 p,float4 hall,float4 wave)
            {
                float2 v=p-hall.xy;
                float2 grid=abs(v.y+float2(1,-1)*v.x*.416667)-hall.zw;
                float edge=max(grid.x,grid.y);
                float reach=length((p-wave.xy)*float2(.74,1.28))-wave.z;
                // The wall top projects above its footprint. Leave the full rear cornice in view.
                return max(edge-(v.y<0 ? 305 : 234),reach+24);
            }
            half4 frag(Varyings i):SV_Target
            {
                float t=_Time.y;
                float2 p=floor(i.p*.5)*2;
                #if defined(ABYSS)
                    // Parallax silhouettes of pointed vaults in two receding tiers.
                    float2 q=p-_Travel.xy*.36;
                    float3 rgb=float3(.012,.007,.025);
                    [unroll] for(int k=0;k<2;k++)
                    {
                        float2 uv=(q+float2(148*k,89*k)+_Travel.xy*(k*.19))/float2(225+110*k,380+140*k);
                        float x=abs(frac(uv.x)-.5)*2;
                        float arch=frac(uv.y+.14*uv.x)-.10-.36*pow(x,1.6);
                        float stone=1-step(.0,arch)*step(x,.82);
                        rgb=lerp(rgb,float3(.026,.017,.049)*(1-.27*k),stone);
                    }
                    rgb+=float3(.058,.031,.108)*clouds(q,t)*_Strength.x;
                    // Iron links hang between the lower galleries, entirely behind the floor.
                    float2 terrace=q+_Travel.xy*.17;
                    terrace.x+=177.5;
                    float pier=floor(terrace.x/355);
                    float xLocal=frac(terrace.x/355);
                    float a=hash(float2(pier,7))*126;
                    float b=hash(float2(pier+1,7))*126;
                    float level=frac(terrace.y/550)*550;
                    float dy=level-lerp(a,b,xLocal)-64-365*xLocal*(1-xLocal);
                    float link=abs(frac(terrace.x/11)-.5);
                    float iron=1-step(2.2,abs(length(float2(link*10,dy))-3.8));
                    rgb=lerp(rgb,float3(.012,.008,.026),iron*.93);
                    float dx=min(xLocal,1-xLocal)*355;
                    float top=level-(xLocal<.5 ? a : b)-27;
                    float width=top<16 || (top>25 && top<36) ? 34 : 25;
                    if(top>=0 && dx<width)
                    {
                        float light=top<6 ? .10 : dx>width-4 ? .061 : .026;
                        rgb=lerp(rgb,light*float3(.73,.52,1.22),.84);
                    }
                    rgb+=float3(.52,.26,.84)*glint(q+float2(0,9*t),t)*_Strength.z;
                    return half4(rgb,1);
                #else
                    float2 axes=p.y+float2(1,-1)*p.x*_Grid.z;
                    float2 rear=axes+_Grid.xy;
                    float edge=min(rear.x,rear.y);
                    float front=min(_Grid.x-axes.x,_Grid.y-axes.y);
                    float shadow=.54*(1-smoothstep(0,85,min(edge,front)))*step(-6,min(edge,front));
                    float fog=0;
                    if (edge>-105 && edge<125 && front>0 && _Strength.x>0)
                        fog=clouds(p,t)*saturate(1-abs(edge-14)*.009)*.39*_Strength.x;
                    // Interior mist drifts through the district independently of its outer bounds.
                    if (_Travel.z>.5 && _Strength.x>0)
                        fog+=clouds(p*.74,t)*smoothstep(.28,.82,noise(p*.002+float2(.016*t,0)))*.125*_Strength.x;
                    float beam=p.x+.38*p.y;
                    float shafts=(smoothstep(.83,1,noise(float2(beam*.008,t*.04)))+
                        .26*smoothstep(.55,1,noise(float2(beam*.02,t*.07))))*
                        saturate(.58-p.y/_Grid.w)*_Strength.y*.22;
                    // Local light follows the middle bay when either wall changes length.
                    float2 gate=float2(-_Grid.x/_Grid.z,-_Grid.x)*.5;
                    float2 moon=float2(_Grid.y/_Grid.z,-_Grid.y)*.5;
                    float spill=saturate(1-length((p-gate-float2(30,-18))*float2(.004,.006)));
                    float halo=saturate(1-length((p-moon+float2(0,125))*.0048));
                    float magic=(spill*spill*(.29+.05*sin(t*2.4))+halo*halo*(.32+.08*sin(t*1.5)))*_Strength.y;
                    // A broken ring sweeps out over the runner when the player reaches the gate.
                    float approach=1-smoothstep(90,335,length(_Travel.xy-gate));
                    float phase=frac(t*.48);
                    float2 local=(p-gate-float2(109,45))*float2(1,2.4);
                    float radius=length(local);
                    float arc=(1-smoothstep(1,6,abs(radius-32-72*phase)))*step(8,min(abs(local.x),abs(local.y)));
                    magic+=approach*_Strength.y*(spill*.48+arc*(1-phase)*step(0,edge));
                    magic*=1-_Travel.z;
                    float flecks=glint(p+float2(6*sin(t),t*11),t)*_Strength.z;
                    float dust=0;
                    [unroll] for(int j=0;j<6;j++)
                    {
                        float age=t-_Trails[j].z;
                        if(age>=0 && age<.52)
                        {
                            float2 d=p-_Trails[j].xy;
                            d.y+=age*32;
                            float fade=saturate(1-length(d*float2(1,1.7))/(10+age*38));
                            dust+=fade*(1-age*1.92)*step(.32,hash(floor(p/3)+j));
                        }
                    }
                    dust*=_Strength.w*.62;
                    float alpha=shadow+fog+shafts+flecks+dust+magic;
                    float3 color=float3(.009,.004,.015)*shadow+float3(.35,.23,.56)*fog+
                        float3(.56,.15,.95)*magic+
                        float3(.58,.48,.88)*shafts+float3(.97,.78,1)*flecks+float3(.54,.41,.61)*dust;
                    if(_Hall.z>0)
                    {
                        float field=cover(p,_Hall,_From);
                        if(_Next.z>0) field=min(field,cover(p,_Next,_To));
                        float n=clouds(p*.82,t);
                        float wisps=noise(p*.018+float2(-.11*t,.076*t));
                        field+=(n-.5)*68+(wisps-.5)*26;
                        float density=smoothstep(-65,98,field);
                        float rim=1-smoothstep(0,100,abs(field-8));
                        float3 vapor=lerp(float3(.009,.006,.022),float3(.061,.041,.107),n*.7+wisps*.3);
                        vapor+=float3(.078,.073,.141)*rim*wisps;
                        color=color*(1-density)+vapor*density;
                        alpha=lerp(saturate(alpha),1,density);
                    }
                    return half4(color/max(alpha,.001),saturate(alpha));
                #endif
            }
            ENDCG
        }
    }
}
