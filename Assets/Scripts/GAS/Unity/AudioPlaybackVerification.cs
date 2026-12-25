using System;
using System.Collections;
using UnityEngine;
namespace RogueLike25D.GAS
{
    public static class AudioPlaybackVerification
    {
        public static IEnumerator Run(AbilitySystemComponent actor,Action<bool,string> check)
        {
            var audio=GameAudio.Current;check(audio&&audio.ClipsReady,"all eight combat effects and BGM are packaged and ready");
            string[] names={"iaido","arc","whirlwind","dash","ultimate","hit","hurt","death"};bool pcm=true,shape=true,signal=true;
            foreach(var name in names)
            {
                var clip=Resources.Load<AudioClip>("Audio/Combat/"+name);if(!clip){pcm=shape=signal=false;continue;}
                pcm&=clip.loadType==AudioClipLoadType.DecompressOnLoad&&clip.channels==1;shape&=clip.length>.2f&&clip.length<2;
                var samples=new float[clip.samples*clip.channels];bool loaded=clip.GetData(samples,0);float peak=0;
                foreach(float v in samples){if(float.IsNaN(v)||float.IsInfinity(v)){signal=false;continue;}peak=Mathf.Max(peak,Mathf.Abs(v));}
                signal&=loaded&&peak>.1f&&peak<.99f;
            }
            check(pcm,"short combat effects decode immediately as mono PCM");check(shape,"trimmed effects retain natural tails without three-second playback gaps");check(signal,"every imported combat clip contains finite non-silent samples without clipping");
            var bgm=Resources.Load<AudioClip>("Audio/ForestBgm");check(bgm&&bgm.channels==2&&bgm.loadType==AudioClipLoadType.Streaming&&Mathf.Abs(bgm.length-60)<.1f,"60-second original stereo BGM streams instead of fully decoding into memory");
            check(audio&&audio.MusicPlaying,"BGM source is actually playing in standalone runtime");
            yield return new WaitForSecondsRealtime(.2f);int count=audio.PlayedCues;
            var state=UnityEngine.Random.state;float expected=UnityEngine.Random.value;UnityEngine.Random.state=state;
            bool played=GameAudio.Play(CombatSound.Iaido,actor.transform.position);float actual=UnityEngine.Random.value;UnityEngine.Random.state=state;
            check(played&&audio.PlayedCues==count+1,"one valid attack cue starts exactly one pooled voice");check(Mathf.Abs(expected-actual)<.0000001f,"sound pitch variation preserves the gameplay random stream");
            float maximum=0;var buffer=new float[256];
            for(int i=0;i<5;i++){yield return new WaitForSecondsRealtime(.025f);foreach(var source in audio.GetComponentsInChildren<AudioSource>())if(source.spatialBlend>.1f&&source.isPlaying){source.GetOutputData(buffer,0);foreach(var sample in buffer)maximum=Mathf.Max(maximum,Mathf.Abs(sample));}}
            check(maximum>.00001f,"playing attack voice produces non-zero audio output samples ("+maximum.ToString("F5")+")");
            yield return new WaitForSecondsRealtime(.1f);bool first=GameAudio.Play(CombatSound.Hit,actor.transform.position);bool second=GameAudio.Play(CombatSound.Hit,actor.transform.position);
            check(first&&!second,"simultaneous multi-target hits are throttled to prevent stacked impact spikes");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-presentation-verify-only")<0)
            {
                float deadline=Time.realtimeSinceStartup+62;
                while(audio.MusicTransitions==0&&Time.realtimeSinceStartup<deadline)yield return new WaitForSecondsRealtime(.25f);
                check(audio.MusicTransitions>0&&audio.MusicPlaying,"BGM passes a real end-to-start crossfade and continues playing");
            }
        }
    }
}