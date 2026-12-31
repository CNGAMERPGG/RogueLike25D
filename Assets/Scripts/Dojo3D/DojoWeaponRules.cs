using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    // JSON is parsed once. No mutable inventory, actor or screen state in a rule set.
    internal sealed class DojoWeaponRules
    {
#pragma warning disable 0649
        [Serializable] sealed class Config
        {
            public string id, transitions, elementPolicy, kit, controller;
            public Binding[] clips;
            public string[] ranked, elementOrder;
            public bool preferFirstAction;
            public float powerPerSpare;
            public WaveRow[] waves;
            public RouteRow[] waveRoutes;
            public ArtRow[] elementArts;
            public Recipe[] recipes;
            public Pair[] pairs;
        }
        [Serializable] sealed class Binding { public string action, clip; }
        [Serializable] sealed class WaveRow
        {
            public string action, shape;
            public float size;
        }
        [Serializable] sealed class ArtRow
        {
            public string action, motion, element, art;
            public bool fusion;
        }
        [Serializable] sealed class RouteRow
        {
            public string action, motion, route;
        }
        // left wins ties independently of drag order. Each dominant action
        // has its own baked timing, even when a rank shares its clip's pose.
        [Serializable] internal sealed class Pair
        {
            public string id, left, right, template, label;

            internal bool Contains(string action) => action == left || action == right;

            internal string Clip(string dominant, int rank, Recipe movement = null)
            {
                string clip = string.IsNullOrEmpty(template)
                    ? id + char.ToUpperInvariant(dominant[0]) + dominant.Substring(1) + rank
                    : template.Replace("{action}",dominant).Replace("{rank}",rank.ToString());
                return movement == null ? clip : movement.pairClip.Replace("{pair}", clip);
            }
        }
        [Serializable] internal sealed class Recipe
        {
            public string id, result, clip, pairClip;
            public bool SupportsPairs => !string.IsNullOrEmpty(pairClip);
            public string[] needs;
            public int priority, fixedRank, grantWave;
            public float damageBonus;
            [NonSerialized] public Dictionary<string,int> counts;
            public int Score => needs.Length * 100 + priority;
        }
#pragma warning restore 0649

        static DojoWeaponRules katana;
        internal static DojoWeaponRules Default => katana ??= Load("DojoRules/Katana");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ClearCache() => katana = null;

        readonly Config config;
        readonly Dictionary<string,string> clips = new();
        DojoWeaponKit kit;
        // Older rules omitted a rig and referenced the original baked clips.
        internal DojoWeaponKit Kit => kit ??= DojoWeaponKit.Load(
            string.IsNullOrEmpty(config.kit) ? "DojoRules/KatanaKit" : config.kit);
        readonly Dictionary<(string, string), Pair> pairs = new();
        readonly Dictionary<(string,string),DojoArtSpec> arts = new();
        internal DojoArtSpec ArtFor(DojoActor.Move move, in DojoAffixes mods)
        {
            if (mods.infusion.Count==0 || !arts.TryGetValue((move.key,move.motion ?? ""),out var spec))
                return default;
            for (int i=0;i<mods.infusion.Count;i++)
                if (mods.infusion.At(i)==spec.element && mods.infusion.RankAt(i)>=2)
                    return new DojoArtSpec(spec.art,spec.element,spec.fused && mods.wave>0);
            return default;
        }

        readonly Dictionary<(string action,string motion),DojoWaveRoute> routes = new();
        readonly Dictionary<string,(DojoWave shape,float size)> waves = new();
        internal string Id => config.id;
        internal bool Wand => config.controller == "wand";
        internal DojoTransitionRules Transitions { get; }
        internal float PowerPerSpare => config.powerPerSpare;
        internal bool DominantOnly => config.elementPolicy == "dominant";
        internal IReadOnlyList<string> ElementOrder => config.elementOrder;

        internal static DojoWeaponRules Load(string path)
        {
            var text = Resources.Load<TextAsset>(path);
            if (!text) throw new ArgumentException("Missing dojo weapon rules: " + path);
            return FromJson(text.text);
        }

        internal static DojoWeaponRules FromJson(string json, DojoWeaponKit resources = null) =>
            new DojoWeaponRules(JsonUtility.FromJson<Config>(json)) { kit=resources };

        static void Require(bool ok, string detail)
        {
            if (!ok) throw new ArgumentException("[DojoWeaponRules] " + detail);
        }

        DojoWeaponRules(Config c)
        {
            Require(c != null && !string.IsNullOrWhiteSpace(c.id) && !string.IsNullOrWhiteSpace(c.transitions),
                "id and transitions are required");
            config = c;
            Require(string.IsNullOrEmpty(c.controller) || Wand,c.id + " unknown controller");
            Require(c.powerPerSpare >= 0 && float.IsFinite(c.powerPerSpare), c.id + " powerPerSpare");
            Require(c.elementPolicy is "ordered" or "dominant", c.id + " elementPolicy");
            Require(c.elementOrder != null && c.ranked != null && c.recipes != null && c.waves != null,
                c.id + " incomplete profile");
            DojoElement seen = DojoElement.None;
            foreach (var key in c.elementOrder)
            {
                var e = DojoTerms.ElementOf(key);
                Require(e != DojoElement.None && (seen & e) == 0, c.id + " elementOrder: " + key);
                seen |= e;
            }
            Require(seen == (DojoElement.Fire | DojoElement.Frost | DojoElement.Thunder | DojoElement.Wind),
                c.id + " incomplete elementOrder");
            var ranked = new HashSet<string>();
            foreach (string key in c.ranked)
                Require(DojoTerms.Basic(key) && ranked.Add(key), c.id + " invalid or repeated ranked key: " + key);
            foreach (var bind in c.clips ?? Array.Empty<Binding>())
                Require(bind!=null && (Wand ? DojoTerms.Basic(bind.action) : DojoTerms.Strike(bind.action)) && !string.IsNullOrWhiteSpace(bind.clip)
                    && clips.TryAdd(bind.action,bind.clip),c.id+" invalid or duplicate clip binding: "+bind?.action);
            Transitions = DojoTransitionRules.Load(c.transitions);
            var ids = new HashSet<string>();
            foreach (var pair in c.pairs ?? Array.Empty<Pair>())
            {
                Require(!string.IsNullOrWhiteSpace(pair?.id) && pair.id.Length>1 &&
                    pair.id[0]>='a' && pair.id[0]<='z' &&
                    pair.id!="empty" && !DojoTerms.Known(pair.id) && !Transitions.IsDrawKey(pair.id) && ids.Add(pair.id),
                    c.id + " invalid or duplicate attack pair id: " + pair?.id);
                Require(DojoTerms.Strike(pair.left) && DojoTerms.Strike(pair.right) && pair.left != pair.right,
                    c.id + "/" + pair.id + " requires two distinct attacks");
                if (Wand) Require(!string.IsNullOrWhiteSpace(pair.label) && DojoWandCast.Known(pair.id),
                    c.id + "/" + pair.id + " unknown wand combination");
                Require(pairs.TryAdd((pair.left, pair.right), pair) && pairs.TryAdd((pair.right, pair.left), pair),
                    c.id + "/" + pair.id + " duplicate attack combination");
            }
            foreach (var row in c.waves)
            {
                Require(row != null && !string.IsNullOrEmpty(row.action) && !waves.ContainsKey(row.action)
                    && float.IsFinite(row.size) && row.size > 0, c.id + " invalid wave");
                Require(row.action == "default" || DojoTerms.Strike(row.action) || ids.Contains(row.action)
                    || Transitions.IsDrawKey(row.action),
                    c.id + " unknown wave action: " + row.action);
                Require(Enum.TryParse<DojoWave>(row.shape, out var shape) && Enum.IsDefined(typeof(DojoWave), shape)
                    && shape.ToString() == row.shape,
                    c.id + " wave shape: " + row.shape);
                waves.Add(row.action,(shape,row.size));
            }
            Require(waves.ContainsKey("default"), c.id + " needs a default wave");
            var used = new HashSet<DojoWaveRoute>();
            foreach (var row in c.waveRoutes ?? Array.Empty<RouteRow>())
            {
                Require(row != null && !string.IsNullOrEmpty(row.action) &&
                    (DojoTerms.Strike(row.action) || ids.Contains(row.action) || Transitions.IsDrawKey(row.action))
                    && (string.IsNullOrEmpty(row.motion) || row.motion is "dash" or "jump"),
                    c.id + " invalid wave route binding");
                Require(Enum.TryParse<DojoWaveRoute>(row.route, out var route) && route != DojoWaveRoute.Generic &&
                    route.ToString() == row.route && Enum.IsDefined(typeof(DojoWaveRoute),route) && used.Add(route)
                    && routes.TryAdd((row.action,row.motion ?? ""),route), c.id + " invalid or duplicate wave route: " + row.route);
            }
            foreach (var row in c.elementArts ?? Array.Empty<ArtRow>())
            {
                Require(row!=null && !string.IsNullOrEmpty(row.action) && !string.IsNullOrEmpty(row.element)
                    && (DojoTerms.Strike(row.action) || ids.Contains(row.action) || Transitions.IsDrawKey(row.action))
                    && (string.IsNullOrEmpty(row.motion) || row.motion is "jump" or "dash"), c.id+" invalid element art");
                var element=DojoTerms.ElementOf(row.element);
                Require(Enum.TryParse<DojoArt>(row.art,out var art) && art!=DojoArt.None &&
                    art.ToString()==row.art && Enum.IsDefined(typeof(DojoArt),art) && element!=DojoElement.None &&
                    (!row.fusion || DojoArtSpec.Supports(art) && RouteFor(row.action,row.motion)!=DojoWaveRoute.Generic)
                    && arts.TryAdd((row.action,row.motion ?? ""),new DojoArtSpec(art,element,row.fusion)),
                    c.id+" invalid or duplicate element art: "+row.art);
            }
            foreach (var recipe in c.recipes)
            {
                Require(recipe != null && !string.IsNullOrWhiteSpace(recipe.id) && ids.Add(recipe.id),
                    c.id + " invalid or duplicate recipe id");
                string tag = c.id + "/" + recipe.id;
                Require(recipe.needs != null && recipe.needs.Length > 0 && recipe.priority is >= 0 and < 100
                    && recipe.fixedRank is >= 0 and <= DojoSlot.MaxRank && recipe.grantWave is >= 0 and <= DojoSlot.MaxRank
                    && float.IsFinite(recipe.damageBonus) && recipe.damageBonus >= 0, tag + " invalid cost or bonus");
                recipe.counts = new Dictionary<string,int>();
                foreach (string key in recipe.needs)
                {
                    Require(DojoTerms.Known(key), tag + " unknown term " + key);
                    recipe.counts.TryGetValue(key, out int n);
                    Require(n < DojoSlot.MaxRank, tag + " impossible rank for " + key);
                    recipe.counts[key] = n + 1;
                }
                string main = DojoMotion.Main(recipe.result);
                string motion = DojoMotion.Motion(recipe.result);
                Require(main != null && DojoTerms.Basic(main) && recipe.counts.ContainsKey(main)
                    && (motion == null || recipe.counts.ContainsKey(motion)), tag + " invalid result " + recipe.result);
                // Only simple movement wrappers may reuse a paired attack.
                // A fixed rank or extra cost would change its dominant timing or spend a copy twice.
                if (recipe.SupportsPairs)
                    Require(motion != null && DojoTerms.Strike(main) && recipe.fixedRank == 0 &&
                        recipe.needs.Length == 2 && recipe.pairClip.Contains("{pair}") &&
                        c.pairs != null && Array.Exists(c.pairs, p => p.Contains(main)), tag + " invalid pairClip");
            }
        }

        internal DojoWaveRoute RouteFor(string action, string motion) =>
            routes.TryGetValue((action,motion ?? ""),out var route) ? route : DojoWaveRoute.Generic;

        internal (DojoWave shape,float size) WaveFor(string action) =>
            waves.TryGetValue(action,out var wave) ? wave : waves["default"];

        internal string Clip(string id, int rank, Recipe rule = null) =>
            !string.IsNullOrEmpty(rule?.clip) ? rule.clip.Replace("{rank}",rank.ToString()) :
            clips.TryGetValue(id,out var template) ? Wand && DojoTerms.Strike(id)
                ? WandClip(template,Transitions.Tier(rank)) : template.Replace("{rank}",rank.ToString()) :
            Array.IndexOf(config.ranked,id) >= 0 ? id + rank : id;

        internal string WandKey(string id) => clips[id];
        static string WandClip(string key,int tier) => tier <= 1 ? key : key + tier;

        internal static string AirClip(string clip) => "air" + char.ToUpperInvariant(clip[0]) + clip.Substring(1);

        internal void ValidateClips(Func<string,bool> contains,Func<string,bool> strike = null)
        {
            strike ??= contains;
            var system = Wand ? new[]{"idle","walk","run","hover","land","dash","hurt","airHurt","airCharge","airShield"}
                : new[]{"idle","run","miss","perfect","airJump","dashLink"};
            foreach(var name in system)
                Require(contains(name),Id+" missing system clip "+name);
            Transitions.ValidateDrawClips(strike);
            foreach (string id in DojoTerms.Actions)
            {
                for (int n = 1; n <= DojoSlot.MaxRank; n++)
                {
                    string clip = Clip(id,n);
                    Require(DojoTerms.Strike(id) ? strike(clip) : contains(clip), Id + " missing or incompatible clip " + clip);
                    if(Wand && DojoTerms.Strike(id))
                        Require(strike(AirClip(clip)), Id + " missing air cast " + clip);
                }
            }
            foreach (var pair in config.pairs ?? Array.Empty<Pair>())
                foreach (string dominant in new[] { pair.left, pair.right })
                    for (int n = 1; n <= DojoSlot.MaxRank; n++)
                    {
                        // Wand pairs use the dominant gesture. The secondary
                        // action changes the spell pattern, not the clip ID.
                        string clip = Wand ? Clip(dominant,n) : pair.Clip(dominant, n);
                        Require(strike(clip), Id + "/" + pair.id + " missing clip " + clip);
                    }
            foreach (var rule in config.recipes)
            {
                string main = DojoMotion.Main(rule.result);
                int start = rule.fixedRank > 0 ? rule.fixedRank : rule.counts[main];
                int end = rule.fixedRank > 0 ? rule.fixedRank : DojoSlot.MaxRank;
                for (int n = start; n <= end; n++)
                {
                    string clip = Clip(rule.result,n,rule);
                    Require(DojoTerms.Strike(main) ? strike(clip) : contains(clip), Id + "/" + rule.id + " missing clip " + clip);
                    if (!rule.SupportsPairs) continue;
                    foreach (var pair in config.pairs)
                    {
                        if (!pair.Contains(main)) continue;
                        string moving = pair.Clip(main, n, rule);
                        Require(strike(moving), Id + "/" + rule.id + "/" + pair.id + " missing clip " + moving);
                    }
                }
            }
        }

        // Only the first authored strike can find a partner. A conflicting
        // second strike cannot form a pair of its own with a later row.
        internal Pair MatchPair(DojoRow[] rows, string firstStrike)
        {
            if (firstStrike == null || pairs.Count == 0) return null;
            foreach (var row in rows)
                if (pairs.TryGetValue((firstStrike, row.id), out var pair)) return pair;
            return null;
        }

        // Candidate ordering is stable. Katana keeps the first authored strike
        // and the first complete movement pair, including after a row reorder.
        internal Recipe Match(DojoRow[] rows, string firstStrike, bool movementOnly = false)
        {
            Recipe best = null;
            int bestLast = int.MaxValue, bestFirst = int.MaxValue;
            foreach (var r in config.recipes)
            {
                if (best != null && r.Score < best.Score) continue;
                if (movementOnly && DojoMotion.Motion(r.result) == null) continue;
                if ((movementOnly || config.preferFirstAction) && firstStrike != null &&
                    DojoMotion.Main(r.result) != firstStrike) continue;
                int first = rows.Length, last = -1, matched = 0;
                for (int i = 0; i < rows.Length; i++)
                {
                    if (!r.counts.TryGetValue(rows[i].id, out int count) || rows[i].rank < count) continue;
                    matched++;
                    first = Math.Min(first,i);
                    last = i;
                }
                if (matched != r.counts.Count) continue;
                if (best != null && r.Score == best.Score &&
                    (!config.preferFirstAction || last > bestLast || last == bestLast && first >= bestFirst)) continue;
                best = r;
                bestLast = last;
                bestFirst = first;
            }
            return best;
        }
    }

    // Adapter for the existing animation bake and pre-row saves only.
    internal static class DojoMotion
    {
        internal static string Motion(string id) => id?.Length == 2 ? id[0] switch
        {
            'J' => "jump", 'F' => "dash", _ => null
        } : null;
        internal static string Main(string id) => Motion(id) == null ? id : id[1] switch
            {
                'H' => "slash", 'R' => "reverse", 'U' => "rise", 'D' => "cleave",
                'P' => "thrust", 'C' => "charge", 'F' when id == "JF" => "dash", _ => null
            };
    }
}
