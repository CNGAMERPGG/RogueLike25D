using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView : IStatusCanvas
    {
        void IStatusCanvas.Crystal(Vector2 p, Color c, float width, float height) => Glyph(Sigil.Crystal, p, c, width, height);
        void IStatusCanvas.Stroke(Vector2 a, Vector2 b, float width, Color c) => Line(a, b, width, c);
        void IStatusCanvas.Spark(Vector2 p, Color c, float r) => Glint(p, c, r);
        void IStatusCanvas.Circle(Vector2 p, float r, float width, Color c, float squash) => Ring(p, r, width, c, squash);
        void IStatusCanvas.Debris(Vector2 p, Color c, float t, int count, float range) => Fragments(p, c, t, count, range);

        // IMGUI uses positive Y down. Sample the simulation clock, including during hit stop.
        Vector2 localFoot;
        float Beat => State.Tick / (float)BladeSession.Hz;
        static readonly Color Blood = new Color(1, .085f, .24f), Ice = new Color(.34f, .87f, 1),
            Shock = new Color(.78f, .51f, 1), Orchid = new Color(1, .39f, .83f), Leaf = new Color(.39f, 1, .56f);
        static readonly Vector2 Up = Vector2.down;
        // Other classes can implement these hooks in separate partials. No speculative combat states.
        partial void ClassMarks(Enemy target, Vector2 foot, float height);
        partial void ClassAura(Fighter owner, Vector2 foot);
        partial void ClassReaction(Cue cue, Vector2 from, Vector2 to, float progress);

        void FootMeters(Fighter f, Vector2 p)
        {
            float x = Mathf.Clamp(Mathf.Round(p.x), 54, w - (f.Dodges < Fighter.MaxDodges ? 79 : 54));
            float y = Mathf.Min(Mathf.Round(p.y) + 18, h - 51);
            for (int i = 0; i < Fighter.MaxDodges; i++)
            {
                bool ready = i < f.Dodges;
                float fill = ready ? 1 : i == f.Dodges ? Mathf.Clamp01(1 - f.Cd[4] / f.DodgeInterval) : 0;
                float left = x + (i - Fighter.MaxDodges * .5f) * 39 + 1;
                Box(left, y, 37, 11, ink);
                Box(left + 2, y + 2, 33, 7, teal);
                Box(left + 2, y + 2, Mathf.Round(fill * 33), 7, ready ? mint : gold);
                if (ready) Box(left + 3, y + 2, 31, 2, ivory);
                else if (fill > .05f) Box(left + Mathf.Round(fill * 33), y + 1, 2, 9, ivory);
            }
            if (f.Dodges < Fighter.MaxDodges)
            {
                Box(x + 41, y - 5, 35, 21, Fade(ink, .9f));
                FloatText((Mathf.Ceil(f.Cd[4] * 10) / 10).ToString("0.0"), x + 58, y + 5, gold, 15);
            }
            y += 13;
            if (f.Stagger > 0) { Bar(x - 27, y, 54, 7, f.Stagger / .32f, red); y += 9; }
            if (f.Forge != null && f.Forge.MoonCharge > 0)
            {
                Bar(x - 52, y, 104, 8, f.Forge.MoonCharge, violet);
                y += 10;
            }
            if (f.ChargeSlot == 1 && f.Forge?.Loom?.IsJourney == true)
                Bar(x - 52, y, 104, 9, f.Charge, f.Charge >= 1 ? mint : gold);
            else if (f.ChargeSlot > 0) Bar(x - 52, y, 104, 9, f.Charge / (f.Forge == null ? .84f : f.Forge.Art == 1 ? 1.2f : f.Forge.Art == 14 ? 2 : 1), gold);
            else if (f.ChainWindow > 0)
            {
                int total = WeaponProfile.Count(f.Slots[0]);
                for (int j = 0; j < total; j++)
                {
                    float left = x + (j - total * .5f) * 14;
                    Box(left, y, 12, 6, ink);
                    if (j <= f.ChainStep) Box(left + 1, y + 1, 10, 4, j == f.ChainStep && f.Winding ? gold : WeaponColor(f.Slots[0]));
                }
            }
        }

        enum Sigil { Drop, Frost, Bolt, Armor, Target, Fracture, Clock, Stun, Crystal, Bloom }
        // Point-filtered 7x7 glyphs, lazily cached across rooms. 2 = hot facet, 3 = shaded edge.
        static readonly string[] statusGlyphs = {
            "0001000"+"0001000"+"0011100"+"0011100"+"0121110"+"0111130"+"0033300",
            "0002000"+"0101010"+"0011100"+"1112111"+"0011100"+"0101010"+"0002000",
            "0000111"+"0001120"+"0011200"+"0111110"+"0002100"+"0021000"+"0110000",
            "2220122"+"1110111"+"1101111"+"1100011"+"0110110"+"0100110"+"0001000",
            "0001000"+"0011100"+"0100010"+"1102011"+"0100010"+"0011100"+"0001000",
            "1100011"+"0100010"+"0010100"+"0002000"+"0010100"+"0100010"+"1100011",
            "2222222"+"0100010"+"0011100"+"0001000"+"0010100"+"0111110"+"1111111",
            "0001000"+"0002000"+"0022200"+"1222221"+"0022200"+"0002000"+"0001000",
            "0002000"+"0022100"+"0222110"+"2211113"+"2111133"+"0111330"+"0013300",
            "0001000"+"0011100"+"0111110"+"1111111"+"0111110"+"0011100"+"0001000"
        };
        readonly Texture2D[] sigils = new Texture2D[statusGlyphs.Length];
        void DisposeStatus() { foreach (var tex in sigils) if (tex) UnityEngine.Object.Destroy(tex); }
        void Glyph(Sigil icon, Vector2 p, Color tint, float width, float height = 0)
        {
            int i = (int)icon;
            if (!sigils[i])
            {
                var tex = new Texture2D(7, 7, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                for (int j = 0; j < 49; j++)
                {
                    char k = statusGlyphs[i][j];
                    tex.SetPixel(j % 7, 6 - j / 7, k == '0' ? Color.clear : k == '3' ? new Color(.48f,.56f,.72f) :
                        k == '2' ? Color.white : new Color(.83f,.86f,.95f));
                }
                tex.Apply(false, true); sigils[i] = tex;
            }
            if (height == 0) height = width;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(Mathf.Round(p.x - width / 2), Mathf.Round(p.y - height / 2), width, height), sigils[i]);
            GUI.color = Color.white;
        }
        void Glint(Vector2 p, Color c, float r)
        {
            Glyph(Sigil.Bloom, p, Fade(c, c.a * .18f), r * 2);
            Glyph(Sigil.Stun, p, c, r * 1.35f, r * 1.65f);
            Box(p.x - 1.5f, p.y - 1.5f, 3, 3, Fade(Color.white, c.a));
        }
        void StatusRow(Enemy e, Vector2 p)
        {
            int count = (e.Stacks > 0 ? 1 : 0) + (e.Shred > 0 ? 1 : 0) + (e.Frozen > 0 ? 1 : 0) +
                (e.Paralyzed > 0 ? 1 : 0) + (e.WeakOwner != 0 ? 1 : 0) + (e.Vulnerable > 0 ? 1 : 0);
            string tell = e.Block > 0 ? "架盾" : e.Feint > 0 ? "佯攻" :
                e.Windup > 0 && e.Attack == Pattern.Heavy ? "重扫" : e.Boss ? "巨钳守卫  ·  " + e.PhaseNumber : "";
            if (tell.Length > 0) FloatText(tell, p.x, p.y - (count > 0 ? 22 : 3), gold, 16);
            float left = Mathf.Clamp(p.x - count * 21 * .5f, 2, w - count * 21 - 2);
            void Mark(Sigil icon, Color tint)
            {
                Box(left, p.y - 10, 20, 20, Fade(ink, .94f));
                Glyph(icon, new Vector2(left + 10, p.y), tint, 14);
                left += 21;
            }
            if (e.Stacks > 0)
            {
                Mark(Sigil.Drop, Blood);
                for (int j = 0; j < e.Stacks; j++) Box(left - 19 + j * 6, p.y + 7, 4, 3, red);
            }
            if (e.Frozen > 0) Mark(Sigil.Frost, FrostPresentation.Ice);
            if (e.Paralyzed > 0) Mark(Sigil.Bolt, gold);
            if (e.Shred > 0) Mark(Sigil.Armor, gold);
            if (e.WeakOwner != 0) Mark(Sigil.Target, red);
            if (e.Vulnerable > 0) Mark(Sigil.Fracture, Orchid);
        }
        Color? StatusTint(Enemy e)
        {
            if (e.Frozen > 0) return FrostPresentation.Tint;
            if (e.Paralyzed > 0) return Fade(gold, State.Tick % 8 < 4 ? .42f : .16f);
            return null;
        }
        void Current(Vector2 a, Vector2 b, Color c, float strength, int segments = 8)
        {
            var delta = b - a;
            var side = new Vector2(-delta.y, delta.x).normalized * Mathf.Min(10, delta.magnitude * .17f);
            var last = a;
            for (int i = 1; i <= segments; i++)
            {
                var next = a + delta * (i / (float)segments);
                if (i != segments) next += side * ((i % 2 == 0 ? 1 : -1) * (.66f + .34f * Mathf.Sin(i * 7.9f + State.Tick / 3)));
                Line(last, next, 12, Fade(c, strength * .22f));
                Line(last, next, 5, Fade(c, strength));
                Line(last, next, 2, Fade(Color.white, strength));
                last = next;
            }
        }

        void EnemyStatus(Enemy e, Vector2 foot, float size)
        {
            var center = foot + Up * (.45f * size);
            float time = Beat + e.Id * .41f;
            float r = Mathf.Min(size * .52f, 78);
            if (e.Boss && e.Poise > 0)
                for (int i = 0; i < 10; i++)
                {
                    var ray = Rotate(Vector2.right, i * .314f + .15f);
                    var at = foot + new Vector2(ray.x * r, ray.y * 22);
                    Line(at, at + new Vector2(ray.x * 10, ray.y * 6), 6, e.Poise > i * 10 ? gold : ink);
                }
            if (e.Air > 0)
            {
                var basePoint = ScreenPoint(e.Pos);
                for (int i = -1; i <= 1; i++)
                {
                    var a = basePoint + Vector2.right * (i * r * .74f);
                    Line(a, a + Up * Mathf.Max(0, a.y - foot.y + i * 6), 4, Fade(ivory, .68f));
                }
            }
            else if (e.Stun > 0 && e.Frozen <= 0 && e.Paralyzed <= 0)
                for (int i = 0; i < 3; i++)
                {
                    float angle = time * 9 + i * 2.094f;
                    Glint(foot + Up * (size - 5) + new Vector2(Mathf.Cos(angle) * 24, Mathf.Sin(angle) * 6),
                        e.Stun > .14f ? gold : ivory, 9);
                }
            if (e.Frozen > 0) FrostPresentation.DrawShell(this, foot, size, e.Frozen);
            if (e.Stacks > 0)
            {
                for (int j = 0; j < e.Stacks; j++)
                {
                    var a = center + new Vector2(10 * j - 15, 10);
                    var b = a + new Vector2(14, -21);
                    Line(a, b, 6, new Color(.34f, .015f, .083f));
                    Line(a, b, 3, Blood);
                    float u = Mathf.Repeat(time * 2 + j * .33f, 1);
                    Glyph(Sigil.Drop, a + Vector2.up * (u * u * size * .36f), Fade(Blood, 1 - u * u), 9, 13);
                }
                if (Self.Hunt > 0) Arc(center, Vector2.left, r, 1.23f, 5, Blood, true);
            }
            if (e.WeakOwner != 0) Glint(center - new Vector2(e.Dir.X, e.Dir.Y) * (.72f * r), Blood, 16);
            if (e.Vulnerable > 0)
                for (int i = 0; i < 4; i++)
                {
                    var ray = Rotate(Vector2.right, i * 1.57f + .785f);
                    var pt = center + ray * (r - 3 + 4 * Mathf.Sin(time * 10));
                    Line(pt, pt + Rotate(ray, .77f) * 12, 4, Orchid);
                    Line(pt, pt + Rotate(ray, -.77f) * 12, 4, Orchid);
                }
            if (e.Paralyzed > 0)
                for (int j = -1; j <= 1; j += 2)
                {
                    var at = center + Vector2.right * (j * r * .83f);
                    Current(at + Up * 24, at - Up * 28, gold, .98f, 5);
                }
            ClassMarks(e, foot, size);
        }

        void GuardArc(Fighter f, Vector2 center)
        {
            var facing = new Vector2(f.GuardFacing.X, f.GuardFacing.Y).normalized;
            if (facing.sqrMagnitude < .1f) facing = new Vector2(f.Aim.X, f.Aim.Y).normalized;
            const float half = Mathf.PI * .5f;
            float r = 34 * zoom;
            bool perfect = f.PerfectGuardTicks > 0;
            Arc(center, facing, r, half, 9, Fade(ink, .75f));
            Arc(center, facing, r, half, 5, perfect ? gold : mint);
            Glyph(Sigil.Armor, center + facing * r, perfect ? ivory : mint, 17);
            if (!perfect) return;
            // Keep the block angle fixed while the outer rim counts down the perfect window.
            float remaining = Mathf.Clamp01((float)f.PerfectGuardTicks / WeavePlan.PerfectTicks);
            Arc(center, facing, r + 9, half * remaining, 4, ivory);
        }

        void PlayerStatus(Fighter f, Vector2 p)
        {
            if (f.Hp <= 0) return;
            var center = p + Up * 18 * zoom;
            float r = zoom * 27;
            if (f.Return > 0)
            {
                var ghost = ScreenPoint(f.Origin);
                GUI.color = Fade(Shock, .32f + .09f * Mathf.Sin(Beat * 6));
                SpriteAt(0, 0, ghost, HeightAt(f.Origin, 39), f.Aim.X < 0);
                GUI.color = Color.white;
                Arc(ghost, Up, 23, Mathf.PI * f.Return / 3, 3, Shock);
            }
            if (f.Guard > 0)
            {
                if (f.Forge?.Weave != null) GuardArc(f, center);
                else Ring(center, r, 4, gold);
            }
            if (f.Shield > 0 || f.Scale > 0)
            {
                bool store = f.Scale > 0;
                Color tint = store ? gold : mint;
                Ring(center, r, 7, Fade(tint, .24f));
                for (int i = 0; i < 8; i++)
                {
                    var a = Rotate(Up, i * Mathf.PI / 4 + Beat * .46f);
                    var b = Rotate(a, .66f);
                    Line(center + a * r, center + b * r, 3, tint);
                    if (store || i % 2 == 0) Glyph(Sigil.Crystal, center + (a + b) * (.47f * r), tint, store ? 9 + f.Stored * .04f : 8, 13);
                }
                if (store && f.Shield > 0) Arc(center, Vector2.up, r + 6, 1.1f, 4, mint, true);
            }
            if (f.Debt > 0)
            {
                var clock = center + new Vector2(-r - 7, -31);
                Box(clock.x - 12, clock.y - 12, 24, 24, ink);
                Glyph(Sigil.Clock, clock, red, 21);
                Glyph(Sigil.Drop, clock + Vector2.up * (12 + 17 * (1 - Mathf.Repeat(f.DebtTime, 1))), Blood, 9);
            }
            if (f.Fury > 0)
                for (int i = 0; i < 10 && (i + 1) * 10 <= f.Fury; i++)
                {
                    float angle = i * .26f - 1.17f;
                    var a = new Vector2(Mathf.Sin(angle) * 30, -Mathf.Cos(angle) * 14);
                    Line(p + a, p + a * 1.23f, 3, gold);
                }
            if (f.Fury >= 100 || f.RallyTime > 0)
                for (int i = 0; i < 4; i++)
                {
                    float phase = Mathf.Repeat(Beat * 1.65f + i * .25f, 1);
                    var at = center + new Vector2((i % 2 == 0 ? -1 : 1) * 32, 15 - phase * 56);
                    var c = Fade(gold, Mathf.Sin(phase * Mathf.PI));
                    if (f.RallyTime > 0)
                    {
                        Line(at + new Vector2(-7, 6), at, 3, c);
                        Line(at + new Vector2(7, 6), at, 3, c);
                    }
                    else Glyph(Sigil.Crystal, at, c, 8, 21);
                }
            if (f.Hunt > 0) Arc(p, Up, 35, 1.23f, 4, Blood, true);
            if (f.Waves > 0) Arc(center, new Vector2(f.Aim.X, f.Aim.Y), r + 5, .62f, 3, mint, true);
            if (f.Fast > 0 && f.Rank(Skill.Triple) > 0)
                for (int j = 0; j < f.Fast; j++) Glyph(Sigil.Bolt, center + new Vector2(-37, j * 11 - 12), mint, 11);
            ClassAura(f, p);
        }

        void Imbue(Fighter f, Vector2 hand, Vector2 tip)
        {
            if (f.Forge != null) ForgeEdge(f,hand,tip);
            bool electric = f.Forge != null ? f.Forge.Has(3,1) || f.Forge.Weapon == 28 : f.Thunder > 0 || f.Rank(Skill.Lightning) > 0 || f.Slots[0] == Skill.Magic;
            if (electric && (f.Thunder > 0 || State.Tick % 42 < 12 || f.InBasic))
                Current(hand, tip, Shock, f.Thunder > 0 ? .94f : .63f, 5);
            if (f.FocusTime > 0 && f.Stack(Blessing.Focus) > 0)
            {
                Line(hand, tip, 2, gold);
                Glint(Vector2.Lerp(hand, tip, Mathf.Repeat(Beat * 2, 1)), gold, 11);
            }
            if (f.RallyTime > 0) Glint(hand, gold, 13);
            if (f.ReprisalReady || f.ReadyStrike || f.Counter > 0) Glint(tip, mint, 16 + 3 * Mathf.Sin(Beat * 12));
        }

        void Fragments(Vector2 p, Color c, float t, int count, float range)
        {
            for (int i = 0; i < count; i++)
            {
                var d = Rotate(Up, i * 2.4f);
                var q = p + d * (range * Mathf.Sqrt(t) * (.57f + .21f * (i % 3))) + Vector2.up * (t * t * 29 - 16 * t);
                Glyph(Sigil.Crystal, q, Fade(i % 3 == 0 ? ivory : c, 1 - t * t), (1 - t) * 9 + 3, 5 + i % 4 * 3);
            }
        }
        static bool GroundCue(Cue e) => e.Kind == "ripple" || e.Kind == "crack" || e.Kind == "push";
        void StatusImpact(Cue e, Vector2 p, Vector2 b, float t)
        {
            float fade = 1 - t;
            var center = p + Up * (17 * zoom);
            var target = b + Up * (17 * zoom);
            var dir = (b - p).normalized;
            var side = new Vector2(-dir.y, dir.x);
            switch (e.Kind)
            {
                case "bolt":
                    if ((BoltStyle)(int)e.Value == BoltStyle.Strike)
                    {
                        var sky = target + new Vector2(17, -136);
                        Current(sky, target, Shock, fade);
                        Current(Vector2.Lerp(sky, target, .54f), target + new Vector2(-38, -23), Shock, fade, 4);
                        Glint(target, Fade(Shock, fade), 28);
                    }
                    else Current(center, target, (BoltStyle)(int)e.Value == BoltStyle.Conduct ? Blood : Shock, fade, 10);
                    break;
                case "conduct":
                    Ring(center, 19 + t * 38, 4, Fade(Blood, fade));
                    Glyph(Sigil.Bolt, center, Fade(gold, fade), 22, 32);
                    break;
                case "weakHit": case "hunt":
                    for (int j = -1; j <= 1; j += 2)
                    {
                        var ray = new Vector2(.85f * j, 1);
                        Line(center - ray * (13 + t * 24), center + ray * (13 + t * 24), 6, Fade(Blood, fade));
                        Line(center - ray * 25, center + ray * 25, 2, Fade(ivory, fade));
                    }
                    if (e.Kind == "weakHit") Glint(center, Fade(gold, fade), 24);
                    break;
                case Cue.Thaw: FrostPresentation.Shatter(this, center, t); break;
                case "shred": Fragments(center, gold, t, 7, 41); break;
                case "breakGuard": Fragments(center, gold, t, 18, 118); break;
                case "resist":
                    Arc(center, Up, 79 + 18 * t, 1.4f, 6, Fade(ivory, fade), true);
                    Glyph(Sigil.Armor, center + Up * 80, Fade(gold, fade), 32);
                    break;
                case "land": case "wall":
                    if (e.Kind == "wall" && t < .42f) break;
                    float u = e.Kind == "wall" ? (t - .42f) / .58f : t;
                    Ring(p, 10 + u * 44, 4, Fade(ivory, 1 - u), .44f);
                    Fragments(p, gold, u, 9, 49); break;
                case "push":
                    for (int j = -1; j <= 1; j += 2)
                        Line(Vector2.Lerp(p, b, t * .55f) + side * j * 13, Vector2.Lerp(p, b, Mathf.Min(1, t * 1.4f)) + side * j * 13, 3, Fade(ivory, fade));
                    break;
                case "crack":
                    float r = e.Value * zoom;
                    Ring(p, r, 3, Fade(gold, Mathf.Min(.74f, fade * 5)));
                    for (int i = 0; i < 7; i++)
                    {
                        var ray = Rotate(Up, i * .898f);
                        var mid = p + Rotate(ray, .23f) * (.44f * r);
                        var color = Fade(gold, Mathf.Min(.62f, fade * 3));
                        Line(p + ray * 17, mid, 3, color);
                        Line(mid, p + ray * (.89f * r), 3, color);
                    }
                    break;
                case "rupture":
                    Ring(p, e.Value * zoom * Mathf.Min(1, .54f + t), 6, Fade(gold, fade));
                    for (int i = 0; i < 16; i++)
                    {
                        var q = p + Rotate(Up, i * 2.4f) * e.Value * zoom * (.26f + .21f * (i % 4));
                        float height = Mathf.Sin(t * Mathf.PI) * (54 + 17 * (i % 3));
                        Glyph(Sigil.Crystal, q + Up * (height / 2), Fade(gold, fade), 23, height + 1);
                    }
                    Fragments(p, ivory, t, 15, 157); break;
                case "ripple": case "wake":
                    bool burst = e.Kind == "wake";
                    Line(p, b, burst ? 20 : 5, Fade(Ice, burst ? fade * .5f : .65f));
                    for (int j = 1; j < 5; j++)
                    {
                        var origin = Vector2.Lerp(p, b, j / 5f);
                        Ring(origin, burst ? 16 + 36 * t : 5 + 14 * t, 2, Fade(Ice, burst ? fade : .8f), .47f);
                        if (burst) Fragments(origin, Ice, t, 4, 39);
                    }
                    break;
                case "echoHit":
                    Line(center, target, 8, Fade(mint, fade * .51f));
                    Glint(Vector2.Lerp(center, target, t), Fade(mint, fade), 14); break;
                case "riposte":
                    if (t < .24f) break;
                    Line(center, target + dir * 26, 8, Fade(mint, fade));
                    Line(center, target + dir * 26, 3, Fade(ivory, fade));
                    Glint(target, Fade(ivory, fade), 17); break;
                case "weave":
                    if ((WeaveMove)e.Value == WeaveMove.Refresh && MatchFeed.Find(State, e.Owner)?.Forge?.Loom?.IsJourney == true)
                        FloatText("已刷新", p.x, p.y - 80 - t * 19, Fade(mint, 1 - t * t), 19);
                    break;
                case "evade":
                    GUI.color = Fade(mint, fade * .57f);
                    SpriteAt(0, 2, Vector2.Lerp(p, b, t), 39 * zoom, dir.x < 0);
                    GUI.color = Color.white;
                    Arc(center, dir, 25 + t * 39, 1.33f, 6, Fade(mint, fade), true);
                    var evader = MatchFeed.Find(State, e.Owner)?.Forge;
                    if (e.Value == 1 && evader?.Weave != null)
                        FloatText(evader.Loom?.IsJourney == true ? "完美闪避" : "完美闪避 +1", p.x, p.y - 115 - t * 32, Fade(mint, 1 - t * t), 23);
                    break;
                case "store": case "cleanse":
                    Fragments(center, e.Kind == "store" ? gold : Blood, fade, 9, 54); break;
                case "releaseScale":
                    Arc(center, dir, (47 + t * 86) * zoom, 1.52f, 13, Fade(gold, fade), true);
                    Fragments(center + dir * 54, gold, t, 10, 55 + e.Value * .42f); break;
                case "absorb":
                    Arc(center, dir, 27 * zoom, 1.19f, 11, Fade(ivory, fade), true);
                    Fragments(center + dir * 46, mint, t, e.Value <= 0 ? 11 : 4, 41); break;
                case "drain":
                    foreach (var f in State.Players) if (f.Id == e.Owner) target = ScreenPoint(f.Pos) + Up * (17 * zoom);
                    var dot = Vector2.Lerp(center, target, t) + Up * (51 * Mathf.Sin(t * Mathf.PI));
                    Glyph(Sigil.Drop, dot, t < .83f ? Blood : Leaf, 13, 19);
                    Glint(dot, Fade(ivory, .86f), 7); break;
                case "recover": case "spring":
                    foreach (var f in State.Players) if (f.Id == e.Owner) p = ScreenPoint(f.Pos);
                    Ring(p, 25 + t * 17, 3, Fade(Leaf, fade), .41f);
                    for (int i = -1; i <= 1; i++)
                    {
                        var q = p + new Vector2(i * 29, -32 - t * 56 + Mathf.Abs(i) * 12);
                        Box(q.x - 3, q.y - 9, 6, 18, Fade(Leaf, fade));
                        Box(q.x - 9, q.y - 3, 18, 6, Fade(Leaf, fade));
                    }
                    break;
                default: ClassReaction(e, p, b, t); break;
            }
        }
    }
}
