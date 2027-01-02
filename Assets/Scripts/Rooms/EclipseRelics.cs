using System;
using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    public sealed partial class EclipseRoom
    {
        Texture2D relics;
        List<(Vector2 a,Vector2 b,int owner,int motif)> windows;
        readonly List<(MeshRenderer light,Color tint,float phase)> glimmers=new();

        // VesperRelics shares the 1254px source grid with VesperKeep.
        static readonly Rect[] Glass={KeepArea(96,0,230,411),KeepArea(431,13,391,393),KeepArea(906,0,275,413)};
        static readonly Rect[] Inlay={KeepArea(23,420,370,378),KeepArea(438,421,377,377),KeepArea(856,423,374,375)};
        static readonly Rect[] Ruin={KeepArea(22,831,395,415),KeepArea(436,799,381,451),KeepArea(849,807,371,442)};

        void PlaceRelics(Action<MeshRenderer,int> attach)
        {
            void Light(Vector2 at,float width,float height,int order,Color color,int owner)
            {
                var glow=Glow(at,width,height,order,color);
                attach(glow,owner);
                glimmers.Add((glow,color,at.x*.013f));
            }
            // Reserve the entrance and boss emblems first, including on routes with loops.
            var marks=new int[District.halls.Length];
            for(int i=0;i<marks.Length;i++)
                marks[i]=District.halls[i].role switch { "起点"=>0,"首领"=>2,_=>-1 };
            for(int id=0;id<District.halls.Length;id++)
            {
                var h=District.halls[id];
                var center=District.Center(id);
                int mark=h.role switch
                {
                    "起点" or "事件"=>0,
                    "首领" or "精英"=>2,
                    "宝箱" or "商店" or "密室"=>1,
                    _=>h.style==1 ? 1 : -1
                };
                // The centre of the key chamber belongs to the interactive key.
                if(mark<0 || h.role=="钥匙") continue;
                if(marks[id]<0)
                {
                    bool Used(int variant)=>District.bridges.Exists(b=>
                        (b.a==id && marks[b.b]==variant) || (b.b==id && marks[b.a]==variant));
                    if(Used(mark)) mark=mark==0 ? 1 : 0;
                    if(Used(mark)) continue;
                    marks[id]=mark;
                }
                float width=h.style==6 ? 262 : 338;
                var tint=new Color(.82f,.81f,.94f,.91f);
                attach(Glow(center,width*1.2f,width*.51f,-199,new Color(.02f,.012f,.04f,.66f)),id+1);
                var seal=Upright(relics,Inlay[mark],center+Vector2.up*(width*EclipseGrid.Dy/EclipseGrid.Dx*.5f),
                    width,width*EclipseGrid.Dy/EclipseGrid.Dx,-198,tint);
                seal.name="Lunar inlay";
                attach(seal,id+1);
                if(mark!=0) Light(center,166,69,-197,mark==1 ? new Color(.18f,.81f,.95f,.12f) :
                    new Color(.98f,.19f,.08f,.19f),id+1);
            }

            foreach(var (a,b,owner,motif) in windows)
            {
                var foot=(a+b)*.5f;
                var tangent=(b-a)/(b.x-a.x);
                var half=tangent*(motif==1 ? 68 : motif==0 ? 41 : 50);
                var baseAt=foot-Vector2.up*35;
                var top=baseAt-Vector2.up*(motif==1 ? 135 : 158);
                var window=Panel(relics,Glass[motif],-177,new Color(.82f,.84f,.99f),
                    top-half,top+half,baseAt+half,baseAt-half);
                window.name="Cathedral glass";
                attach(window,owner);
                if(motif==2) continue;
                var tint=motif==0 ? new Color(.24f,.46f,1,.24f) : new Color(.65f,.33f,.94f,.19f);
                Light(foot-Vector2.up*109,207,223,-176,tint,owner);
                var ray=new Vector2(-Mathf.Sign(tangent.y)*172,72);
                var spill=Panel(Texture2D.whiteTexture,Whole,-196,tint,foot-half,foot+half,
                    foot+ray+half*1.4f,foot+ray-half*1.4f);
                spill.sharedMaterial.SetFloat("_Soft",1.35f);
                attach(spill,owner);
                glimmers.Add((spill,tint,foot.x*.013f));
            }

            // Keep silhouettes behind the lower arcade and clear of both approaches.
            var usedRuins=new HashSet<(int,int)>();
            var sites=new List<(int owner,Vector2 at)>();
            foreach(var (a,b,owner) in lowerArches)
            {
                var at=(a+b)*.5f;
                if(doors.Exists(g=>g.room==owner-1 && Mathf.Abs(g.center.x-at.x)<450 && Mathf.Abs(g.center.y-at.y)<405) ||
                    sites.Exists(s=>s.owner==owner && Vector2.Distance(s.at,at)<530)) continue;
                int kind=EclipseMasonry.Variant(owner,Mathf.RoundToInt(at.x),District.seed,0)%3;
                if(!usedRuins.Add((owner,kind))) continue;
                sites.Add((owner,at));
                float height=kind==1 ? 368 : 288;
                var ruin=Upright(relics,Ruin[kind],at+Vector2.up*357,height*.92f,height,-255,
                    new Color(.42f,.39f,.57f,.84f));
                ruin.name="Outer ruins";
                attach(ruin,owner);
            }
        }
    }
}
