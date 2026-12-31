using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Moonwell.Dojo3D.DojoElements;

namespace Moonwell.Dojo3D
{
    // One instance per dummy lifetime. Delayed taps keep this identity, never
    // transferring to a replacement dummy which reused the same display index.
    internal sealed class DojoStatus
    {
        public const float MarkLife = 3, SunderLife = 4;
        public DojoElement mark;
        public int strength, sunder, burns, burnDamage;
        public float markTime, markScale, sunderTime, burnClock, locked, chill;
    }

    internal sealed class DojoReactions
    {
        struct Zone
        {
            public DojoElement pair;
            public Vector3 center, direction;
            public int power, ticks, target;
            public float scale, clock;
            public DojoStatus owner;
        }

        readonly List<Zone> zones = new List<Zone>(24);
        readonly DojoTargets targets;
        readonly DojoFX fx;
        public int Count { get; private set; }
        public DojoElement Last { get; private set; }
        public string Caption { get; private set; }
        float captionTime;

        public DojoReactions(DojoTargets targets, DojoFX fx)
        {
            this.targets = targets;
            this.fx = fx;
        }

        public void Reset()
        {
            zones.Clear();
            Count = 0;
            Last = DojoElement.None;
            Caption = null;
            captionTime = 0;
        }

        public void Step(float dt)
        {
            if (captionTime > 0 && (captionTime -= dt) <= 0) Caption = null;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!targets.CanHit(i)) continue;
                var s = targets.Status(i);
                s.sunderTime = Max(0, s.sunderTime-dt);
                s.locked = Max(0, s.locked-dt);
                s.chill = Max(0, s.chill-dt);
                if (s.markTime > 0 && (s.markTime -= dt) <= 0) s.mark = DojoElement.None;
                if (s.burns > 0 && (s.burnClock -= dt) <= 0)
                {
                    s.burns--;
                    s.burnClock += .4f;
                    Secondary(i, s.burnDamage, DojoElement.Fire);
                    fx.ElementHit(DojoElement.Fire, targets.Position(i), .45f);
                }
            }
            for (int i = zones.Count-1; i >= 0; i--)
            {
                Zone z = zones[i];
                if (!targets.CanHit(z.target) || z.owner != targets.Status(z.target))
                {
                    zones.RemoveAt(i);
                    continue;
                }
                z.clock -= dt;
                if (z.clock <= 0)
                {
                    z.ticks--;
                    z.clock += .375f;
                    Pulse(z, false);
                }
                if (z.ticks == 0) zones.RemoveAt(i);
                else zones[i] = z;
            }
        }

        // Melee, sword waves and future ranged hits enter here exactly once
        // per target. Derived damage terminates at DojoTargets.Hit.
        public void Apply(int target, Vector3 direction, int damage, DojoInfusion payload)
        {
            int i = 0;
            for (; i + 1 < payload.Count; i += 2)
                React(target, payload.At(i) | payload.At(i+1), payload.RankAt(i) + payload.RankAt(i+1),
                    damage, payload.Scale, direction);
            if (i >= payload.Count) return;
            var e = payload.At(i);
            int rank = payload.RankAt(i);
            var s = targets.Status(target);
            if (s.mark != DojoElement.None && s.mark != e)
            {
                var pair = s.mark | e;
                s.mark = DojoElement.None;
                s.markTime = 0;
                React(target, pair, rank + s.strength, damage, Max(payload.Scale, s.markScale), direction);
                return;
            }

            bool repeated = s.mark == e;
            s.mark = e;
            s.markTime = DojoStatus.MarkLife;
            s.strength = rank;
            s.markScale = payload.Scale;
            var center = targets.Position(target);
            fx.ElementHit(e, center, payload.Scale);
            if (targets.CanHit(target)) Single(target, e, rank, damage, direction, repeated);
            // The elemental splash uses the magic scale independently of blade reach.
            if (payload.Expansion == 0) return;
            float radius = 1.45f * payload.Scale;
            for (int k = 0; k < targets.Count; k++)
            {
                if (k == target || !targets.CanHit(k) || (targets.Position(k)-center).sqrMagnitude > radius*radius) continue;
                if (!targets.Clear(center,targets.Position(k))) continue;
                Secondary(k, RoundToInt(damage*.25f), e);
                Single(k, e, rank, damage/2, direction, false);
                fx.ElementHit(e, targets.Position(k), .5f);
            }
        }

        void Single(int i, DojoElement element, int rank, int damage, Vector3 direction, bool repeated)
        {
            var s = targets.Status(i);
            switch (element)
            {
                case DojoElement.Thunder:
                    s.locked = Max(s.locked, .12f + .045f * rank);
                    break;
                case DojoElement.Frost:
                    s.chill = 1.3f + .25f*rank;
                    if (repeated)
                    {
                        s.locked = .55f + .12f*rank;
                        Caption = "冻结";
                        captionTime = .85f;
                    }
                    break;
                case DojoElement.Fire:
                    if (s.burns <= 0) s.burnClock = .4f;
                    s.burns = Max(s.burns, 3 + rank);
                    s.burnDamage = Max(1, RoundToInt(damage * (.07f + .025f * rank)));
                    break;
                case DojoElement.Wind:
                    targets.Displace(i, direction * (.58f + .31f * rank));
                    break;
            }
        }

        void React(int target, DojoElement pair, int strength, int damage, float scale, Vector3 direction)
        {
            Count++;
            bool extra = captionTime > 1.04f && Last != pair;
            Caption = extra ? Name(Last) + "  ·  " + Name(pair) : Name(pair);
            captionTime = 1.15f;
            Last = pair;
            var z = new Zone
            {
                target = target, owner = targets.Status(target), center = targets.Position(target),
                pair = pair, direction = direction, scale = scale, power = Max(1, RoundToInt(damage * (.55f + .115f*strength))),
                clock = .375f, ticks = 3
            };
            fx.ElementHit(pair, z.center, z.scale);
            Pulse(z, true);
            if (pair != Blizzard && pair != Tornado && pair != Storm) return;
            // Refresh a lingering reaction from the same source rather than
            // stacking a new damage volume for every cut of a multi-hit clip.
            for (int j = 0; j < zones.Count; j++)
            {
                if (zones[j].owner != z.owner || zones[j].pair != pair) continue;
                zones[j] = z;
                return;
            }
            zones.Add(z);
        }

        void Pulse(Zone z, bool first)
        {
            bool storm = z.pair == Storm;
            float radius = (storm ? 6.1f : 2.4f) * z.scale;
            float factor = !first ? .28f : z.pair == Overload ? 1.28f :
                z.pair == Blizzard || z.pair == Tornado || storm ? .62f : 1;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!targets.CanHit(i)) continue;
                Vector3 delta = targets.Position(i) - z.center;
                if (delta.sqrMagnitude > radius*radius || !targets.Clear(z.center,targets.Position(i))) continue;
                var s = targets.Status(i);
                Secondary(i, RoundToInt(z.power * factor), z.pair);
                switch (z.pair)
                {
                    case Shatter:
                        s.locked = Max(s.locked, .44f);
                        break;
                    case Overload:
                        targets.Displace(i, delta.sqrMagnitude < .01f ? z.direction * 1.4f : delta.normalized * 1.4f);
                        break;
                    case Steam:
                        s.burns = 0;
                        s.chill = 0;
                        s.locked = Max(s.locked, .22f);
                        break;
                    case Storm:
                        s.locked = Max(s.locked, .1f);
                        if (i != z.target) fx.Chain(targets.Center(z.target), targets.Center(i));
                        break;
                    case Blizzard:
                        s.chill = 1.15f;
                        break;
                    case Tornado:
                        targets.Displace(i, Vector3.ClampMagnitude(-delta, .65f));
                        break;
                }
            }
        }

        void Secondary(int i, int damage, DojoElement element) =>
            targets.Hit(i, Max(1, damage), Vector3.forward, 0, 0, false, element, secondary:true);
    }
}
