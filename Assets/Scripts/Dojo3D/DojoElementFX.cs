using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Moonwell.Dojo3D.DojoElements;
using E = Moonwell.Dojo3D.DojoElement;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoFX
    {
        struct ElementCue
        {
            public E elements;
            public Vector3 point, end;
            public float start, life, scale;
            public string mark;
        }

        struct SegmentCue
        {
            public DojoBladeSegment path;
            public E elements;
            public int tier;
            public float progress, offset, length;
        }

        readonly List<SegmentCue> waveSegments = new List<SegmentCue>(256);
        readonly List<ElementCue> effects = new List<ElementCue>(64);
        E blade;
        Vector3 bladeBase, bladeEnd;

        void BeginElementStep()
        {
            blade = E.None;
            waveSegments.Clear();
            for (int i = effects.Count - 1; i >= 0; i--)
                if (time - effects[i].start >= effects[i].life) effects.RemoveAt(i);
            PrepareInk();
        }

        // Current pose and projectile geometry are replaced by each substep. Render
        // only the last sample, while short-lived hits survive skipped render frames.
        internal void Blade(E elements, Vector3 hilt, Vector3 tip, int tier=1)
        {
            bladeTier = tier; blade = elements; bladeBase = hilt; bladeEnd = tip;
            dirty = true;
        }

        // Geometry comes from the hit test. Carry the colour and dash pattern
        // across adjoining edges, even when an arc consists of very short chords.
        internal void WaveSegment(in DojoBladeSegment segment, E elements, float progress, int tier=1)
        {
            float offset = 0;
            if (waveSegments.Count > 0)
            {
                var last = waveSegments[waveSegments.Count - 1];
                if (elements == last.elements && segment.phase == last.path.phase &&
                    segment.visualOnly == last.path.visualOnly && (last.path.b - segment.a).sqrMagnitude < .000001f)
                    offset = last.offset + last.length;
            }
            waveSegments.Add(new SegmentCue
            {
                path = segment, elements = elements, tier = tier, progress = Clamp01(progress),
                offset = offset, length = (segment.b - segment.a).magnitude
            });
            dirty = true;
        }

        // Short silhouette cues follow the actual blade while loading the
        // next cut. They use the same pixel mesh and never enter combat.
        internal void Gather(DojoArtSpec form,DojoActor.Move move,float clock)
        {
            if (form.art==DojoArt.None || clock>=move.join) return;
            int i=0;
            while(i<move.cuts.Length && clock>=move.cuts[i].hit) i++;
            if(i>=move.cuts.Length) return;
            float start=i==0 ? 0 : move.cuts[i-1].hit;
            float t=InverseLerp(start,move.cuts[i].hit,clock);
            float power=SmoothStep(0,1,t*2);
            Vector3 axis=(bladeEnd-bladeBase).normalized;
            Vector3 side=Vector3.Cross(axis,Vector3.up);
            if(side.sqrMagnitude<.01f) side=Vector3.Cross(axis,Vector3.forward);
            side.Normalize();
            Vector3 normal=Vector3.Cross(axis,side);
            void Stroke(Vector3 a,Vector3 b,float w) =>
                WaveSegment(new DojoBladeSegment(a,b,w,false,true,DojoWavePhase.Main),form.element,t);

            Vector3 prev=bladeBase;
            for(int k=1;k<=10;k++)
            {
                float u=k*.1f;
                Vector3 p=Vector3.Lerp(bladeBase,bladeEnd,u);
                switch(form.element)
                {
                    case E.Fire:
                        if((k&1)==0)
                        {
                            var spark=p+Y*(power*(.26f+.16f*Sin(k+time*21)));
                            Stroke(p,spark,.064f);
                            Stroke(spark,spark+side*(.15f*power)+Y*.08f,.032f);
                        }
                        break;
                    case E.Frost:
                        if(k%3==0)
                        {
                            var point=p+(side*(k%2==0?1:-1)+axis*.6f)*power*.31f;
                            Stroke(p-axis*.13f,point,.055f);
                            Stroke(point,p+axis*.12f,.035f);
                        }
                        break;
                    case E.Thunder:
                        p+=side*(Sin(3.9f*k+Floor(time*16))*power*.19f);
                        Stroke(prev,p,.043f);
                        break;
                    case E.Wind:
                        float phase=10*u-time*17;
                        p+=(side*Sin(phase)+normal*Cos(phase))*power*.28f;
                        Stroke(prev,p,.027f+.022f*u);
                        break;
                }
                prev=p;
            }
        }

        internal void ElementHit(E elements, Vector3 center, float scale)
        {
            if (elements == E.None) return;
            float life = elements switch
            {
                Blizzard or Tornado or Storm => 1.5f,
                Shatter or Overload => .44f,
                Steam => .59f,
                _ => .30f
            };
            AddEffect(null, elements, center, default, life, scale);
        }

        internal void Chain(Vector3 from, Vector3 to) =>
            AddEffect("chain", E.Thunder, from, to, .23f, 1);

        internal void ModMark(string id, Vector3 center, float scale, float life = .24f) =>
            AddEffect(id, E.None, center, default, life, scale);

        void AddEffect(string mark, E elements, Vector3 center, Vector3 end, float life, float scale)
        {
            // Multiple contacts of one sweep often cover the same floor. Keep damage
            // independent but coalesce near-identical flashes, preserving spin phase.
            for (int i = effects.Count - 1; i >= 0; --i)
            {
                var prev = effects[i];
                // Simultaneous storms at several posts can make N² real damage links.
                // Keep the first path to each endpoint in a pulse, not a solid web.
                if (mark == "chain" && prev.mark == mark && time - prev.start < .10f &&
                    (prev.end - end).sqrMagnitude < .04f) return;
                if (prev.mark != mark || prev.elements != elements ||
                    (prev.point - center).sqrMagnitude > .36f || (prev.end - end).sqrMagnitude > .36f) continue;
                if (life > 1f)
                {
                    prev.life = time - prev.start + life;
                    prev.scale = scale;
                    prev.point = center;
                    effects[i] = prev;
                    return;
                }
                if (time - prev.start < .08f) return;
            }
            if (effects.Count == 64) effects.RemoveAt(0);
            effects.Add(new ElementCue { mark = mark, elements = elements, point = center, end = end,
                scale = Clamp(scale, .5f, 3f), start = time, life = life });
            dirty = true;
        }

        void DrawElements()
        {
            // Budget the shared 16-bit mesh. The blade, live projectiles and actual
            // lightning links have priority over repeated impact decorations.
            DrawWaveSegments();
            DrawCuts();
            for (int i = effects.Count - 1; i >= 0 && points.Count < 48000; --i)
            {
                var c = effects[i];
                if (c.mark == "chain")
                    Lightning(c.point, c.end, beat + i, .19f * (1 - (time - c.start) / c.life), true);
            }
            for (int i = effects.Count - 1; i >= 0; --i)
            {
                var c = effects[i];
                if (c.mark == "chain") continue;
                float age = time - c.start;
                if (points.Count >= 55000)
                {
                    FlashPixel(c.point + Y, ElementColor(Pick(c.elements, i)));
                    continue;
                }
                if (c.mark != null) DrawMark(c, age / c.life);
                else DrawReaction(c, age);
            }
            if (blade != E.None && (bladeEnd - bladeBase).sqrMagnitude > .01f)
                DrawForgedBlade();
        }

        void DrawWaveSegments()
        {
            // Keep a complete silhouette for each edge before adding pixels.
            // Reserve room in the shared 16-bit mesh for lightning and hits.
            int quads = (39000 - points.Count) / 4;
            int count = Min(waveSegments.Count, quads);
            if (count <= 0) return;
            int extra = quads - count;

            // Ground projection follows the same XZ coordinates, independently
            // of the camera-facing stroke and without lowering the real blade.
            for (int i = 0; i < count && extra > 0; ++i)
            {
                var s = waveSegments[i].path;
                if (!s.shadow) continue;
                Vector3 a = s.a, b = s.b;
                a.y = b.y = .065f;
                SegmentBand(a, b, Max(cell * .55f, s.width), Tint(Ink(0x0A1728), .64f));
                --extra;
            }

            // A warning or tracer never paints over an active cutting edge.
            int remaining = count;
            for (int pass = 0; pass < 2; ++pass)
            for (int i = 0; i < count; ++i)
            {
                var cue = waveSegments[i];
                bool guide = cue.path.visualOnly || cue.path.phase == DojoWavePhase.Warning;
                if (guide != (pass == 0)) continue;
                int before = points.Count;
                DrawSegment(cue, extra / remaining);
                extra -= (points.Count - before) / 4 - 1;
                --remaining;
            }
        }

        // Only the ink width is billboarded. The centreline, including height
        // and wall-clipped endpoints, is the original collision segment.
        void SegmentBand(Vector3 a, Vector3 b, float radius, Color32 color)
        {
            var side = Vector3.Cross(b - a, forward);
            if (side.sqrMagnitude < cell * cell * .25f)
            {
                // Pinpoint thrusts and blades viewed end-on still occupy a pixel.
                var p = (a + b) * .5f;
                var x = across * radius;
                var y = up * radius;
                Quad(p - x - y, p + x - y, p + x + y, p - x + y, color, color);
                return;
            }
            side = side.normalized * radius;
            Quad(a - side, b - side, b + side, a + side, color, color);
        }

        void DrawSegment(in SegmentCue cue, int extra)
        {
            var s = cue.path;
            bool warning = s.phase == DojoWavePhase.Warning;
            bool returning = s.phase == DojoWavePhase.Return;
            bool trace = s.phase == DojoWavePhase.Trace;
            float radius = Max(cell * .5f, s.width);
            float opacity = warning ? .22f + .20f * cue.progress :
                trace ? 1f - .72f * cue.progress : s.visualOnly ? .54f : .96f;
            int seed = FloorToInt((cue.offset + cue.length * .5f) * density / 4);
            var hue = Pigment(Pick(cue.elements, seed));

            // Compact light pins (e.g. thrust trails) have no direction.
            if (cue.length < cell * .5f)
            {
                var p = (s.a + s.b) * .5f;
                SegmentBand(p, p, radius, Tint(warning ? Gold : hue.mid, opacity));
                if (extra >= 3 && s.visualOnly && !warning)
                {
                    Tile(p, Tint(hue.light, opacity), 3);
                    Tile(p, Tint(Pigment(Pick(cue.elements, seed + 1)).mid, opacity), 1, 3);
                }
                if (extra > 0) Tile(p, Tint(warning ? Gold : hue.hot, opacity));
                return;
            }

            if(!warning && !trace && !s.visualOnly && cue.tier>1 && cue.elements!=E.None && extra>=4)
                extra-=PressureEdge(cue,hue,radius,extra);
            SegmentBand(s.a, s.b, radius, Tint(warning ? Gold : hue.mid, opacity));
            if (extra == 0) return;
            int n = Span(s.b - s.a);
            // A solid fine edge survives a busy frame; finer samples alternate
            // pigments instead of blending several elements into one grey hue.
            if (extra < n + 1)
            {
                SegmentBand(s.a, s.b, radius * .44f,
                    Tint(warning ? Lemon : returning ? Gold : hue.hot, opacity));
                return;
            }
            int drift = (returning ? 1 : -1) * FloorToInt(cue.progress * 18) + 24;
            float strength = warning ? .65f + .35f * cue.progress : opacity;
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                int pixel = FloorToInt((cue.offset + cue.length * t) * density);
                int step = (pixel + drift) % 8;
                if ((warning && step >= 4) || (trace && step >= 6)) continue;
                var tone = Pigment(Pick(cue.elements, pixel / 4));
                var ink = warning ? (step == 0 ? Lemon : tone.light) :
                    returning ? (step < 3 ? Gold : tone.hot) : step < 2 ? tone.hot : tone.light;
                Tile(Vector3.LerpUnclamped(s.a, s.b, t), Tint(ink, strength));
            }
        }

        // Back the live edge with compressed dark ink, then shear chips off
        // in screen space. Never change the segment endpoints, shadow or hit
        // envelope. Every quad comes out of this chord's share of the budget.
        int PressureEdge(in SegmentCue cue, Ramp hue, float radius, int budget)
        {
            int before=points.Count;
            bool heavy=cue.tier==3;
            var a=cue.path.a;
            var b=cue.path.b;
            var side=Vector3.Cross(b-a,forward).normalized;
            float edge=radius+cell*(heavy?1.55f:.82f);
            SegmentBand(a,b,edge,Tint(hue.dark,heavy?.72f:.51f));
            if(heavy) SegmentBand(a,b,radius+.66f*cell,Tint(hue.light,.89f));
            // Sample by cumulative screen density so tessellating a curve
            // doesn't multiply debris or leave a dotted seam on each chord.
            int step=heavy?5:8;
            float begin=cue.offset*density, span=cue.length*density;
            for(int k=CeilToInt(begin/step); k*step<begin+span && (points.Count-before)/4+4<=budget; k++)
            {
                float t=(k*step-begin)/span;
                float flutter=.5f+.5f*Sin(k*17+cue.progress*16);
                var ray=side*((k&1)==0?1:-1);
                var basePoint=Vector3.Lerp(a,b,t)+ray*(edge-cell*.4f);
                var point=basePoint+ray*cell*(.7f+flutter*(heavy?3:1.5f));
                var element=Pick(cue.elements,k);
                var tone=Pigment(element);
                if(element==E.Fire) {
                    SegmentBand(basePoint,point+dy,cell*.73f,tone.mid);
                    Tile(point+dy,tone.light);
                    Tile(point+dy*3+dx,tone.mid);
                } else if(element==E.Thunder) {
                    var elbow=(basePoint+point)*.5f+dx*((k%3)-1)*2;
                    SegmentBand(basePoint,elbow,cell*.69f,tone.mid);
                    SegmentBand(elbow,point,cell*.46f,tone.hot);
                    Tile(point,tone.light);
                } else if(element==E.Frost) {
                    SegmentBand(basePoint,point,cell*.96f,tone.mid);
                    SegmentBand(basePoint,point,cell*.42f,tone.light);
                    Tile(point+ray*cell,tone.hot);
                } else {
                    SegmentBand(point,point-(b-a).normalized*cell*(2+flutter*3),cell*.52f,tone.light);
                    Tile(point+dy,tone.mid,2);
                    Tile(point-dy*2,Ink(0xCDFF87));
                }
            }
            return (points.Count-before)/4;
        }

        static Vector3 Radial(float angle) => new Vector3(Cos(angle), 0, Sin(angle));

        void Wheel(Vector3 center, float radius, Ramp hue, float start, float length,
            int thickness, int skip = 0, float climb = 0, bool shadow = false)
        {
            int n = Clamp(CeilToInt(radius * Abs(length) * density), 10, 240);
            for (int i = 0; i <= n; ++i)
            {
                if (skip > 0 && i % skip < 2) continue;
                float u = (float)i / n;
                var p = center + Radial(start + length * u) * radius + Y * (climb * u);
                Tile(p, shadow ? hue.dark : i % 12 < 6 ? hue.mid : hue.light, thickness, thickness);
            }
        }

        void DrawMark(ElementCue c, float t)
        {
            var p = c.point + Y * .1f;
            float f = 1 - t;
            switch (c.mark)
            {
                case "poise":
                    for (int i = 0; i < 4; ++i)
                        Wheel(p + Y * (.73f + t), .7f + t * .29f, Flame, i * PI * .5f, 1.21f, 2);
                    break;
                case "sunder":
                    p += Y * (1.24f + t * .34f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var v = p + dx * (side * (2 + 3 * t));
                        Tile(v, Ember, 3, 4);
                        Tile(v + dy, Gold, 3);
                        Tile(v - dy * 2 - dx * side, Gold, 2);
                    }
                    break;
                case "pull":
                    for (int i = 0; i < 7; i++)
                    {
                        var arm = Radial(i * Tau / 7 + t * .49f);
                        Line(p + arm * f * c.scale * 1.8f, p + arm * f * c.scale * .9f, Air.light);
                    }
                    break;
                case "delay":
                    Wheel(p, c.scale, Flame, -PI * .5f, Tau * f, 1, 8);
                    Line(p, p + Radial(Tau * t) * (.53f * c.scale), Lemon);
                    break;
                case "multi":
                    for (int i = 0; i < 3; i++)
                    {
                        var at = p + Y * .88f + dx * ((i-1) * 3);
                        Line(at - (up + across) * .37f * f, at + (up + across) * .46f * f, Lemon);
                    }
                    break;
            }
        }

        void DrawReaction(ElementCue c, float age)
        {
            float t = age / c.life, f = 1 - t, release = 1 - f * f;
            float s = c.scale, radius = 2.4f * s;
            var floor = c.point + Y * .09f;
            var center = floor + Y * .94f;
            float spin = age * 6f;
            float sustain = Min(1, Min(.46f + age * 4f, (c.life - age) * 3.6f));
            switch (c.elements)
            {
                case Shatter:
                    for (int i = 0; i < 10; i++)
                    {
                        var ray = Radial(Tau * i / 10);
                        var p = floor + ray * (radius * (.22f + release * .42f));
                        var tip = p + (ray + Y * (i % 2 == 0 ? 1.6f : .89f)) * (s * .89f * Sin(PI * (.14f + t * .86f)));
                        Splinter(p, tip, .28f * s, Ice);
                        if (i % 2 == 0 && t < .7f) Lightning(center, tip, beat + i, .19f, true);
                        Tile(tip + ray * .29f + Y * f * .36f, Ice.light, 2, 2);
                    }
                    break;
                case Overload:
                    Wheel(floor, radius * (.14f + release * .86f), Flame, 0, Tau, t < .56f ? 2 : 1, 13);
                    for (int j = 0; j < 12; j++)
                    {
                        float a = Tau * j / 12;
                        var ray = across * Cos(a) + up * Sin(a);
                        var tip = center + ray * s * (j % 2 == 0 ? 1.75f : 1.14f) * (.3f + .7f * release);
                        Splinter(Vector3.Lerp(center, tip, t * t), tip, s * .34f * f, Flame);
                    }
                    for (int sign = -1; sign <= 1; sign += 2)
                        Lightning(center, center + across * sign * radius * (.66f + release * .34f), beat, .29f * f, true);
                    break;
                case Steam:
                    Wheel(floor, radius * release, Normal, t, Tau, 1, 15);
                    for (int i = 0; i < 8; i++)
                    {
                        var ray = Radial(i * Tau / 8);
                        var p = floor + ray * radius * (.18f + .58f * release);
                        var drift = Y * (.34f + t * (1.32f + .34f * (i % 3)));
                        Puff(p + drift, s * (.32f + .31f * Sin(t * PI)) * Min(1f, f * 4f));
                        Detail(ray.x < 0 ? E.Frost : E.Fire, p, Y, 1.24f * f, i);
                    }
                    break;
                case Storm:
                    var cloud = center + Y * (1.57f + .24f * Sin(t * PI));
                    for (int i = 0; i < 3; i++)
                    {
                        Wheel(cloud + Y * (.38f * i), (.36f + i * .24f) * radius, Air,
                            spin + i * 1.9f, 5.3f, i == 1 ? 3 : 2, 0, .33f);
                    }
                    if (Repeat(age, .375f) < .20f) Lightning(cloud, center, beat, .27f, true);
                    Wheel(floor, radius * (.5f + release * .5f), Air, -spin, Tau, 1, 11);
                    break;
                case Blizzard:
                    Wheel(center, radius * .81f, Air, spin, Tau, 2, 17);
                    Wheel(center, radius, Air, spin * .73f, Tau, 1, 14);
                    for (int i = 0; i < 6; ++i)
                    {
                        float angle = spin + i * Tau / 6;
                        var a = center + Radial(angle) * (.77f * radius);
                        var b = center + Radial(angle + .58f * sustain) * (.96f * radius);
                        Splinter(a, b, s * .24f * sustain, Ice);
                    }
                    break;
                case Tornado:
                    // A narrow foot and open, stepped spirals leave the target visible.
                    for (int i = 0; i < 4; i++)
                    {
                        var start = floor + Y * (.61f * i * sustain);
                        float width = radius * (.17f + .18f * i) * (.33f + .67f * sustain);
                        float a = spin * 1.67f + i * 2.1f;
                        Wheel(start, width, Flame, a, 5f, 5, 0, sustain, true);
                        Wheel(start + dy, width, Flame, a, 5f, 3, 0, sustain);
                        Wheel(start, width + .27f * s, Air, a + PI, 3.8f, 2, 0, sustain);
                        Detail(E.Fire, start + Radial(a + 5f) * width + Y * sustain, Y, s * sustain, i);
                    }
                    break;
                default:
                    if (s > 1f)
                        Wheel(floor, 1.45f * s * (.52f + .48f * release), Pigment(c.elements), spin, Tau, 1, 9);
                    for (int i = 0; i < 6; i++)
                    {
                        var ray = Radial(Tau * i / 6);
                        var p = center + ray * (s * (.18f + release * .63f)) + Y * (.19f * (i % 3) - t * .3f);
                        Detail(Pick(c.elements, i), p, ray, s * f, i);
                    }
                    break;
            }
        }

        void Puff(Vector3 center, float radius)
        {
            int limit = Min(15, RoundToInt(radius * density));
            for (int j = -limit; j <= limit; j++)
            {
                int width = RoundToInt(Sqrt(limit * limit - j * j));
                Color32 tier = j > limit / 3 ? White : j > -limit / 2 ? Ink(0xDADFF0) : Ink(0x9CAAC7);
                Tile(center + dy * j, tier, width * 2 + 1);
            }
        }
    }
}
