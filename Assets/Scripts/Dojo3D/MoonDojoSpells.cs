using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    internal enum DojoSpell { Bolt, Fan, Rise, Fall, Collapse }

    // A cast owns its aim, geometry and elements. Later inputs and even changing
    // flight altitude cannot steer a shot or move a telegraphed impact.
    internal struct DojoSpellCast
    {
        internal DojoSpell kind;
        internal DojoAffixes mods;
        internal Vector3 origin, tip, dir, center;
        internal int damage, hitMask;
        internal float age, scale, radius, reach, delay, arc;
        internal bool repeat, landed;
        internal float impact;
        internal float Distance => reach * Clamp01(age / delay);
        internal Vector3 Ray(float distance) => origin + dir * distance;
        internal Vector3 Head(float distance) => Vector3.Lerp(tip, Ray(distance) + Vector3.up * 1.05f,
            SmoothStep(0, 1, distance / 2.2f));
    }

    public sealed partial class MoonDojo
    {
        readonly List<DojoSpellCast> spells = new(24);
        internal int SpellCount => spells.Count;
        void ClearSpells() => spells.Clear();

        // Prefer a visible foe close to the aiming line. A miss is still a
        // ground-targeted cast, never a snap behind the player.
        Vector3 SpellCenter(Vector3 start, Vector3 dir)
        {
            Vector3 center = start + dir * 4.5f;
            float best = float.PositiveInfinity;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!targets.CanHit(i)) continue;
                Vector3 p = targets.Position(i), delta = p - start;
                float depth = Vector3.Dot(delta, dir);
                float side = (delta - dir * depth).magnitude;
                if (depth < 0 || depth > 10f || side > .65f + depth * .22f || !targets.Clear(start, p)) continue;
                float score = side + .06f * depth;
                if (score >= best) continue;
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

        void CastSpell(int index, int rank, DojoAffixes mods, float power)
        {
            if ((uint)index > 4) return;
            Vector3 dir = Vector3.ProjectOnPlane(facing, Vector3.up).normalized;
            if (dir.sqrMagnitude < .5f) dir = Vector3.forward;
            Vector3 start = Position;
            start.y = 0;
            int stacks = Clamp(rank, 1, DojoSlot.MaxRank) - 1;
            float size = mods.infusion.Scale * (1 + .05f * stacks);
            var s = new DojoSpellCast
            {
                kind = (DojoSpell)index, mods = mods, origin = start, tip = actor.Tip,
                dir = dir, center = index >= 2 ? SpellCenter(start, dir) : start,
                scale = size
            };
            int damage;
            switch (s.kind)
            {
                case DojoSpell.Bolt:
                    damage = 35; s.reach = 12; s.radius = .30f * size; s.delay = .51f;
                    break;
                case DojoSpell.Fan:
                    damage = 31; s.reach = 5.3f * Sqrt(size); s.delay = .36f;
                    s.arc = Min(1.5f, .94f * Sqrt(size)); s.radius = .25f * size;
                    break;
                case DojoSpell.Rise:
                    damage = 39; s.radius = 1.68f * size; s.delay = .12f;
                    break;
                case DojoSpell.Fall:
                    damage = 52; s.radius = 2.06f * size; s.delay = .23f;
                    break;
                default:
                    damage = 46; s.radius = 2.54f * size; s.delay = .31f;
                    break;
            }
            float value = damage * (1 + .24f * stacks) * power;
            for (int n = 0; n <= Clamp(mods.multi, 0, DojoSlot.MaxRank); n++)
            {
                s.age = -.106f * n;
                s.repeat = n != 0;
                s.damage = Max(1, RoundToInt(value * (s.repeat ? .38f : 1f)));
                spells.Add(s);
            }
        }

        void TickSpells(float dt)
        {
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
                    bool done;
                    switch (s.kind)
                    {
                        case DojoSpell.Bolt: done = SpellBolt(ref s, before); break;
                        case DojoSpell.Fan: done = SpellFan(ref s, before); break;
                        default: done = SpellArea(s, before); break;
                    }
                    if (done) continue;
                    fx.DrawSpell(s, targets.Boundary);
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
                combat.SpellHit(hit, s);
                combat.SpellPull(targets.Position(hit), s.mods.pull);
                return false;
            }
            if (!targets.Clear(s.origin, s.Ray(b)))
            {
                fx.Impact(s.Head(a), false);
                return true;
            }
            return s.age >= s.delay;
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
                combat.SpellHit(i, s);
            }
            if (s.age < s.delay) return false;
            combat.SpellPull(s.Ray(s.reach * .5f), s.mods.pull);
            return true;
        }

        bool SpellArea(DojoSpellCast s, float before)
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
                    combat.SpellHit(i, s);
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
            reactions.Apply(target, s.dir, s.damage, payload);
        }
    }
}
