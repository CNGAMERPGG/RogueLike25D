using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    internal enum DojoSpell { Bolt, Fan, Rise, Fall, Collapse }

    // A cast owns its aim, geometry and elements. Only an explicit seeker
    // can steer toward its original target during the guidance window.
    internal struct DojoSpellCast
    {
        internal DojoSpell kind;
        internal DojoAffixes mods;
        internal Vector3 origin, tip, dir, center;
        internal int damage, hitMask;
        internal float age, scale, radius, reach, delay, arc;
        internal bool repeat, landed, echo, charged, fused, burst, conductor, aftershock, lead;
        internal int tier, target;
        internal DojoStatus owner;
        internal Vector3 lockPoint;
        internal float impact;
        internal DojoElement Element => mods.infusion.Dominant;
        internal int VisualTier => Max(tier,mods.infusion.VisualTier(1));
        internal bool Manifest => lead && !repeat && !aftershock && Element!=DojoElement.None &&
            VisualTier>=3 && (fused || mods.infusion.Count>=2);
        internal float Distance => reach * Clamp01(age / delay);
        internal Vector3 Ray(float distance) => origin + dir * distance;
        internal Vector3 Head(float distance) => Vector3.Lerp(tip, Ray(distance) + Vector3.up * 1.05f,
            SmoothStep(0, 1, distance / 2.2f));
    }

    public sealed partial class MoonDojo
    {
        readonly List<DojoSpellCast> spells = new(96);
        internal int SpellCount => spells.Count;
        internal int Convergences { get; private set; }
        void ClearSpells() {spells.Clear();spirits.Clear();Convergences=0;}

        void DrawSpells()
        {
            DrawSpirits();
            // The simulation substeps at 90 Hz. Draw a heavy spell storm only
            // once per rendered frame, including on lower-powered phones.
            for(int i=0;i<spells.Count;i++)
            {
                var s=spells[i];
                if(s.age>=0) fx.DrawSpell(s,targets.Boundary);
            }
        }

        // Prefer a visible foe close to the aiming line. A miss is still a
        // ground-targeted cast, never a snap behind the player.
        Vector3 SpellCenter(Vector3 start, Vector3 dir,int tracking,out int lockIndex)
        {
            lockIndex=-1;
            Vector3 center = start + dir * 4.5f;
            float best = float.PositiveInfinity;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!targets.CanHit(i)) continue;
                Vector3 p = targets.Position(i), delta = p - start;
                float depth = Vector3.Dot(delta, dir);
                float side = (delta - dir * depth).magnitude;
                if (depth < 0 || depth > 10f || side > .65f + depth * .22f + .44f*tracking || !targets.Clear(start, p)) continue;
                float score = side + .06f * depth;
                if (score >= best) continue;
                lockIndex=i;
                best = score;
                center = p;
            }
            if (targets.Clear(start, center)) return center;
            float low = 0, high = 4.5f;
            for (int k = 0; k < 9; ++k)
            {
                float mid = .5f * (low + high);
                if (targets.Clear(start, start + dir * mid)) low = mid;
                else high = mid;
            }
            return start + dir * low;
        }

        // Guide from the current projectile head. Curving the direction at the
        // original muzzle would teleport a distant shot through thin cover.
        void Guide(ref DojoSpellCast s,float before,float dt)
        {
            if(s.landed || before>=s.delay || s.owner==null || !targets.CanHit(s.target)
                || targets.Status(s.target)!=s.owner) return;
            Vector3 point=targets.Position(s.target);
            if(!targets.Clear(s.origin,point)) return;
            float turn=dt*(1.7f+1.18f*s.mods.seeker);
            if(s.kind is DojoSpell.Bolt or DojoSpell.Fan)
            {
                float d=s.kind==DojoSpell.Bolt?s.reach*Clamp01(before/s.delay):0;
                var head=s.Ray(d);
                var desired=point-head;
                if(Vector3.Dot(desired,s.dir)<=0) return;
                var dir=Vector3.RotateTowards(s.dir,desired.normalized,turn,0);
                var start=head-dir*d;
                if(!targets.Clear(start,head))return;
                s.origin=start;
                s.dir=dir;
                return;
            }
            // Leave a visible, committed landing circle before the strike.
            if(before>s.delay*.73f) return;
            Vector3 drift=Vector3.ClampMagnitude(point-s.lockPoint,dt*(4+3*s.mods.seeker));
            if(!targets.Clear(s.origin,s.center+drift))return;
            s.center+=drift;
            s.lockPoint+=drift;
        }

        void TickSpells(float dt)
        {
            for(int i=spirits.Count-1;i>=0;i--)
            {
                var pulse=spirits[i];
                pulse.age+=dt;
                if(pulse.age>=SpiritDuration) spirits.RemoveAt(i);
                else spirits[i]=pulse;
            }
            // Oldest first so a fire opener and its frost finisher retain their
            // order even on a slow frame.
            int kept = 0;
            for (int i = 0; i < spells.Count; i++)
            {
                var s = spells[i];
                float before = s.age;
                s.age += dt;
                if (s.age >= 0)
                {
                    if(s.mods.seeker>0) Guide(ref s, Max(0,before),dt);
                    bool done;
                    switch (s.kind)
                    {
                        case DojoSpell.Bolt: done = SpellBolt(ref s, before); break;
                        case DojoSpell.Fan: done = SpellFan(ref s, before); break;
                        default: done = SpellArea(ref s, before); break;
                    }
                    if (done) continue;
                }
                spells[kept++] = s;
            }
            if (kept != spells.Count) spells.RemoveRange(kept, spells.Count - kept);
        }

        bool SpellBolt(ref DojoSpellCast s, float before)
        {
            if (s.landed) return s.age >= s.impact + .104f;
            // Sweep over the complete step, stopping at the first entry point,
            // independent of target list order. Ground hitboxes work in flight too.
            float a = s.reach * Clamp01(before / s.delay), b = s.Distance;
            float width = s.radius + .45f;
            int hit = -1;
            for (int i = 0; i < targets.Count; ++i)
            {
                if (!targets.CanHit(i)) continue;
                Vector3 p = targets.Position(i), delta = p - s.origin;
                float depth = Vector3.Dot(delta, s.dir);
                float offset = (delta - s.dir * depth).sqrMagnitude;
                if (offset > width * width || depth < 0) continue;
                float half = Sqrt(width * width - offset);
                float contact = Max(a, depth - half);
                if (depth + half < a || contact > b || !targets.Clear(s.origin, p) ||
                    !targets.Clear(s.origin, s.Ray(contact))) continue;
                hit = i;
                b = contact;
            }
            if (hit >= 0)
            {
                // Keep a brief terminal streak even if a point-blank target
                // is already in contact before the next rendered frame.
                s.landed = true;
                s.impact = s.age;
                s.center = targets.Center(hit);
                ResolveSpellHit(hit,ref s);
                combat.SpellPull(targets.Position(hit), s.mods.pull);
                if(s.burst) Detonate(ref s,targets.Position(hit));
                return false;
            }
            if (!targets.Clear(s.origin, s.Ray(b)))
            {
                fx.Impact(s.Head(a), false);
                return true;
            }
            if(s.burst && s.age>=s.delay) {Detonate(ref s,s.Ray(s.reach));return false;}
            return s.age >= s.delay;
        }

        static void Detonate(ref DojoSpellCast s,Vector3 at)
        {
            s.burst=s.landed=false;
            s.owner=null;
            s.kind=DojoSpell.Collapse;
            s.hitMask=0;
            s.age=0;
            s.delay=.205f;
            s.radius=1.76f*s.scale;
            s.center=at;
            s.damage=Max(1,RoundToInt(s.damage*.8f));
        }

        bool SpellFan(ref DojoSpellCast s, float before)
        {
            float a = s.reach * Clamp01(before / s.delay);
            float margin = .44f + s.radius;
            for (int i = 0; i < targets.Count; ++i)
            {
                if (!targets.CanHit(i) || (s.hitMask & (1 << i)) != 0) continue;
                Vector3 p = targets.Position(i), delta = p - s.origin;
                float dist = delta.magnitude;
                if (dist > s.Distance + margin || dist < a - margin ||
                    Vector3.Dot(delta, s.dir) < dist * Cos(s.arc) - .18f ||
                    !targets.Clear(s.origin, p)) continue;
                s.hitMask |= 1 << i;
                ResolveSpellHit(i,ref s);
            }
            if (s.age < s.delay) return false;
            combat.SpellPull(s.Ray(s.reach * .5f), s.mods.pull);
            return true;
        }

        bool SpellArea(ref DojoSpellCast s, float before)
        {
            bool collapse = s.kind == DojoSpell.Collapse;
            if (collapse && !s.repeat && before <= 0)
            {
                // One gathering impulse before detonation, not a force per frame.
                float range = s.radius + 1.2f + .28f * s.mods.pull;
                for (int i = 0; i < targets.Count; i++)
                {
                    if (!targets.CanHit(i)) continue;
                    Vector3 p = targets.Position(i), delta = s.center - p;
                    if (delta.sqrMagnitude <= range * range && targets.Clear(s.center, p))
                        targets.Displace(i, Vector3.ClampMagnitude(delta * .81f, 1.68f + .28f * s.mods.pull));
                }
            }
            if (before < s.delay && s.age >= s.delay)
            {
                float range = s.radius + .4f;
                for (int i = 0; i < targets.Count; i++)
                {
                    if (!targets.CanHit(i)) continue;
                    Vector3 p = targets.Position(i);
                    if ((p - s.center).sqrMagnitude > range * range || !targets.Clear(s.center, p)) continue;
                    ResolveSpellHit(i,ref s);
                }
                combat.SpellPull(s.center, s.mods.pull);
            }
            return s.age >= s.delay + .33f;
        }
    }

    // Keep target armour, airborne states and elemental status on the same
    // damage path as a warrior strike, without fabricating a sword animation.
    internal sealed partial class DojoCombat
    {
        internal void SpellPull(Vector3 center, int rank)
        {
            if (rank > 0) Pull(center, rank);
        }

        internal void SpellHit(int target, in DojoSpellCast s)
        {
            bool lift = s.kind == DojoSpell.Rise;
            bool slam = s.kind == DojoSpell.Fall;
            var payload = s.mods.infusion;
            targets.Hit(target, EnchantedDamage(s.damage, payload), s.dir,
                lift ? 1.55f : 0, lift ? .53f : 0, slam, payload.Mask);
            if (payload.Count == 0) fx.Impact(targets.Center(target), lift || slam);
            if (!s.aftershock) reactions.Apply(target, s.dir, s.damage, payload);
        }
    }
}
