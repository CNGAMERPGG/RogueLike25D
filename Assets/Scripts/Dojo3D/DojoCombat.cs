using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Move = Moonwell.Dojo3D.DojoActor.Move;

namespace Moonwell.Dojo3D
{
    // An immutable snapshot of the strike frame. Delayed strikes never follow
    // a later aim change, dash, equipped slot, or character animation.
    internal readonly struct DojoStrike
    {
        public readonly Move move;
        public readonly int actionRank, damage, index;
        public readonly Vector3 origin, ground, facing;
        public readonly DojoAffixes mods;

        public DojoStrike(Move move, int rank, int index, int damage, Vector3 origin,
            Vector3 ground, Vector3 facing, DojoAffixes mods)
        {
            this.move = move;
            actionRank = rank;
            this.index = index;
            this.damage = RoundToInt(damage * (1 + .22f * mods.delay));
            this.origin = origin;
            this.ground = ground;
            this.facing = facing;
            this.mods = mods;
        }

        public bool Heavy => actionRank >= 3 || move.key is "iaiUp" or "iaiWide" or "iaiAir" or "iaiReturn" or "iaiTurn" or "iaiDive" || move.id == "JD";
        public bool Upper => move.key is "rise" or "b3" or "iaiUp" or "iaiTurn" or "iaiDive";
        public Vector3 Center => move.id == "JD" ? ground : ground + facing*1.42f;

        bool InFan(Vector3 delta, float reach, float offset, float angle) =>
            delta.sqrMagnitude<=reach*reach && (delta.sqrMagnitude<.5f ||
                Vector3.Angle(Quaternion.AngleAxis(offset,Vector3.up)*facing,delta)<=angle*.5f+7);

        public bool InArc(Vector3 target)
        {
            Vector3 delta=target-ground;
            float reach=2.05f*Mathf.Max(1,move.reach)+.44f;
            float angle=110;
            switch(move.key)
            {
                case "iaiTurn":
                case "iaiDive":
                case "iaiUp":
                    Vector3 path=target-origin;
                    float along=Vector3.Dot(path,facing);
                    return along>=-.4f && along<=(ground-origin).magnitude+.75f &&
                        (path-facing*along).magnitude<=move.width*.6f+.45f;
                case "iaiReturn":
                case "iaiAir":
                case "iaiWide":reach=1.2f*move.radius+.44f;angle=move.angle;break;
                case "b1":
                case "b3": angle=move.angle;break;
                case "b2":
                    return InFan(delta,reach,22,move.angle);
                case "b4":
                case "b5":
                    // The hook only opens on the last beat. Its point and outside
                    // edge form one hit area, so an overlapping post takes one hit.
                    float depth=Vector3.Dot(delta,facing);
                    if (depth>=-.32f && depth<=reach+.25f &&
                        (delta-depth*facing).sqrMagnitude<=move.width*move.width) return true;
                    return move.key=="b4" && index==move.cuts.Length-1 && InFan(delta,reach,24,move.angle);
                case "thrust":
                    float z=Vector3.Dot(delta,facing);
                    // A long dash-thrust can pass a post before its hit frame.
                    // Cover the swept lane once, keeping the usual forward reach.
                    float swept=move.id=="FP" ? Mathf.Max(0,Vector3.Dot(ground-origin,facing)) : 0;
                    return z>=-swept-.64f && z<=reach+.25f && (delta-z*facing).sqrMagnitude<.82f;
                case "slash":angle=actionRank==6 && index>0?360:actionRank>=4?282:actionRank>=3?270:actionRank==2?132:120;break;
                case "reverse":angle=index==3?165:index==2?147:actionRank>=3?139:actionRank==2?128:120;break;
                case "rise":angle=82;break;
                case "cleave":angle=move.id=="JD"?360:actionRank>=3?142:96;break;
            }
            return delta.magnitude<=reach && (delta.sqrMagnitude<.5f || Vector3.Angle(facing,delta)<=angle*.5f+7);
        }
    }

    internal sealed class DojoCombat
    {
        struct Pending
        {
            public DojoStrike strike;
            public float wait;
        }

        struct Extra
        {
            public int target, damage, remaining;
            public float wait;
            public DojoStatus owner;
            public Vector3 direction;
        }

        struct Wave
        {
            public DojoWave shape;
            public DojoStrike strike;
            public float time, duration, distance, radius;
            public int touched, melee;
        }

        readonly List<Pending> delayed = new List<Pending>(12);
        readonly List<Extra> extras = new List<Extra>(32);
        readonly List<Wave> waves = new List<Wave>(12);
        readonly DojoFX fx;
        readonly DojoTargets targets;
        readonly DojoReactions reactions;
        public int WavesCast { get; private set; }
        public int Reactions => reactions.Count;
        public DojoElement LastReaction => reactions.Last;
        public string Caption => reactions.Caption;
        public bool Impact { get; private set; }

        public DojoCombat(DojoTargets targets, DojoFX fx)
        {
            this.targets = targets;
            this.fx = fx;
            reactions = new DojoReactions(targets, fx);
        }

        public void Reset()
        {
            delayed.Clear();
            extras.Clear();
            waves.Clear();
            reactions.Reset();
            WavesCast = 0;
            Impact = false;
        }

        public void Step(float dt)
        {
            Impact = false;
            reactions.Step(dt);
            for (int i = extras.Count-1; i >= 0; i--)
            {
                var e = extras[i];
                if (!targets.CanHit(e.target) || targets.Status(e.target) != e.owner)
                {
                    extras.RemoveAt(i);
                    continue;
                }
                e.wait -= dt;
                if (e.wait <= 0)
                {
                    e.remaining--;
                    e.wait += .095f;
                    targets.Hit(e.target, e.damage, e.direction, 0, 0, false, secondary:true);
                    fx.ModMark("multi", targets.Position(e.target), 1);
                }
                if (e.remaining == 0) extras.RemoveAt(i);
                else extras[i] = e;
            }
            for (int i = delayed.Count-1; i >= 0; i--)
            {
                var p = delayed[i];
                p.wait -= dt;
                if (p.wait > 0) delayed[i] = p;
                else
                {
                    Impact |= Resolve(p.strike);
                    delayed.RemoveAt(i);
                }
            }
            for (int i = waves.Count-1; i >= 0; i--)
            {
                var wave = waves[i];
                wave.time += dt;
                Advance(ref wave);
                if (wave.time >= wave.duration) waves.RemoveAt(i);
                else waves[i] = wave;
            }
        }

        public bool Strike(DojoStrike strike)
        {
            if (strike.mods.delay == 0) return Resolve(strike);
            float wait = .10f + .10f*strike.mods.delay;
            delayed.Add(new Pending { strike = strike, wait = wait });
            fx.ModMark("delay", strike.Center, 1, wait);
            return false;
        }

        bool Resolve(DojoStrike strike)
        {
            int melee = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!targets.CanHit(i) || !strike.InArc(targets.Position(i)) ||
                    !targets.Clear(strike.ground,targets.Position(i))) continue;
                melee |= 1 << i;
                Contact(i, strike, strike.damage, false);
            }
            if (strike.mods.pull > 0) Pull(strike.Center, strike.mods.pull);
            if (strike.mods.wave > 0) Launch(strike, melee);
            return melee != 0;
        }

        void Pull(Vector3 center, int rank)
        {
            float range = 3.25f + .48f*rank;
            fx.ModMark("pull", center, .9f + .12f*rank);
            for (int i = 0; i < targets.Count; i++)
            {
                Vector3 delta = center - targets.Position(i);
                if (delta.sqrMagnitude <= range * range && targets.Clear(center,targets.Position(i)))
                    targets.Displace(i, Vector3.ClampMagnitude(delta*.78f, .7f + .45f*rank));
            }
        }

        void Launch(DojoStrike strike, int melee)
        {
            var rules = strike.mods.profile ?? DojoWeaponRules.Default;
            var (shape,size) = rules.WaveFor(strike.move.key);
            int extra = strike.mods.wave - 1;
            float distance = 8.6f + 1.28f * extra;
            waves.Add(new Wave
            {
                shape = shape, strike = strike, melee = melee, distance = distance,
                radius = size * (1 + .11f*extra) * strike.mods.infusion.Scale,
                duration = shape == DojoWave.Ground ? .39f : distance / (shape == DojoWave.Thrust ? 21 : 15)
            });
            WavesCast++;
        }

        void Advance(ref Wave w)
        {
            var s = w.strike;
            float t = Clamp01(w.time / w.duration);
            bool ground = w.shape == DojoWave.Ground;
            float radius = ground ? w.radius * (1 - (1-t)*(1-t)) : w.radius;
            var pos = ground ? s.Center : s.ground + s.facing * (.74f + t*w.distance);
            if (!targets.Clear(s.ground,pos))
            {
                w.time = w.duration;
                return;
            }
            float y = ground ? 0 : w.shape == DojoWave.Rise ? .78f + .6f*t + radius*.36f : 1.04f;
            fx.Wave(w.shape, s.mods.infusion.Mask, pos + Vector3.up*y, s.facing, radius, t);

            // Fixed substeps <= 1/90s move less than the smallest target radius.
            // The curved slash uses the same parabolic spine as the pixel effect.
            for (int i = 0; i < targets.Count; i++)
            {
                int bit = 1 << i;
                if (!targets.CanHit(i) || (w.touched & bit) != 0) continue;
                Vector3 delta = targets.Position(i) - pos;
                if (ground)
                {
                    if (delta.magnitude > radius + .44f) continue;
                }
                else
                {
                    float along = Vector3.Dot(delta, s.facing);
                    float across = (delta - s.facing*along).magnitude;
                    float width = w.shape == DojoWave.Rise ? radius*.34f : radius;
                    if (across > width + .44f) continue;
                    float curve = w.shape == DojoWave.Arc ? .62f*Min(radius, across*across/radius) : 0;
                    if (Abs(along + curve) > .58f) continue;
                }
                if (!targets.Clear(s.ground,targets.Position(i))) continue;
                w.touched |= bit;
                int damage = Max(1, RoundToInt(s.damage * (.46f + .12f*s.mods.wave)));
                // A close target can take wave damage too, but cannot consume
                // the same elemental mark or spawn secondary taps twice.
                if ((w.melee & bit) == 0)
                    Contact(i, s, damage, true);
                else
                    targets.Hit(i, damage, s.facing, 0, 0, false, s.mods.infusion.Mask, secondary:true);
                Impact = true;
            }
        }

        void Contact(int i, DojoStrike s, int damage, bool wave)
        {
            var move = s.move;
            var mods = s.mods;
            var state = targets.Status(i);
            bool upper = s.Upper;
            var payload = mods.infusion;
            targets.Hit(i, EnchantedDamage(damage, payload), s.facing,
                upper ? Max(move.lift, .45f) : 0, upper ? Max(move.hang, .48f) : 0,
                move.key is "cleave" or "b5", payload.Mask);
            if (payload.Count == 0) fx.Impact(targets.Center(i), s.Heavy);
            if (!targets.CanHit(i))
            {
                // The killing blow can still burst or chain onto its neighbours.
                reactions.Apply(i, s.facing, damage, payload);
                return;
            }
            if (mods.sunder > 0)
            {
                state.sunder = state.sunderTime > 0 ? Max(state.sunder, mods.sunder) : mods.sunder;
                state.sunderTime = DojoStatus.SunderLife;
                fx.ModMark("sunder", targets.Position(i), 1);
            }
            if (mods.multi > 0)
                extras.Add(new Extra
                {
                    target = i, owner = state, remaining = mods.multi, wait = .095f,
                    damage = Max(1, RoundToInt(damage * .32f)), direction = s.facing
                });
            if (wave && mods.pull > 0) Pull(targets.Position(i), mods.pull);
            reactions.Apply(i, s.facing, damage, payload);
        }

        static int EnchantedDamage(int damage, DojoInfusion payload)
        {
            float factor = 1;
            for (int j = 0; j < payload.Count; j++)
                factor += .1f + payload.RankAt(j)*.08f;
            return Max(1, RoundToInt(damage * factor));
        }

        public void ProjectileHit(int i, Vector3 direction, int damage, DojoInfusion payload)
        {
            if (!targets.CanHit(i) || damage <= 0) return;
            direction.y = 0;
            direction.Normalize();
            targets.Hit(i, EnchantedDamage(damage, payload), direction, 0, 0, false, payload.Mask);
            reactions.Apply(i, direction, damage, payload);
        }
    }
}
