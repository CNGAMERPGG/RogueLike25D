using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RogueLike25D.Rooms
{
    // Short filtered noise bursts for flagstones, a longer band-limited loop for the abyss.
    // Separate random streams keep the map seed independent of sound and player movement.
    internal sealed class EclipseSound
    {
        const int Rate=22050;
        readonly AudioSource wind, boots;
        enum Surface { Stone, Carpet, Stair }
        readonly AudioClip[,] taps=new AudioClip[3,2];
        public Vector2 Levels { get; private set; }

        public EclipseSound(GameObject host,List<Object> owned)
        {
            wind=host.AddComponent<AudioSource>();
            boots=host.AddComponent<AudioSource>();
            wind.playOnAwake=boots.playOnAwake=false;
            wind.loop=true;
            wind.volume=0;
            wind.clip=Generate("Sanctuary draft",8*Rate,0);
            owned.Add(wind.clip);
            foreach(Surface surface in Enum.GetValues(typeof(Surface)))
            for(int i=0;i<2;i++)
            {
                var clip=Generate(surface+" step "+i,Rate/5,i+1,surface);
                taps[(int)surface,i]=clip;
                owned.Add(clip);
            }
        }

        static AudioClip Generate(string label,int length,int variant,Surface surface=Surface.Stone)
        {
            var samples=new float[length];
            var random=new System.Random(301+variant);
            float low=0,high=0;
            for(int i=0;i<length;i++)
            {
                float t=(float)i/Rate;
                float n=(float)random.NextDouble()*2-1;
                high+=(n-high)*(variant==0 ? .15f : .64f);
                low+=(n-low)*.036f;
                if(variant==0)
                {
                    float phase=2*Mathf.PI*t/8;
                    samples[i]=(high-low)*(.43f+.11f*Mathf.Sin(phase)+.06f*Mathf.Sin(3*phase));
                }
                else
                {
                    float thud=Mathf.Sin((790+variant*68)*t)*Mathf.Exp(-48*t);
                    float grain=(high-low)*Mathf.Exp(-82*t);
                    float hit=.58f*thud+.43f*grain;
                    if(surface==Surface.Carpet)
                        hit=.26f*thud*Mathf.Exp(-32*t)+.34f*low*Mathf.Exp(-22*t);
                    else if(surface==Surface.Stair)
                        hit+=.17f*Mathf.Sin(2280*t)*Mathf.Exp(-27*t);
                    samples[i]=hit*Mathf.Min(1,t*950);
                    if(surface!=Surface.Carpet && i>=2600) samples[i]+=.14f*samples[i-2600];
                    if(surface==Surface.Stair && i>=1400) samples[i]+=.25f*samples[i-1400];
                    samples[i]*=Mathf.Clamp01((length-i-1)/140f);
                }
            }
            // Blend the final second into the first for a continuous, click-free loop.
            int start=variant==0 ? Rate : 0;
            for(int i=0;i<start;i++)
                samples[length-start+i]=Mathf.Lerp(samples[length-start+i],samples[i],(float)i/start);
            var clip=AudioClip.Create(label,length-start,1,Rate,false);
            clip.SetData(new ArraySegment<float>(samples,start,length-start).ToArray(),0);
            return clip;
        }

        public void Configure(Vector2 levels)
        {
            Levels=levels;
            if(levels.x<=0) wind.Stop();
            else if(!wind.isPlaying) wind.Play();
            boots.volume=levels.y;
            if(levels.y<=0) boots.Stop();
        }

        public void ResetStep()
        {
            boots.Stop();
            boots.clip=null;
        }

        public void Tick(Vector2 feet,EclipseGrid grid,int foot,bool carpet)
        {
            float rim=1-Vector2.Distance(feet,grid.Clamp(feet,170))/110;
            wind.volume=Levels.x*Mathf.Lerp(1,.46f,Mathf.Clamp01(rim));
            if(foot<0 || Levels.y<=0) return;
            float depth=grid.Progress(feet);
            var surface=carpet ? Surface.Carpet :
                depth>0 && depth<EclipseGrid.Steps*.5f ? Surface.Stair : Surface.Stone;
            boots.clip=taps[(int)surface,foot];
            boots.Play();
        }
    }
}
