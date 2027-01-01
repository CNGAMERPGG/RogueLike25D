using UnityEngine;
using static UnityEngine.Mathf;
using S = Moonwell.Dojo3D.DojoSpell;

namespace Moonwell.Dojo3D
{
    public sealed partial class MoonDojo
    {
        // A finite score of independent impacts. Multi adds smaller satellites
        // once, echo replays only the score. Neither can trigger the other.
        void CastSpell(int index, DojoWandCast cast, DojoAffixes mods, float power, bool shower)
        {
            if ((uint)index > 4) return;
            Vector3 dir=Vector3.ProjectOnPlane(facing,Vector3.up).normalized;
            if (dir.sqrMagnitude<.5f) dir=Vector3.forward;
            Vector3 start=ground;
            var center=SpellCenter(start,dir,mods.seeker,out int target);
            var seed=new DojoSpellCast
            {
                mods=mods, origin=start, tip=actor.Tip, dir=dir, center=center,
                tier=cast.Tier, fused=cast.Fused, charged=power>1,
                scale=mods.infusion.Scale*(1+.045f*(cast.Rank-1)),
                target=target, lockPoint=center,
                owner=target<0?null:targets.Status(target)
            };
            float strength=power*(1+.15f*(cast.Rank-1)+.085f*Max(0,cast.Support-1));
            var main=(S)index;
            int first=spells.Count;
            EmitPattern(seed,main,cast.Pattern,strength);
            if(spells.Count>first)
            {
                var lead=spells[first];
                lead.lead=lead.conductor=true;
                if(lead.Manifest) SummonSpirit(lead,center);
                spells[first]=lead;
            }
            for (int i=1;i<=mods.multi;i++)
            {
                var extra=seed;
                extra.repeat=true;
                float side=(i%2==0?1:-1)*((i+1)/2);
                extra.tip+=Vector3.Cross(Vector3.up,dir)*(.29f*side);
                // Multi keeps a focused centre line. Extra projectiles arrive
                // from alternate flanks, with tightly staggered impact times.
                extra.scale*=.81f;
                if ((int)main>=(int)S.Rise) extra.center+=Vector3.Cross(Vector3.up,dir)*(.37f*side);
                Emit(extra,main,strength*.36f,.094f*i,1);
            }
            if (mods.echo>0)
            {
                int repeats=mods.echo>=6?3:mods.echo>=3?2:1;
                for(int n=1;n<=repeats;n++)
                {
                    var copy=seed;
                    copy.echo=copy.repeat=true;
                    copy.age=-.49f*n;
                    EmitPattern(copy,main,cast.Pattern,strength*(.33f+.04f*mods.echo));
                }
            }
            if (shower)
            {
                seed.repeat=true;
                seed.charged=true;
                seed.scale=Min(1.8f,seed.scale);
                Rain(seed,5,.15f,1.5f,.39f*strength);
            }
        }

        // Each primary cast can amplify a reaction once. Secondary impacts
        // retain the reaction's colours but do not apply another elemental pair.
        void ResolveSpellHit(int target,ref DojoSpellCast s)
        {
            int reactions=combat.Reactions;
            var p=targets.Position(target);
            combat.SpellHit(target,s);
            if(!s.conductor || combat.Reactions==reactions) return;
            s.conductor=false;
            Convergences++;
            // A lone high-rank element can also complete a reaction left by
            // an earlier cast. A spirit already launched never fires twice.
            if(!s.Manifest && s.VisualTier>=3 && s.Element!=DojoElement.None)
                SummonSpirit(s,p);
            var pair=combat.LastReaction;
            var color=new DojoInfusion(0);
            foreach(var id in s.mods.profile.ElementOrder)
            {
                var e=DojoTerms.ElementOf(id);
                if((pair&e)!=0) color=color.With(e);
            }
            var extra=new DojoSpellCast
            {
                origin=p,center=p,dir=s.dir,tip=p+Vector3.up,mods=new DojoAffixes { infusion=color },
                scale=Min(1.8f,s.scale),tier=s.tier,repeat=true,fused=true,aftershock=true,target=-1
            };
            var side=Vector3.Cross(Vector3.up,s.dir);
            float power=Clamp(s.damage/88f,.26f,1.45f);
            switch(pair)
            {
                case DojoElements.Shatter:
                    for(int n=-1;n<=1;n++) Emit(extra,S.Rise,power,.06f*Abs(n),.71f,offset:side*(n*1.3f));
                    break;
                case DojoElements.Overload: Emit(extra,S.Fall,1.48f*power,0,1.32f); break;
                case DojoElements.Steam: Emit(extra,S.Rise,power,.08f,1.58f); break;
                case DojoElements.Storm:
                    for(int n=0;n<3;n++) Emit(extra,S.Fall,power,.11f*n,.77f,offset:s.dir*(n*1.27f));
                    break;
                case DojoElements.Blizzard: Rain(extra,4,.03f,1.12f,.67f*power); break;
                case DojoElements.Tornado:
                    Emit(extra,S.Collapse,power,0,1.3f);
                    Emit(extra,S.Fall,power,.17f,1);
                    break;
            }
        }

        void EmitPattern(DojoSpellCast s,S main,string pattern,float power)
        {
            int tier=s.tier;
            var axis=Vector3.Cross(Vector3.up,s.dir);
            float distance=(s.center-s.origin).magnitude;
            // Spatial offsets are in metres and delays in seconds. Both the
            // renderer and hit test use each scheduled cast's actual shape.
            switch(pattern)
            {
                case "prism":
                    Emit(s,S.Fan,power*.77f,0,1);
                    for(int i=-tier-1;i<=tier+1;i++)
                        Emit(s,S.Bolt,power*.54f,.06f+.027f*Abs(i),.84f,angle:48f*i/(tier+1));
                    break;
                case "geyser":
                    Emit(s,S.Bolt,power,0,1);
                    for(int i=0;i<2+tier;i++)
                        Emit(s,S.Rise,.7f*power,.08f*i,.76f,offset:s.dir*(1.65f*i));
                    break;
                case "strafing":
                    Emit(s,S.Bolt,power,0,1);
                    for(int i=0;i<2+tier;i++)
                        Emit(s,S.Fall,.6f*power,.085f*i,.71f,offset:
                            axis*(i==0?0:i%2==0?-.68f:.68f)+s.dir*(1.27f*i));
                    break;
                case "gravity":
                    // The well is born where the actual missile stops, even
                    // if a closer foe intercepts it before the intended target.
                    Emit(s,S.Bolt,power*.93f,0,1.2f,burst:true);
                    if (tier>1) for(int i=-1;i<=1;i+=2)
                        Emit(s,S.Bolt,.48f*power,.16f,.81f,angle:i*(tier==3?19:9),burst:tier==3);
                    break;
                case "gate":
                    Emit(s,S.Fan,power*.77f,0,1.1f);
                    for(int i=-tier;i<=tier;i++)
                        Emit(s,S.Rise,.76f*power,.075f*Abs(i),.82f,offset:
                            axis*(i*1.58f)-s.dir*Min(.22f*i*i,distance*.55f));
                    break;
                case "meteor":
                    Emit(s,S.Fan,power*.82f,0,1);
                    for(int i=-tier-1;i<=tier+1;i++)
                    {
                        float angle=.88f*i/(tier+1);
                        var ray=axis*Sin(angle)+s.dir*Cos(angle);
                        Emit(s,S.Fall,power*.52f,.07f+.061f*Abs(i),.76f,offset:(ray-s.dir)*Max(3,distance));
                    }
                    break;
                case "tide":
                    Emit(s,S.Fan,.85f*power,0,1.15f);
                    for(int i=0;i<tier+1;i++)
                        Emit(s,S.Collapse,.66f*power,i*.145f,.9f,offset:-s.dir*(i*Min(1.3f,distance/(tier+1))));
                    break;
                case "eclipse":
                    Emit(s,S.Rise,.84f*power,0,1.19f);
                    Emit(s,S.Fall,1.14f*power,.19f,1.15f);
                    if(tier>1) Rain(s,2*tier,.32f,1.7f,.41f*power);
                    break;
                case "well":
                    Emit(s,S.Collapse,.88f*power,0,1.13f);
                    for(int i=0;i<=tier;i++)
                        Emit(s,S.Rise,.68f*power,.21f+.19f*i,.98f+.12f*i);
                    break;
                case "nova":
                    Emit(s,S.Collapse,power,0,1.05f);
                    Rain(s,2+tier,.11f,1.28f,.44f*power);
                    Emit(s,S.Fall,power,.43f,1.07f+.13f*tier);
                    break;
                default:
                    Emit(s,main,power,0,tier==3?1.2f:1,burst:main==S.Bolt && tier==3);
                    if (tier<2) break;
                    switch(main)
                    {
                        case S.Bolt:
                            for(int i=-tier+1;i<tier;i++) if(i!=0)
                                Emit(s,S.Bolt,.56f*power,.067f*Abs(i),.86f,angle:i*9f);
                            break;
                        case S.Fan:
                            Emit(s,S.Fan,.56f*power,.17f,1.14f);
                            if(tier==3) Emit(s,S.Fan,.72f*power,.32f,1.44f);
                            break;
                        case S.Rise:
                            for(int i=1;i<tier;i++) Emit(s,S.Rise,.64f*power,.105f*i,.97f,offset:s.dir*(i*1.61f));
                            if(tier==3) for(int i=-1;i<=1;i+=2) Emit(s,S.Rise,.54f*power,.19f,.8f,offset:axis*(i*1.58f));
                            break;
                        case S.Fall: Rain(s,tier==2?2:5,.12f,1.7f,.44f*power); break;
                        case S.Collapse:
                            for(int i=1;i<tier;i++) Emit(s,S.Collapse,.61f*power,.23f*i,1+.14f*i);
                            break;
                    }
                    break;
            }
        }

        void Rain(DojoSpellCast s,int count,float time,float radius,float power)
        {
            var side=Vector3.Cross(Vector3.up,s.dir);
            for(int i=0;i<count;i++)
            {
                float angle=2*PI*i/count;
                Emit(s,S.Fall,power,time+.084f*i,.64f,offset:(side*Cos(angle)+s.dir*Sin(angle))*radius);
            }
        }

        void Emit(DojoSpellCast s,S kind,float power,float delay,float size,
            float angle=0,Vector3 offset=default,bool burst=false)
        {
            s.kind=kind;
            s.burst=burst;
            s.age-=delay;
            s.scale*=size;
            if(angle!=0) s.dir=Quaternion.AngleAxis(angle,Vector3.up)*s.dir;
            if((int)kind>=(int)S.Rise)
            {
                s.center+=offset;
                if(!targets.Clear(s.origin,s.center)) return;
            }
            int damage;
            switch(kind)
            {
                case S.Bolt:
                    damage=35; s.reach=12; s.radius=.3f*s.scale; s.delay=.51f; break;
                case S.Fan:
                    damage=31; s.reach=5.3f*Sqrt(s.scale); s.delay=.36f;
                    s.arc=Min(1.52f,.94f*Sqrt(s.scale)); s.radius=.25f*s.scale; break;
                case S.Rise:
                    damage=39; s.radius=1.68f*s.scale; s.delay=.12f; break;
                case S.Fall:
                    damage=52; s.radius=2.06f*s.scale; s.delay=.23f; break;
                default:
                    damage=46; s.radius=2.54f*s.scale; s.delay=.31f; break;
            }
            s.damage=Max(1,RoundToInt(damage*power));
            spells.Add(s);
        }
    }
}
