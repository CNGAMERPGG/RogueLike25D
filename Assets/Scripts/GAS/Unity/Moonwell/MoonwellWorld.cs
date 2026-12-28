using System.Collections.Generic;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    public sealed partial class MoonwellGame
    {
        // Source rectangles and foot pivots on the five approved Moonwell sheets.
        readonly int[,] frames ={
            {14,0,435,424,272,400},
            {448,0,862,424,708,395},
            {888,0,1289,424,1145,395},
            {1346,0,1748,424,1580,411},
            {13,460,435,865,269,837},
            {448,460,855,868,704,833},
            {892,460,1292,867,1148,833},
            {1344,460,1745,865,1582,845},
            {23,0,430,422,213,383},
            {452,0,799,418,665,383},
            {903,0,1250,414,1108,383},
            {1354,0,1763,420,1546,383},
            {22,464,466,874,177,822},
            {470,460,898,860,629,822},
            {904,460,1328,860,1073,822},
            {1350,469,1754,864,1536,822},
            {15,25,456,414,228,356},
            {478,25,902,418,662,355},
            {907,25,1329,421,1102,345},
            {1330,25,1747,420,1567,346},
            {0,489,410,856,243,799},
            {424,490,870,850,659,802},
            {886,490,1340,845,1104,802},
            {1350,490,1774,850,1566,798},
            {0,0,442,439,204,344},
            {444,0,886,439,648,344},
            {887,0,1329,439,1090,344},
            {1331,0,1773,439,1534,344},
            {0,444,442,883,196,796},
            {444,444,886,883,632,796},
            {887,444,1329,883,1086,796},
            {1331,444,1773,883,1541,796},
            {0,0,442,439,219,355},
            {444,0,886,439,662,355},
            {887,0,1329,439,1108,355},
            {1331,0,1773,439,1547,355},
            {0,444,442,883,221,799},
            {444,444,886,883,663,799},
            {887,444,1329,883,1080,799},
            {1331,444,1773,883,1551,799}
        };
        readonly int[] heights = { 290, 267, 233, 210, 330 };
        readonly List<Cue> visuals = new List<Cue>();
        float scale, w, h, zoom;
        Vector2 focus;
        void Resize()
        {
            scale = Mathf.Max(.01f, Mathf.Min(Screen.width / 1440f, Screen.height / 810f));
            w = Screen.width / scale; h = Screen.height / scale;
            zoom = wide ? Mathf.Min(w / Court.Width, h / Court.Height) : Mathf.Max(1440f / 760, w / Court.Width, h / Court.Height);
        }
        void Follow(float blend)
        {
            var p = Self.Pos; float x = w / (2 * zoom), y = h / (2 * zoom);
            var next = new Vector2(Mathf.Clamp(p.X, x, Court.Width - x), Mathf.Clamp(p.Y - 19, y, Court.Height - y));
            focus = Vector2.Lerp(focus, next, blend);
        }
        Vector2 ScreenPoint(V p)
        {
            var center = wide ? new Vector2(Court.Width * .5f, Court.Height * .5f) : focus;
            return (new Vector2(p.X, p.Y) - center) * zoom + new Vector2(w / 2, h / 2);
        }
        void SpriteAt(int type, int frame, Vector2 p, float size, bool left = false, Color? flash = null)
        {
            var sheet = Body(type); int i = type * 8 + frame;
            float l = frames[i, 0], u = frames[i, 1], r = frames[i, 2], b = frames[i, 3], px = frames[i, 4], py = frames[i, 5], s = size / heights[type];
            var dst = new Rect(p.x + (left ? px - r : l - px) * s, p.y + (u - py) * s, (r - l) * s, (b - u) * s);
            var uv = new Rect((left ? r : l) / sheet.width, 1 - b / sheet.height, (left ? l - r : r - l) / sheet.width, (b - u) / sheet.height);
            GUI.DrawTextureWithTexCoords(dst, sheet, uv);
            if (flash.HasValue)
            {
                GUI.color = flash.Value;
                GUI.DrawTextureWithTexCoords(dst, Mask(type), uv);
                GUI.color = Color.white;
            }
        }
        void Line(Vector2 a, Vector2 b, float width, Color c)
        {
            var d = b - a; if (d.sqrMagnitude < .1f) return;
            var old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(a, Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one);
            Box(0, -width / 2, d.magnitude, width, c); GUI.matrix = old;
        }
        void Ring(Vector2 p, float r, float thick, Color c, float squash = 1)
        {
            var last = p + Vector2.right * r;
            for (int i = 1; i <= 24; i++)
            {
                float t = i * Mathf.PI / 12;
                var pt = p + new Vector2(Mathf.Cos(t), Mathf.Sin(t) * squash) * r;
                Line(last, pt, thick, c); last = pt;
            }
        }
        RenderTexture courtLayer;
        Texture FloorLayer()
        {
            if (courtLayer && courtLayer.IsCreated()) return courtLayer;
            if (!courtLayer) courtLayer = new RenderTexture(room.width, room.height, 0, RenderTextureFormat.ARGB32);
            var shader = Resources.Load<Shader>("Moonwell/CourtLayers");
            var layout = new Material(shader);
            var a = Court.PoolCenters[0]; var b = Court.PoolCenters[1];
            layout.SetVector("_Ponds", new Vector4(a.X, a.Y, b.X, b.Y));
            layout.SetFloat("_Scale", Court.PondScale);
            var prior = RenderTexture.active;
            Graphics.Blit(room, courtLayer, layout);
            RenderTexture.active = prior;
            Destroy(layout);
            return courtLayer;
        }
        // Anchor upright sprites at the feet. The back of the court reads slightly farther away.
        float HeightAt(V pos, float units) => zoom * units * Mathf.Lerp(.91f, 1.09f, pos.Y / Court.Height);
        void World()
        {
            var top = ScreenPoint(default);
            GUI.DrawTexture(new Rect(top.x, top.y, Court.Width * zoom, Court.Height * zoom), FloorLayer());
            Pillars();
            foreach (var pos in State.Arrivals)
            {
                var p = ScreenPoint(pos);
                var t = State.WaveDelay / (float)BladeSession.ArrivalTicks;
                Ring(p, 25 * zoom, 4, Fade(gold, .9f), .70f);
                Ring(p, (26 + t * 27) * zoom, 3, Fade(gold, 1 - t), .70f);
                for (int j = -1; j <= 1; j++)
                    Line(p + Vector2.right * j * 16, p + new Vector2(j * 16, -(1 - t) * (j == 0 ? 95 : 63)), 5, Fade(ivory, .65f));
            }
            if (Mode == Phase.Cleared) Shrine();
            foreach (var e in State.Enemies) if (e.Windup > 0) Warn(e);
            foreach (var wave in State.Waves) DrawWave(wave);
            foreach (var e in State.Enemies)
            {
                var p = ScreenPoint(e.Pos);
                if (!wide && (p.x < 0 || p.x > w || p.y < 0 || p.y > h))
                {
                    var mid = new Vector2(w / 2, h / 2); var d = p - mid;
                    var at = mid + d * Mathf.Min((w / 2 - 38) / Mathf.Max(.01f, Mathf.Abs(d.x)), (h / 2 - 110) / Mathf.Max(.01f, Mathf.Abs(d.y)));
                    var unit = d.normalized; var side = new Vector2(-unit.y, unit.x);
                    Color tint = e.Ranged ? gold : red;
                    Line(at - unit * 10 - side * 7, at, 4, tint); Line(at - unit * 10 + side * 7, at, 4, tint);
                    continue;
                }
                if (e.Travel > 0)
                {
                    var start = ScreenPoint(e.Start);
                    var tint = e.Pushed ? mint : red;
                    Line(start, p, 23, Fade(tint, .38f));
                    Line(start, p, 4, ivory);
                    GUI.color = Fade(tint, .4f);
                    SpriteAt(e.Ranged ? 4 : 3, 6, Vector2.Lerp(start, p, .57f), HeightAt(e.Pos, e.Boss ? 112 : e.Ranged ? 40 : 34), e.Dir.X < 0);
                    GUI.color = Color.white;
                }
                float size = HeightAt(e.Pos, e.Boss ? 112 : e.Ranged ? 40 : 34);
                Ring(p, e.Radius * zoom, 8, Fade(ink, .62f), .37f);
                int frame = e.Windup > 0 ? (e.Windup < e.Tell * .5f ? 5 : 4) : e.Strike > 0 ? (e.Strike > .18f ? 6 : 7) : e.Moving ? (State.Tick / 9 + e.Id) % 4 : 0;
                if (e.Block > 0) Arc(p, new Vector2(e.Dir.X, e.Dir.Y), zoom * 32, 1.29f, 6, mint);
                if (e.Sidestep > 0) p.y -= Mathf.Sin(e.Sidestep / .19f * Mathf.PI) * 16 * zoom;
                p.y -= Mathf.Sin(e.Air / .42f * Mathf.PI) * 27 * zoom;
                SpriteAt(e.Ranged ? 4 : 3, frame, p, size, e.Dir.X < 0, e.Flash > 0 ? Fade(Color.white, Mathf.Min(.98f, e.Flash * 16)) : (Color?)null);
                float bw = e.Boss ? 156 : 64;
                Bar(p.x - bw / 2, p.y - size - 12, bw, 7, e.Hp / e.HpMax, red);
                string status = e.Vulnerable > 0 ? "虚弱" : e.Block > 0 ? "架盾" : e.Feint > 0 ? "佯攻" : e.Windup > 0 && e.Attack == Pattern.Heavy ? "重扫" : e.Stun > 0 ? "僵直" : e.Stacks > 0 ? "流血 ×" + e.Stacks : e.Shred > 0 ? "破甲" : e.Boss ? "巨钳守卫  ·  " + e.PhaseNumber : "";
                if (status.Length > 0) FloatText(status, p.x, p.y - size - 28, gold, 16);
            }
            foreach (var f in State.Players)
            {
                Vector2 p = DashTrail(f, ScreenPoint(f.Pos));
                Ring(p, 12 * zoom, 7, Fade(ink, .74f), .4f);
                Ring(p, 13 * zoom, 2, mint, .45f);
                bool chargingDraw = f.ChargeSlot > 0 && f.Slots[f.ChargeSlot] == Skill.MoonDraw;
                GUI.color = f.Dash > 0 ? Fade(mint, .64f) : f.Immunity > 0 && State.Tick % 8 < 4 ? Fade(Color.white, .56f) : Color.white;
                if (chargingDraw)
                {
                    float power = Mathf.Clamp01(f.Charge / .84f);
                    var aim = new Vector2(f.Aim.X, f.Aim.Y);
                    var blade = p + (aim * 18 + Vector2.up * 14) * zoom;
                    for (int j = 0; j < 7; j++)
                    {
                        float phase = Mathf.Repeat(f.Charge * 1.85f + j * .37f, 1);
                        var ray = Rotate(aim, j * (2 * Mathf.PI / 7));
                        var spark = blade + ray * ((1 - phase) * 30 + 3) * zoom;
                        Line(spark, spark + ray * 6 * zoom, 3, Fade(gold, Mathf.Sin(phase * Mathf.PI)));
                    }
                    if (power >= 1)
                    {
                        Line(blade - Vector2.right * 18, blade + Vector2.right * 18, 3, ivory);
                        Line(blade - Vector2.up * 12, blade + Vector2.up * 12, 3, gold);
                    }
                }
                ArmedPose(f, p);
                if (f.HitFlash > 0) Ring(p - Vector2.up * 18 * zoom, zoom * (35 - 50 * f.HitFlash), 6, Fade(red, f.HitFlash * 4)); GUI.color = Color.white;
                if (f.Guard > 0 || f.Shield > 0 || f.Scale > 0)
                {
                    var center = p - Vector2.up * 18 * zoom;
                    Ring(center, 27 * zoom, 8, Fade(teal, .62f));
                    Ring(center, 27 * zoom, 4, f.Shield > 0 ? mint : gold);
                }
                if (f.Stagger > 0) Bar(p.x - 27, p.y + 16, 54, 6, f.Stagger / .32f, red);
                if (f.ChargeSlot > 0) Bar(p.x - 52, p.y + 21, 104, 9, f.Charge / .84f, gold);
                if (f.Return > 0) Ring(ScreenPoint(f.Origin), 32, 3, mint, .6f);
                if (f.Id == Local && f.ChainWindow > 0 && Mode == Phase.Battle)
                {
                    int total = WeaponProfile.Count(f.Slots[0]);
                    for (int j = 0; j < total; j++)
                    {
                        float x = p.x + (j - total * .5f) * 14;
                        Box(x, p.y + 31, 12, 6, ink);
                        if (j <= f.ChainStep) Box(x + 1, p.y + 32, 10, 4, j == f.ChainStep && f.Winding ? gold : WeaponColor(f.Slots[0]));
                    }
                }
                if (f.Id == Local)
                {
                    var aim = new Vector2(f.Aim.X, f.Aim.Y);
                    var side = new Vector2(-aim.y, aim.x);
                    Line(p + (aim * 22 + side * 4) * zoom, p + aim * 30 * zoom, 3, gold);
                    Line(p + (aim * 22 - side * 4) * zoom, p + aim * 30 * zoom, 3, gold);
                }
            }
            foreach (var shot in State.Shots)
            {
                var p = ScreenPoint(shot.Pos); Line(ScreenPoint(shot.Pos - shot.Dir * 22), p, 11, red);
                Ring(p, 10, 7, red); Box(p.x - 6, p.y - 6, 12, 12, ivory);
            }
            // Enemy sweeps are emitted after damage. Keep the parry above their trails.
            foreach (var cue in visuals) if (cue.Kind != "parry") Effect(cue);
            foreach (var cue in visuals) if (cue.Kind == "parry") Effect(cue);
        }
        static int Duration(Cue e)
        {
            switch (e.Kind)
            {
                case "parry": return 32;
                case "star": return 29;
                case "slash": return e.Value == (int)Skill.Twins ? 7 : 13;
                case "crack": return 240;
                case "skill": case "miss": case "guard": return 43;
                case "crit": case "hit": case "hurt": case "breakGuard": return 34;
                case "spin": return 57;
                default: return 14;
            }
        }
        void Effect(Cue e)
        {
            float t = (float)(State.Tick - e.Tick) / Duration(e);
            var p = ScreenPoint(e.From); var b = ScreenPoint(e.To);
            var c = Fade(mint, 1 - t);
            switch (e.Kind)
            {
                case "parry":
                    ParryFlash(p, (b - p).normalized, t); break;
                case "hit":
                case "crit":
                case "hurt":
                    DamageNumber(e, p, t); break;
                case "sweep":
                case "nova":
                    Arc(p, (b - p).normalized, e.Value * zoom * (.84f + .16f * t), e.Kind == "nova" ? Mathf.PI : e.Value > 170 ? 1.85f : 1.27f, 15, Fade(red, 1 - t), true);
                    break;
                case "impact":
                    Ring(p, zoom * e.Value * (.6f + .4f * t), 15, Fade(red, 1 - t));
                    Line(p - Vector2.up * 120 * (1 - t), p, 12, Fade(gold, 1 - t)); break;
                case "skill":
                case "guard":
                case "block":
                case "defer":
                case "miss":
                case "breakGuard":
                    string title = e.Kind == "block" ? "格挡" : e.Kind == "defer" ? "迟伤" : e.Kind == "skill" ? Blades.Name((Skill)(int)e.Value) : e.Kind == "guard" ? "化解" : e.Kind == "miss" ? "没有目标" : "破势";
                    FloatText(title, p.x, p.y - 118 - t * 40, Fade(gold, 1 - t * t), 22); break;
                case "bolt":
                    var prior = p;
                    for (int i = 1; i <= 8; i++)
                    {
                        var pt = Vector2.Lerp(p, b, i / 8f) + new Vector2(0, i == 8 ? 0 : i % 2 == 0 ? 9 : -9);
                        Line(prior, pt, 5, Fade(gold, 1 - t)); prior = pt;
                    }
                    break;
                case "crack": case "quake": Ring(p, e.Value * zoom * (e.Kind == "crack" ? 1 : .42f + .58f * t), 4, Fade(gold, 1 - t)); break;
                case "spin": Ring(ScreenPoint(Self.Pos), zoom * (Self.Slots[0] == Skill.Twins ? 114 : 129), 3, Fade(mint, .62f * (1 - t))); break;
                case "break": Ring(p, zoom * (6 + 22 * t), 4, Fade(gold, 1 - t)); break;
                case "star":
                    Ring(p, e.Value * zoom, 4, Fade(gold, .9f), 1);
                    Ring(p, (1 - t) * e.Value * zoom, 5, Fade(ivory, .85f));
                    Line(p - Vector2.up * 200 * (1 - t), p, 4, Fade(gold, t)); break;
                case "frost":
                    Ring(p, e.Value * zoom * (.5f + .5f * t), 16, Fade(mint, 1 - t)); break;
                case "pierce":
                    StrikeFx(Skill.Spear, p, (b - p).normalized, (b - p).magnitude, t); break;
                case "slash":
                    if (e.Value > 0) { StrikeFx((Skill)(int)e.Value, p, (b - p).normalized, (b - p).magnitude, t, e.ChainStep); break; }
                    var dir = (b - p).normalized; var side = new Vector2(-dir.y, dir.x); var last = p - side * zoom * 81;
                    for (int j = 1; j <= 12; j++)
                    {
                        float a = (j - 6) * Mathf.PI / 12;
                        var end = p + (dir * Mathf.Cos(a) + side * Mathf.Sin(a)) * zoom * (81 + 18 * t);
                        Line(last, end, j <= 6 ? j : 13 - j, c); last = end;
                    }
                    break;
                case "cut":
                case "hook":
                case "wake":
                case "stab":
                    Line(p, b, e.Kind == "hook" ? 4 : 18, Fade(e.Kind == "stab" ? red : mint, .44f * (1 - t)));
                    Line(p, b, 3, Fade(ivory, 1 - t)); break;
            }
        }
    }
}
