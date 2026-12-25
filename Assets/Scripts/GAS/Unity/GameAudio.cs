using System;
using UnityEngine;
namespace RogueLike25D.GAS
{
    public enum CombatSound {Iaido,Arc,Whirlwind,Dash,Ultimate,Hit,Hurt,Death,MachineGun,Shotgun}
    // Original Sound assets are locally packaged. Missing clips remain safe to skip.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    [DefaultExecutionOrder(180)]
    public sealed class GameAudio:MonoBehaviour
    {
        private static GameAudio instance;private int variation;
        private readonly AudioClip[] clips=new AudioClip[10];private readonly AudioSource[] voices=new AudioSource[12];
        private readonly double[] next=new double[10];private readonly AudioSource[] music=new AudioSource[2];
        private readonly int[] played=new int[10];
        public int PlayedCueCount(CombatSound sound)=>played[(int)sound];
        public AudioClip ClipFor(CombatSound sound)=>clips[(int)sound];
        private AudioClip track;private float sfxVolume=.65f,musicVolume=.16f;private double cycle;private bool fading;private int active;
        public bool ClipsReady{get;private set;}
        public int VoiceLimit=>voices.Length;
        public int Requests{get;private set;}
        public int PlayedCues{get;private set;}
        public int MusicTransitions{get;private set;}
        public bool MusicPlaying=>(music[0]&&music[0].isPlaying)||(music[1]&&music[1].isPlaying);
        public static GameAudio Current=>instance;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void ResetStatics(){instance=null;}
        public static void Ensure(){if(!instance)new GameObject("Game Audio").AddComponent<GameAudio>();}
        private void Awake()
        {
            if(instance&&instance!=this){Destroy(gameObject);return;}instance=this;
            string[] names={"iaido","arc","whirlwind","dash","ultimate","hit","hurt","death","machine-gun","shotgun"};ClipsReady=true;
            for(int i=0;i<clips.Length;i++){clips[i]=Resources.Load<AudioClip>("Audio/Combat/"+names[i]);ClipsReady&=clips[i];}
            for(int i=0;i<voices.Length;i++){var voiceObject=new GameObject("SFX voice "+i);voiceObject.transform.SetParent(transform,false);voices[i]=voiceObject.AddComponent<AudioSource>();voices[i].playOnAwake=false;voices[i].spatialBlend=.25f;voices[i].minDistance=3;voices[i].maxDistance=20;voices[i].dopplerLevel=0;voices[i].rolloffMode=AudioRolloffMode.Linear;}
            track=Resources.Load<AudioClip>("Audio/ForestBgm");ClipsReady&=track;
            for(int i=0;i<2;i++){music[i]=gameObject.AddComponent<AudioSource>();music[i].playOnAwake=false;music[i].spatialBlend=0;music[i].clip=track;music[i].volume=0;}
            if(track){music[0].volume=musicVolume;music[0].Play();cycle=AudioSettings.dspTime;}
            var cam=Camera.main;if(cam&&!UnityEngine.Object.FindAnyObjectByType<AudioListener>())cam.gameObject.AddComponent<AudioListener>();
        }
        public static bool Play(CombatSound sound,Vector3 position,float strength=1)
        {
            if(!instance)return false;return instance.PlayCue(sound,position,strength);
        }
        private bool PlayCue(CombatSound sound,Vector3 position,float strength)
        {
            Requests++;int index=(int)sound;if(index<0||index>=clips.Length||!clips[index]||PlayerProgression.ChoiceOpen)return false;
            double now=AudioSettings.dspTime;if(now<next[index])return false;next[index]=now+(sound==CombatSound.Hit?.065:.035);
            AudioSource voice=null;foreach(var candidate in voices)if(!candidate.isPlaying){voice=candidate;break;}if(!voice)return false;
            voice.transform.position=position;voice.clip=clips[index];voice.pitch=(sound==CombatSound.MachineGun?1.05f:sound==CombatSound.Shotgun?.9f:1)+Mathf.Sin(++variation*2.4f)*(sound==CombatSound.MachineGun||sound==CombatSound.Shotgun?.025f:.04f);voice.volume=sfxVolume*Mathf.Clamp(strength,.1f,1);voice.Play();PlayedCues++;played[index]++;return true;
        }
        public void SetVolumes(float musicLevel,float effectsLevel){musicVolume=Mathf.Clamp01(musicLevel);sfxVolume=Mathf.Clamp01(effectsLevel);}
        private void Update()
        {
            if(!track||track.length<4)return;double now=AudioSettings.dspTime;float cross=Mathf.Min(2,track.length*.1f);
            float elapsed=(float)(now-cycle);int other=1-active;
            if(!fading&&elapsed>=track.length-cross){fading=true;music[other].volume=0;music[other].Play();}
            float mix=fading?Mathf.Clamp01((elapsed-(track.length-cross))/cross):0;float duck=PlayerProgression.ChoiceOpen?.35f:1;
            music[active].volume=musicVolume*duck*Mathf.Sqrt(1-mix);music[other].volume=musicVolume*duck*Mathf.Sqrt(mix);
            if(fading&&mix>=1){music[active].Stop();active=other;cycle=now-cross;fading=false;MusicTransitions++;}
        }
        private void OnDestroy(){if(instance==this)instance=null;}
    }
}