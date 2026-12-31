using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    // Pure lookup data. Neither delayed strikes nor waves read the current equipment.
    internal sealed class DojoWeaponKit
    {
#pragma warning disable 0649
        [Serializable] sealed class Data
        {
            public Rig rig;
            public Sound[] sounds;
            public Attack[] attacks;
        }

        [Serializable] internal sealed class Rig
        {
            public string name, model, edge, shader;
            public string[] packs;
            public Vector3 tip;
            public bool Matches(Rig other) => ReferenceEquals(this,other) ||
                model==other.model && edge==other.edge && shader==other.shader && tip.Equals(other.tip) &&
                name==other.name && System.Linq.Enumerable.SequenceEqual(packs,other.packs);
        }

        [Serializable] sealed class Sound { public string cue, path; }

        // A beat override is 1-based. A zero 'from' rank means all ranks.
        [Serializable] internal sealed class Beat { public int beat, from; public bool onward; public float angle; }

        [Serializable] internal sealed class Attack
        {
            public string key, fx, sound, lane, release;
            public bool upper, down, heavy, invert, descending, radial, lastFan, landing, tip, point;
            public float[] fan;
            public Beat[] beats;
            public float offset, reach, center, damage, travel;
            public int flightRank;

            // 'fan' absent uses the clip's baked angle, including for dual strikes.
            public float Angle(DojoActor.Move move,int rank,int index)
            {
                if(lastFan && index!=move.cuts.Length-1) return 0;
                if(Lands(move,index)) return 360;
                if(beats!=null)
                    foreach(var row in beats)
                        if((row.beat==index+1 || row.onward && row.beat<=index+1) && rank>=row.from) return row.angle;
                if(fan==null || fan.Length==0) return move.angle;
                return fan.Length==1 ? fan[0] : fan[Mathf.Clamp(rank,1,DojoSlot.MaxRank)-1];
            }
            public bool Lands(DojoActor.Move move,int index) => landing &&
                (move.motion=="jump" || DojoMotion.Motion(move.id)=="jump") && index==move.cuts.Length-1;

            public float Center => center>0 ? center : 1.42f;
            public float Range(DojoActor.Move move) =>
                (reach>0 ? reach : radial ? 1.2f : 2.05f)*(radial ? move.radius : Mathf.Max(1,move.reach));
            public float Travel => travel>0 ? travel : 1;
            public float Damage => damage>0 ? damage : 1;
            public string FX => string.IsNullOrEmpty(fx) ? key : fx;
            public string Swing(int rank) => !string.IsNullOrEmpty(sound) ? sound : rank>=3 ? "spin" : "slash";
            public bool Flight(int rank) => flightRank>0 && rank>=flightRank;
        }
#pragma warning restore 0649

        readonly Dictionary<string,Attack> attacks=new();
        readonly Dictionary<string,AudioClip> audio=new();
        internal Rig Model { get; }
        // An individual baked clip may override its family, e.g. the final jumping cut.
        internal Attack For(DojoActor.Move move)
        {
            if(move.id!=null && attacks.TryGetValue(move.id,out var clip)) return clip;
            return move.key!=null && attacks.TryGetValue(move.key,out var row) ? row : attacks["default"];
        }
        internal void ValidateAttacks(HashSet<string> keys)
        {
            foreach(var key in attacks.Keys)
                Require(key=="default" || keys.Contains(key),"unknown strike "+key);
        }
        internal AudioClip SoundFor(string cue) => audio.TryGetValue(cue,out var clip) ? clip : null;

        internal static DojoWeaponKit Load(string path)
        {
            var asset=Resources.Load<TextAsset>(path);
            if(!asset) throw new ArgumentException("Missing weapon kit: "+path);
            return FromJson(asset.text);
        }
        internal static DojoWeaponKit FromJson(string json) => new(JsonUtility.FromJson<Data>(json));

        static bool Valid(float x) => float.IsFinite(x) && x>=0;
        static bool Angle(float x) => Valid(x) && x<=360;
        static void Require(bool ok,string field)
        {
            if(!ok) throw new ArgumentException("[DojoWeaponKit] Invalid "+field);
        }

        DojoWeaponKit(Data data)
        {
            Model=data?.rig;
            Require(Model!=null && !string.IsNullOrWhiteSpace(Model.model) && !string.IsNullOrWhiteSpace(Model.edge)
                && !string.IsNullOrWhiteSpace(Model.shader) && float.IsFinite(Model.tip.sqrMagnitude)
                && Model.tip.sqrMagnitude>0,"rig");
            Model.packs??=Array.Empty<string>();
            var paths=new HashSet<string>{Model.model};
            foreach(string path in Model.packs)
                Require(!string.IsNullOrWhiteSpace(path) && paths.Add(path),"animation pack "+path);
            foreach(var s in data.sounds ?? Array.Empty<Sound>())
            {
                Require(!string.IsNullOrWhiteSpace(s?.cue) && !string.IsNullOrWhiteSpace(s.path),"sound");
                var clip=Resources.Load<AudioClip>(s.path);
                Require(clip && audio.TryAdd(s.cue,clip),"sound "+s.cue+" at "+s.path);
            }
            foreach(var a in data.attacks ?? Array.Empty<Attack>())
            {
                Require(!string.IsNullOrWhiteSpace(a?.key) && attacks.TryAdd(a.key,a),"attack key "+a?.key);
                Require(Valid(a.reach) && Valid(a.center) && Valid(a.damage) && Valid(a.travel) &&
                    float.IsFinite(a.offset) && a.flightRank>=0 && a.flightRank<=DojoSlot.MaxRank,a.key+" scales");
                Require(string.IsNullOrEmpty(a.lane) || a.lane is "path" or "blade" or "sweep" or "thrust",a.key+" lane");
                Require(string.IsNullOrEmpty(a.release) || a.release is "return" or "dive" or "hover",a.key+" release");
                Require(string.IsNullOrEmpty(a.sound) || audio.ContainsKey(a.sound),a.key+" sound");
                Require(a.fan==null || (a.fan.Length is 0 or 1 or DojoSlot.MaxRank && Array.TrueForAll(a.fan,Angle)),a.key+" fan");
                var seen=new HashSet<int>();
                foreach(var row in a.beats ?? Array.Empty<Beat>())
                    Require(row!=null && row.beat>0 && seen.Add(row.beat) && row.from>=0 &&
                        row.from<=DojoSlot.MaxRank && Angle(row.angle),a.key+" beats");
            }
            Require(attacks.ContainsKey("default"),"default attack");
        }
    }
}
