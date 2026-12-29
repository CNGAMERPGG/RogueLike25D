using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        sealed partial class ForgeFighter
        {
            int stashEnd;
            readonly Dictionary<int, int> marks = new Dictionary<int, int>();
            bool Marked(Enemy e) => marks.TryGetValue(e.Id, out int until) && until > T;
            int chain, chainId, heat, stored, nuke, stock, souls, upper, shotsHit, repeat, parryHeal;
            float punch;
            bool nextCrit, bloodCrit, missed;
            V shieldSpot, lastPoint, track, lastWheel;
            readonly List<V> pins = new List<V>();
            readonly List<Enemy> cuts = new List<Enemy>();
            Enemy lastVictim, paired;
            int pairUntil, recorded, recordLimit;
            static readonly int[] ranges = { 69, 52, 85, 74, 119, 64, 80, 46, 76, 148, 92, 96, 205, 80, 91, 198 };
            void Strike()
            {
                f.Winding = false;
                if (b.Weave != null)
                {
                    V origin = P, dir = Aim;
                    WeaveStrike();
                    BladeBeat(origin, dir);
                }
                else NativeStrike(null);
            }
            void NativeStrike(Segment source, V aimed = default)
            {
                int idle = T - lastAttack; lastAttack = T;
                // A conditional left action replaces this strike, never the independently equipped right art.
                if (Rule(0, P)) return;
                int count = ++b.Flow.BasicCount;
                bool end = count % 3 == 0;
                V p = P, dir = aimed.Length > .001f ? aimed : Aim;
                if (turn) { dir = (Closest(P, 140)?.Pos - P)?.Unit ?? dir; turn = false; }
                f.SwingAim = dir;
                bool plain = b.StarterWeapon;
                var pose = plain ? WeaponProfile.Of(f.Slots[0], f.ChainStep) : default;
                float reach = (plain ? pose.Reach : ranges[K]) * (M(15) ? 1.22f : 1) + (!plain && W == 12 ? heat * 33 : 0);
                if (source != null && source.Has(WeaveMod.Pierce)) reach *= 1.25f;
                if (K == 10 && end) { Move(dir * 14); p = P; }
                bool line = plain ? pose.Move == Motion.Thrust :
                    K == 4 && !end || K == 9 || K == 10 || K == 12 || K == 13 && !end || K == 15;
                bool sweep = K == 11 || K == 2 && count % 2 == 0 || K == 13 && end || K == 4 && end;
                V z = Court.Move(p, dir * reach, 3, false);
                float dot = M(14) ? -.35f : plain ? (float)Math.Cos(pose.HalfAngle) : sweep ? -.1f : K == 3 ? .32f : .52f;
                if (W == 1) for (int i = -1; i <= 1; i++) Show("cut", p, p + (dir + Side(dir) * (.36f * i)) * reach);
                s.Emit("slash", p, p + dir * reach, (int)f.Slots[0], f.Id, f.ChainStep);
                if (line && !plain) Show("hook", p, z);
                if (K == 14 && end)
                {
                    if (W == 43 && b.AnchorLife > 0) Blast(b.Anchor, 100, 0, e => { Hit(e, e.Burn * .09f * Atk); e.Burn = 0; });
                    Anchor(p, 6); if (W == 43) Blast(p, 108, 0, Burn);
                }
                if (K == 13 && end)
                {
                    if (W == 40) Anchor(p, 3);
                    else { int m = ClearShots(p, p + dir * 86, 53); if (W == 39) Gain(Math.Min(m, 4) * 5); else stock = Math.Min(8, stock + m); }
                }
                if (!plain && W == 6 && count % 2 == 0) Wall(z);
                if (W == 7) { int waves = 0; foreach (var e in Foes) if (e.Windup > 0 && Near(e, p, 155) && ++waves <= 3) Delay(p, waves * 10, 80 + waves * 16, Atk * .5f); }
                if (W == 11 && walk >= 165) { Ray(track, p, 30, Atk * 1.7f); walk = 0; track = p; }
                if (W == 19 && idle >= 36) Later(48, () => Ray(p, z, 30, Atk * 1.3f));
                if (W == 20 && idle >= 36) { foreach (var target in cuts) Hit(target, Atk); cuts.Clear(); }
                if (W == 34 && souls > 0) { for (int j = 0; j < souls; j++) { var t = Closest(p); if (t != null) { Show("cut", p, t.Pos); Hit(t, Atk * .65f); } } souls = 0; }
                if (K == 15)
                {
                    pins.Add(z);
                    if (count % 6 == 0)
                    {
                        if (W == 47) foreach (var q in pins) Ray(q, z, 13, Atk * .42f);
                        Recall(p, Atk * (W == 45 ? .25f : .12f)); f.Cd[3] += .7f;
                    }
                }
                if (!plain && W == 0 && end || f.Waves > 0 || M(25) && manualParry > T || M(31) && s.Roll(100) < 30)
                    Wave(p, dir, Atk * (!plain && W == 0 ? .7f : .65f));
                if (M(27) && end) Later(24, () => Ray(p, z, 32, Atk * .5f));
                if (M(24) && end) Ray(lastOrigin, p, 24, Atk * .65f);
                if (recordLimit > T && recorded++ < 3) Later(120, () => Ray(p, z, 30, Atk * .55f));
                if (W == 32 && T % 60 < 12) Ray(p, z, 12, Atk * .73f);
                if (W == 37 && (z - p).Length < reach - 1)
                {
                    V bounce = Court.Move(z, Side(dir) * 130, 3, false);
                    Ray(z, bounce, 19, Atk * .4f, Cold); Ray(bounce, bounce - dir * 90, 19, Atk * .4f, Cold);
                }
                if (W == 38 && lastPoint.Length > 0 && count % 2 == 0)
                {
                    var prev = lastWheel; V cross = Court.Nearest(prev, p, z);
                    if ((Court.Nearest(cross, lastPoint, prev) - cross).Length < 40) Pool(cross, 2, false);
                    pins.Clear();
                }
                if (K == 12) { pins.Add(z); lastPoint = p; lastWheel = z; if (pins.Count > 2) pins.RemoveAt(0); }
                int hit = 0, kills = f.Kills;
                float scale = b.Card(0).Power * (M(9) ? 1.28f : 1) * (idle >= 48 && M(10) ? 1.6f : 1);
                if (!plain && K == 1 && count % 6 == 0 || K == 7 && count % 5 == 0) scale *= 1.5f;
                if (W == 23) { scale *= 1 + punch; punch = 0; }
                if (W == 2 && T < stashEnd) scale += stored * .9f;
                if (manualParry > T) { if (M(18)) scale *= 2; if (W == 15) scale += 1.5f * f.StatValue(Stat.Armor) / Atk; }
                if (W == 16 && stock > 0) { Ray(p, p + dir * 220, 16, Atk); stock--; }
                if (f.ReprisalReady) { scale *= 1 + .45f * f.Stack(Blessing.Reprisal); f.ReprisalReady = false; }
                if (end) scale *= 1 + .25f * f.Stack(Blessing.Tempo);
                if (bonusHit > 0) { scale += bonusHit * .01f; bonusHit = 0; }
                foreach (var e in Foes)
                {
                    if (!Near(e, p, reach)) continue;
                    if (plain && pose.Move == Motion.Slam)
                    {
                        if (!Near(e, p + dir * (reach * .59f), reach * .41f)) continue;
                    }
                    else if (line ? !On(e, p, z, plain ? 9 : 12) : (e.Pos - p).Unit.Dot(dir) < dot && (e.Pos - p).Length > 24) continue;
                    if (plain && hit == 0 && (K == 2 || K == 3))
                        s.Emit("weight", p, p + dir, (int)f.Slots[0], f.Id, f.ChainStep);
                    bool tip = (e.Pos - p).Length >= reach * .72f;
                    hit++;
                    float mult = scale * AttackBoost(source);
                    if (W == 13) mult *= 1 + .25f * Math.Min(4, hit - 1);
                    if (!plain && W == 12) heat = tip ? Math.Min(3, heat + 1) : 0;
                    if (W == 14 && tip) Pin(e.Pos);
                    if (W == 18 && idle >= 36) { Cold(e); Cold(e); }
                    if (W == 20 && cuts.Count < 3 && !cuts.Contains(e)) cuts.Add(e);
                    if (W == 29 && e != lastVictim) { paired = lastVictim; lastVictim = e; pairUntil = T + 240; if (paired == null) { V stitch = e.Pos; Later(120, () => { if (paired == null && e.Hp > 0) Ray(stitch, e.Pos, 21, Atk); }); } }
                    if (W == 31 && chainId == e.Id && T - repeat >= 180) { nextCrit = true; repeat = T; }
                    if (!plain && K == 3 && tip) e.Poise += 12;
                    if (!plain && W == 9) { if ((lastPoint - e.Pos).Length < 52) Blast(e.Pos, 66, Atk * .9f); else Show("crack", e.Pos); lastPoint = e.Pos; }
                    if (W == 10 && (e.Shred > 0 || count % 3 == 0) && ++heat >= 3) { Pool(e.Pos, 4, true); heat = 0; }
                    if (W == 25 && e.Hp / e.HpMax < .15f) mult *= e.Boss ? 1.8f : 100;
                    if (W == 26) mult *= hit > 1 ? 1.5f : 1;
                    if (W == 35 && tip) { float hp = e.Hp; Later(180, () => Hit(e, Math.Min(2.5f * Atk, (hp - e.Hp) * .25f))); }
                    if (K == 11 && tip) { if (W == 33 && Marked(e)) Gain(3); marks[e.Id] = T + 180; }
                    if (K == 8 && count % 2 == 0) Push(e, (p - e.Pos).Unit * 20);
                    if (K == 7 && (upper > 0 || count % 5 == 0)) { Fx.Interrupt(e, .36f, true); if (upper > 0) upper--; }
                    bool detonate = W == 8 && b.Depth >= 100 && T >= nuke;
                    if (K == 9 || K == 12) mult *= .5f;
                    bool critical = WeaponHit(e, mult, true);
                    if (source != null) Contact(source, e, dir, critical);
                    if (hit == 1) Rule(3, e.Pos, e);
                    if (detonate) { nuke = T + 480; SpellBlast(e.Pos, 178, 3 * Atk + 5 * Power); Show("nova", e.Pos, default, 178); }
                }
                if (K == 9 || K == 12)
                {
                    V from = z; float n = Atk * scale * .5f;
                    Later(K == 9 ? 13 : 23, () =>
                    {
                        V to = W == 36 ? P : p;
                        if (K == 12 && !pins.Remove(from)) return;
                        Ray(from, to, 16, n * (W == 36 && (to - p).Length > 45 ? 2 : 1), target =>
                        {
                            if (W == 27) { if (target.Boss) Move((target.Pos - P).Unit * 32); else Push(target, (P - target.Pos).Unit * 33); }
                            if (W == 28 && target.Shock > 0) { var other = Closest(target.Pos, 152, target); if (other != null) Bolt(other); }
                        });
                    });
                }
                if (W == 26 && hit == 1) Gain(8);
                if (hit > 0)
                {
                    Gain(8 + (M(5) ? 5 : 0) + (restoreHit ? 12 : 0)); restoreHit = false;
                    if (L(22) && b.Depth >= 60) f.Cd[1] = Math.Max(0, f.Cd[1] - 1);
                    nextCrit = bloodCrit = false; manualParry = 0;
                }
                if (W == 2) { if (hit == 0) { stored = Math.Min(2, (T < stashEnd ? stored : 0) + 1); stashEnd = T + 240; } else stored = 0; }
                missed = hit == 0; killEvent = f.Kills > kills; lastOrigin = p;
                if (source != null) Finish(source, z, dir);
            }
            bool WeaponHit(Enemy e, float scale, bool basic)
            {
                if (e.Hp <= 0) return false;
                if (Gift(LoomPerk.Concentrate))
                {
                    concentration = focusEnemy == e.Id ? Math.Min(5, concentration + 1) : 0;
                    focusEnemy = e.Id;
                    scale *= 1 + .08f * concentration;
                }
                if (e.Block > 0 && (P - e.Pos).Unit.Dot(e.Dir) > .2f)
                {
                    if (EdgeTrait(8)) { e.Block = 0; Show("breakGuard", e.Pos); }
                    else { scale *= .3f; Show("block", e.Pos); }
                }
                bool back = (P - e.Pos).Unit.Dot(e.Dir) < 0;
                int count = b.Flow.BasicCount;
                if (basic)
                {
                    if (chainId != e.Id) { chainId = e.Id; chain = 0; repeat = T; }
                    chain++;
                    if (!b.StarterWeapon && W == 3) { if (count % 2 == 1) Bleed(e); else if (back) Hit(e, e.Stacks * e.BleedDamage); }
                    if (W == 4) { if (count % 2 == 1) lastPoint = e.Pos; else { Ray(lastPoint, e.Pos, 16, .5f * Atk, Burn); Pool(e.Pos, 2, true); } }
                    if (W == 5) { if (chain > 1 && back != lastBack && T >= shadowReady) { shadowReady = T + 360; mark = T + 60; } lastBack = back; }
                    if (W == 21 && count % 5 == 0) Burn(e);
                    if (W == 24 && count % 2 == 0 && e.Stacks > 0) Bleed(e, 2);
                    if (W == 28) Bolt(e);
                    if (W == 30 && chain % 3 == 0) e.Vulnerable = 3;
                    if (W == 46) { if (count % 3 == 1) Bolt(e); else if (count % 3 == 2) Bleed(e); else Cold(e); }
                }
                if (!b.StarterWeapon && K == 3 && basic && count % 2 == 0) Fx.Shred(e, 1.4f, .15f);
                int parts = W == 1 ? 3 : 1;
                float damage = Atk * scale * (parts == 3 ? .4f : 1);
                float prior = e.Hp;
                if (M(4) && e.Hp >= e.HpMax) damage *= 1.45f;
                if (M(6)) damage *= 1 + .08f * e.Stacks;
                if (M(8)) { damage *= .9f; if (count % 3 == 0) Fx.Interrupt(e, .22f); }
                if (M(11) && back) Hit(e, e.Stacks * e.BleedDamage * 2);
                if (M(12) && back) e.Vulnerable = 2;
                if (M(13) && (P - e.Pos).Length > 60) Push(e, (P - e.Pos).Unit * 24);
                if (M(15) && (P - e.Pos).Length < 35) damage *= .85f;
                if (M(16)) damage *= 1 + .06f * Math.Min(chain, 5);
                if (M(17) && e.Shred > 0) damage += Atk * .55f;
                if (M(18) && manualParry > T) Push(e, (e.Pos - P).Unit * 55);
                if (M(19) && chain % 5 == 0) Fx.Interrupt(e, .6f);
                if (M(20) && e.Frozen > 0) { Hit(e, Atk * 1.3f); e.Frozen = 0; Show(Cue.Thaw, e.Pos); }
                if (M(29) && e.Burn > 0) Cold(e);
                if (M(30) && e.Stacks > 0) { e.Stacks--; Burn(e); Hit(e, .6f * Atk); }
                if (M(36) && missed) damage += .8f * Atk;
                if (M(37)) damage += f.StatValue(Stat.Armor) * .75f;
                if (basic && count % 3 == 0)
                {
                    if (M(3)) Burn(e);
                    if (M(23)) { var adj = Closest(e.Pos, 140, e); if (adj != null) Bolt(adj); }
                    if (M(35)) Push(e, (e.Pos - P).Unit * 66);
                }
                if (M(28) && basic && count % 5 == 0) Fx.Shred(e, 3, .3f);
                // Resolve attachments as one batch, then roll physical crit separately for each blade.
                if (M(0)) Bleed(e);
                if (M(7)) e.Wet = 3;
                if (M(2)) Cold(e);
                if (W == 40 && b.AnchorLife > 0 && OnAnchor(e)) e.Wet = 3;
                if (M(1) || L(20) && b.Depth >= 35) Bolt(e);
                if (W == 29 && paired != null && pairUntil > T && (e == lastVictim || e == paired)) Hit(e == paired ? lastVictim : paired, damage * .3f);
                if (mark > T) damage *= 1.3f;
                if (e.Hp > 0) InfuseBlade(e, back);
                directHits = EdgeTrait(12) ? directHits + 1 : 0;
                bool forced = directHits == 6 || EdgeTrait(6) && (e.Shock > 0 || e.Paralyzed > 0);
                if (directHits == 6) directHits = 0;
                float chance = f.StatValue(Stat.Crit) + (EdgeTrait(5) && Closest(e.Pos, 110, e) == null ? 25 : 0);
                float critPower = (f.StatValue(Stat.Multiplier) + (EdgeTrait(11) ? 18 * e.Stacks : 0)) * .01f;
                float direct = 0;
                bool critical = false;
                for (int i = 0; i < parts && e.Hp > 0; i++)
                {
                    if (parts == 3 && !b.Split && i > 0) { if (M(0)) Bleed(e); if (M(2)) Cold(e); if (M(1)) Bolt(e); }
                    bool crit = forced || nextCrit || bloodCrit && e.Stacks > 0 || f.Hunt > 0 && e.Stacks >= 3 || M(33) && e.Hp < .3f * e.HpMax || s.Roll(100) < chance;
                    float value = damage * (crit ? critPower : 1);
                    if (Hit(e, value, crit) > 0) { direct += value; critical |= crit; }
                    if (crit && M(21) && e.Burn > 0 && T >= fireReady) { Pool(e.Pos, 2, true); fireReady = T + 180; }
                    if (M(38)) Spell(e, .35f * Power);
                }
                if (direct > 0) BladeAfterHit(e, direct, critical);
                if (M(32) && parts > 1) { var adj = Closest(e.Pos, 150, e); if (adj != null) Hit(adj, damage * .5f); }
                if (M(26)) Delay(e.Pos, 72, 44, (prior - e.Hp) * .4f);
                if (bloodRush > T || M(34) && f.Hp <= 2) s.combat.Vitals.Drain(f, e, (prior - e.Hp) * .45f);
                if (e.Hp <= 0)
                {
                    if (W == 34 && Marked(e)) souls = Math.Min(3, souls + 1);
                    if (M(22) && e.Stacks > 0) { var adj = Closest(e.Pos, 150, e); if (adj != null) Bleed(adj, e.Stacks); }
                    if (M(39) && ++shotsHit % 4 == 0) Heal();
                }
                return critical;
            }
            bool lastBack, turn, restoreHit;
            int mark, shadowReady, fireReady;
            V lastOrigin;
            void Spell(Enemy e, float damage)
            {
                bool c = L(11) && s.Roll(100) < f.StatValue(Stat.Crit);
                Hit(e, damage * (c ? f.StatValue(Stat.Multiplier) * .01f : 1), c);
            }
            void SpellBlast(V p, float radius, float damage)
            {
                Show("quake", p, default, radius);
                foreach (var e in Foes) if (Near(e, p, radius)) Spell(e, damage);
            }
            void Pin(V z)
            {
                pins.Add(z); Show("star", z);
                if (pins.Count < 3) return;
                for (int i = 0; i < 3; i++) Ray(pins[i], pins[(i + 1) % 3], 19, Atk * .55f, Bolt);
                pins.Clear();
            }
            bool OnAnchor(Enemy e) => (Court.Nearest(b.Anchor, P, e.Pos) - b.Anchor).Length < 40;
            void Recall(V p, float amount)
            {
                foreach (var q in pins) { Ray(q, p, 14, amount); }
                pins.Clear();
            }
        }
    }
}
