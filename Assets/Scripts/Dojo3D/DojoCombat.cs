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
        public readonly DojoWaveCast cast;
        public readonly DojoArtSpec art;
        public readonly Vector3 projection;
        public readonly float height;

        public DojoStrike(Move move, int rank, int index, int damage, Vector3 origin,
            Vector3 ground, Vector3 facing, DojoAffixes mods,
            DojoWaveCast cast = null, float height = 0, Vector3? projection = null)
        {
            this.move = move;
            actionRank = rank;
            this.index = index;
            this.damage = RoundToInt(damage * (1 + .22f * mods.delay));
            this.origin = origin;
            this.ground = ground;
            this.facing = facing;
            this.mods = mods;
            this.height = height;
            this.projection = projection ?? ground + facing*1.42f;
            this.cast = cast;
            art=(mods.profile ?? DojoWeaponRules.Default).ArtFor(move,mods);
            if ((mods.wave>0 || art.art!=DojoArt.None) && cast==null)
            {
                this.cast = new DojoWaveCast(origin,facing);
                this.cast.Finish(ground);
            }
        }

        public bool Heavy => actionRank >= 3 || move.key is "iaiUp" or "iaiWide" or "iaiAir" or "iaiReturn" or "iaiTurn" or "iaiDive" || move.LandingSlam(index);
        public bool Upper => move.key is "rise" or "b3" or "iaiUp" or "iaiTurn" or "iaiDive";
        public Vector3 Center => move.LandingSlam(index) ? ground : ground + facing*1.42f;

        // The damaging envelope and the fading edge use the same metrics.
        // Keep displacement, target padding and the sword model unchanged.
        public float Reach => (move.key is "iaiReturn" or "iaiAir" or "iaiWide"
            ? 1.2f*move.radius : 2.05f*Max(1,move.reach))*mods.infusion.BladeScale;
        public float FanOffset => move.key=="b2" ? 22 : move.key=="b4" ? 24 : 0;
        public float FanAngle => move.key switch
        {
            "iaiReturn" or "iaiAir" or "iaiWide" or "b1" or "b2" or "b3" => move.angle,
            "b4" => index==move.cuts.Length-1 ? move.angle : 0,
            "b5" or "thrust" or "iaiTurn" or "iaiDive" or "iaiUp" => 0,
            "slash" => actionRank==6 && index>0 ? 360 : actionRank>=4 ? 282 : actionRank>=3 ? 270 : actionRank==2 ? 132 : 120,
            "reverse" => index==3 ? 165 : index==2 ? 147 : actionRank>=3 ? 139 : actionRank==2 ? 128 : 120,
            "rise" => 82,
            "cleave" => move.LandingSlam(index) ? 360 : actionRank>=3 ? 142 : 96,
            _ => 110
        };

        // Half width, rear and front are relative to this beat, not the
        // previous action's start. Piercing draws widen along the real path.
        public (float width,float rear,float front) Lane()
        {
            float k=mods.infusion.BladeScale;
            float sweep=move.MobileAttack || move.id=="FP" ? Max(0,Vector3.Dot(ground-origin,facing)) : 0;
            switch(move.key)
            {
                case "iaiTurn": case "iaiDive": case "iaiUp":
                    return (move.width*.6f*k+.45f, (ground-origin).magnitude+.4f, .75f*k);
                case "b4": case "b5":
                    return (move.width*k,.32f+(move.key=="b4" ? sweep : 0),Reach+.69f);
                case "thrust": return (Sqrt(.82f)*k,sweep+.64f,Reach+.69f);
                default: return default;
            }
        }

        public bool InArc(Vector3 target)
        {
            var lane=Lane();
            Vector3 delta=target-ground;
            if(lane.width>0)
            {
                if (move.key is "iaiTurn" or "iaiDive" or "iaiUp")
                    delta=target-origin-facing*(ground-origin).magnitude;
                float depth=Vector3.Dot(delta,facing);
                if (depth>=-lane.rear && depth<=lane.front &&
                    (delta-depth*facing).sqrMagnitude<=lane.width*lane.width) return true;
            }
            float angle=FanAngle;
            float reach=Reach+.44f;
            return angle>0 && delta.sqrMagnitude<=reach*reach && (delta.sqrMagnitude<.5f ||
                Vector3.Angle(Quaternion.AngleAxis(FanOffset,Vector3.up)*facing,delta)<=angle*.5f+7);
        }
    }

    internal sealed partial class DojoCombat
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
            LastRoute = DojoWaveRoute.Generic;
            FormAreas = Fusions = 0;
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
            StepWaves(dt);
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
            if (strike.mods.infusion.Expansion>0 || strike.mods.infusion.Count>0)
                fx.CutEdge(strike,targets.Boundary);
            int melee = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!targets.CanHit(i) || !strike.InArc(targets.Position(i)) ||
                    !targets.Clear(strike.ground,targets.Position(i))) continue;
                melee |= 1 << i;
                Contact(i, strike, strike.damage, false);
            }
            if (strike.mods.pull > 0) Pull(strike.Center, strike.mods.pull);
            if (strike.cast!=null) Launch(strike,melee);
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
