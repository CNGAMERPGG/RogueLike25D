using System;
using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.GAS
{
    // Original 30 Hz pixel layers, authored on a 384 x 216 stage.
    // Each layer = sheet, source x/y/w/h, destination x/y, measured from top left.
#pragma warning disable CS0649
    [Serializable] internal sealed class SwordFrame
    {
        public float x, y, j;
        public int[] cells;
    }
    [Serializable] internal sealed class SwordPart
    {
        public string name, kind;
        public int start, hit;
        public float tipX, tipY;
    }
    [Serializable] internal sealed class SwordClip
    {
        public string id, title;
        public SwordFrame[] frames;
        public SwordPart[] parts;
        public SwordPart Strike(int frame)
        {
            foreach (var part in parts) if (part.hit == frame) return part;
            throw new InvalidOperationException($"Missing contact {id} / {frame}");
        }
    }

    internal sealed class SwordAtlas : IDisposable
    {
        [Serializable] sealed class Manifest { public int pages; public SwordClip[] clips; }
        const string Path = "SwordDojo/";
        readonly Dictionary<string, SwordClip> motions = new Dictionary<string, SwordClip>();
        readonly Texture2D[] pages;
        internal readonly Texture2D Background, Dummy, Flash;

        internal SwordAtlas()
        {
            var source = Resources.Load<TextAsset>(Path + "library");
            if (!source) throw new InvalidOperationException("单手剑演武场动作库尚未导入");
            var data = JsonUtility.FromJson<Manifest>(source.text);
            Resources.UnloadAsset(source);
            foreach (var clip in data.clips) motions.Add(clip.id, clip);
            pages = new Texture2D[data.pages];
            Background = Load("stage");
            Dummy = Load("dummy");
            Flash = Load("dummyFlash");
        }

        static Texture2D Load(string file)
        {
            Texture2D image = Resources.Load<Texture2D>(Path + file);
            if (!image) throw new InvalidOperationException("Missing SwordDojo/" + file);
            return image;
        }

        internal SwordClip Get(string id) => motions[id];
        internal Texture2D Sheet(int n) => pages[n] ? pages[n] : (pages[n] = Load("sheet" + n));
        public void Dispose()
        {
            foreach (var texture in pages) if (texture) Resources.UnloadAsset(texture);
            foreach (var image in new[] { Background, Dummy, Flash }) if (image) Resources.UnloadAsset(image);
            motions.Clear();
        }

        internal void Check()
        {
            if (Background.width != 384 || Background.height != 216 || Dummy.width != Flash.width)
                throw new InvalidOperationException("Dojo art was rescaled");
            int frames = 0;
            foreach (var clip in motions.Values)
            foreach (var f in clip.frames)
            {
                if (f.cells.Length != 35) throw new InvalidOperationException(clip.id + " layers");
                frames++;
                for (int i = 0; i < 35; i += 7)
                {
                    int[] c = f.cells;
                    if (c[i] < 0) continue;
                    var tex = Sheet(c[i]);
                    if (tex.filterMode != FilterMode.Point || tex.mipmapCount != 1 || c[i+1]+c[i+3] > tex.width ||
                        c[i+2]+c[i+4] > tex.height || c[i+5]+c[i+3] > 384 || c[i+6]+c[i+4] > 216)
                        throw new InvalidOperationException(clip.id + " invalid atlas region");
                }
            }
            Debug.Log($"[DOJO] PASS {motions.Count} clips, {frames} frames, {pages.Length} sheets");
        }
    }
#pragma warning restore CS0649
}
