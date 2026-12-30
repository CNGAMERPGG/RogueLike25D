using System;
using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.GAS
{
    // Reuse only the move names, event timings and jump seams from the authored
    // sequence data. The actor is sampled independently in world space by SwordAvatar.
#pragma warning disable CS0649
    [Serializable] internal sealed class SwordFrame { public float j; }
    [Serializable] internal sealed class SwordPart
    {
        public string name, kind;
        public int start, hit;
    }
    [Serializable] internal sealed class SwordClip
    {
        public string id, title;
        public SwordFrame[] frames;
        public SwordPart[] parts;
    }
    internal sealed class SwordAtlas : IDisposable
    {
        [Serializable] sealed class Manifest { public SwordClip[] clips; }
        readonly Dictionary<string,SwordClip> motions=new Dictionary<string,SwordClip>();
        internal readonly Texture2D Dummy, Flash;
        internal SwordAtlas()
        {
            var source=Resources.Load<TextAsset>("SwordDojo/library");
            if (!source) throw new InvalidOperationException("Missing SwordDojo timing data");
            foreach(var clip in JsonUtility.FromJson<Manifest>(source.text).clips) motions.Add(clip.id,clip);
            Resources.UnloadAsset(source);
            Dummy=Resources.Load<Texture2D>("SwordDojo/dummy");
            Flash=Resources.Load<Texture2D>("SwordDojo/dummyFlash");
            if (!Dummy || !Flash || Dummy.width!=Flash.width) throw new InvalidOperationException("Missing training target");
        }
        internal SwordClip Get(string id) => motions[id];
        public void Dispose()
        {
            if (Dummy) Resources.UnloadAsset(Dummy);
            if (Flash) Resources.UnloadAsset(Flash);
            motions.Clear();
        }
    }
#pragma warning restore CS0649
}
