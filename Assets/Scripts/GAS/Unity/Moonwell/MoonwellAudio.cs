using System.Collections.Generic;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed class MoonwellAudio
    {
        internal readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();
        internal readonly Dictionary<string, float> played = new Dictionary<string, float>();
        AudioSource music, fx;
        internal bool Ready => music.clip && sounds.Count == 22 && sounds.ContainsKey("parry");

        internal MoonwellAudio(GameObject gameObject)
        {
            music = gameObject.AddComponent<AudioSource>(); music.volume = .24f; music.loop = true;
            music.clip = Resources.Load<AudioClip>("Moonwell/Audio/Moonwell"); music.Play();
            fx = gameObject.AddComponent<AudioSource>();
            foreach (var clip in Resources.LoadAll<AudioClip>("Moonwell/Audio"))
                if (clip != music.clip) sounds[clip.name] = clip;
        }

        internal void PlayCue(Cue cue)
        {
            string name = cue.Kind;
            if (name == "weight") return;
            if (name == "guard") name = "mark";
            if (name == "impact" || name == "nova") name = "ice";
            if (name == "sweep") name = "stab";
            if (name == "quake" || name == "rupture") name = "spin";
            if (name == "dash") name = "step";
            if (name == "cut" || name == "riposte") name = "slash";
            if (name == "pierce" || (name == "slash" && cue.Value == (int)Skill.Spear)) name = "stab";
            if (name == "slash" && cue.Value == (int)Skill.Hammer) name = "spin";
            if (name == "weaveSpin") name = "spin";
            if (name == "weaveFrost") name = "ice";
            if (name == "star") name = "ice";
            if (name == Cue.Area && cue.Source == Skill.Frost) name = FrostPresentation.Sound;
            if (name == "skill") name = "mark";
            if (name == "hook" || name == "wake" || name == "echoHit") name = "wave";
            if (name == "crack" || name == "breakGuard") name = "ice";
            Play(name);
        }

        internal void Play(string key)
        {
            if (!sounds.TryGetValue(key, out var clip)) return;
            if (played.TryGetValue(key, out var when) && Time.unscaledTime - when < .09f) return;
            played[key] = Time.unscaledTime;
            bool quiet = key == "hit" || key == "warn" || key == "step";
            fx.PlayOneShot(clip, key == "parry" ? .84f : quiet ? .32f : .56f);
        }
    }
}
