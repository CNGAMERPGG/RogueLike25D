using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using E = Moonwell.Dojo3D.DojoElement;

namespace Moonwell.Dojo3D
{
    public sealed partial class MoonDojo
    {
        // Visual companions have their own lifetime. A bolt can be consumed in
        // the same tick it was cast. Neither a miss nor changing slots should
        // delete its art or transfer a companion to the next projectile.
        const float SpiritDuration=.74f;
        const int MaxSpirits=3;
        struct SpiritPulse
        {
            public E element;
            public Vector3 tip, target, dir;
            public float age, scale;
        }
        readonly List<SpiritPulse> spirits=new(MaxSpirits);
        internal int SpiritCount => spirits.Count;
        internal E LatestSpirit => spirits.Count==0 ? E.None : spirits[^1].element;

        void SummonSpirit(in DojoSpellCast lead, Vector3 target)
        {
            if(spirits.Count==MaxSpirits) spirits.RemoveAt(0);
            spirits.Add(new SpiritPulse {
                element=lead.Element, tip=lead.tip, target=target, dir=lead.dir,
                scale=Clamp(1+.18f*(lead.scale-1),1,1.35f)
            });
        }

        void DrawSpirits()
        {
            for(int i=spirits.Count-1;i>=0;i--)
            {
                var p=spirits[i];
                float phase=Clamp01(p.age/SpiritDuration);
                fx.Spirit(p.element,p.tip,p.target,p.dir,phase,p.scale);
                fx.SpiritWake(p.element,p.target,phase,p.scale);
            }
        }
    }

    internal sealed partial class DojoFX
    {
        // A brief scattering of fragments at the feet of the apparition.
        // Broken contours keep the landing readable as a visual accent,
        // not another damaging area after the actual spell has resolved.
        internal void SpiritWake(E e, Vector3 ground, float phase, float scale)
        {
            if(phase<.55f || phase>=1 || points.Count>22000) return;
            float t=(phase-.55f)/.45f;
            var hue=Pigment(e);
            int n=e==E.Wind?12:9;
            for(int i=0;i<n;i++)
            {
                float a=2*PI*i/n;
                float u=Clamp01(t*1.24f-.09f*(i%3));
                if(u<=0 || u>=1) continue;
                var ray=Radial(a+(e==E.Wind?u*1.25f:0));
                var tangent=Vector3.Cross(Y,ray);
                var foot=ground+Y*.12f+ray*(.23f+scale*(1.25f+.21f*(i%3))*u*(2-u));
                float tail=scale*(1-u);
                var p=foot+Y*(Sin(PI*u)*(.24f+.15f*(i%3)));
                switch(e)
                {
                    case E.Fire:
                        SegmentBand(foot,p+Y*(tail*.5f),cell*.82f, Tint(hue.dark,1-u));
                        Tile(p+dy,hue.mid,1,2);
                        Tile(p+dy*3+dx*(i%2==0?1:-1),hue.light);
                        break;
                    case E.Frost:
                        Splinter(foot,foot+(Y+ray*.33f)*(.42f+tail)*tail,.13f*tail,hue);
                        Tile(p+dy*2,hue.hot);
                        break;
                    case E.Thunder:
                        var kink=foot-ray*(.54f*tail)+tangent*(tail*.23f);
                        SegmentBand(kink,foot,.83f*cell,Tint(hue.mid,1-u));
                        SegmentBand(kink,kink-(ray+tangent)*(.29f*tail),cell*.57f,Tint(hue.light,1-u));
                        Tile(foot,hue.hot,1,2);
                        break;
                    case E.Wind:
                        SegmentBand(p-tangent*(.64f*tail),p,cell*.65f,Tint(hue.light,1-u));
                        Tile(p+dy,hue.mid,2);
                        Tile(p+dy*2+dx,Ink(0xCCFF78));
                        break;
                }
            }
        }
    }
}
