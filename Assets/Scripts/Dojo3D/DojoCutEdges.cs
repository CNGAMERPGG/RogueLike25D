using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using E = Moonwell.Dojo3D.DojoElement;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoFX
    {
        // Snapshot each beat, including whiffs and delayed hits. Unlike a wave
        // the pressure edge fades in place and never deals a second hit.
        readonly List<(DojoStrike strike,CragBounds bounds,float start)> cuts = new(10);
        readonly DojoWaveFrame edgeFrame = new();
        internal int VisibleCuts => cuts.Count;

        internal void CutEdge(in DojoStrike strike,CragBounds bounds)
        {
            if(cuts.Count==12) cuts.RemoveAt(0);
            cuts.Add((strike,bounds,time));
            dirty=true;
        }

        void DrawCuts()
        {
            for(int i=cuts.Count-1;i>=0;i--)
            {
                var (s,bounds,start)=cuts[i];
                float age=(time-start)/(s.Heavy?.31f:.235f);
                if(age>=1) { cuts.RemoveAt(i); continue; }
                if(points.Count>46000) continue;
                var payload=s.mods.infusion;
                float k=payload.BladeScale;
                float fade=1-age*age;
                Vector3 z=s.facing,x=Vector3.Cross(Y,z);
                var lane=s.Lane();
                edgeFrame.Reset(DojoWavePhase.Main);
                float thickness=(.085f+.045f*(k-1))*fade;
                if(lane.width>0)
                {
                    Vector3 end=s.ground+z*(lane.front-.4f)+Y*.27f;
                    Vector3 rear=s.ground-z*Max(0,lane.rear-.4f)+Y*.27f;
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        Vector3 side=x*(sign*Max(.12f,lane.width-.36f));
                        Vector3 prev=rear+side*.26f;
                        for(int j=1;j<=8;j++)
                        {
                            float t=j/8f;
                            var p=Vector3.Lerp(rear,end,t)+side*Sin(PI*(.10f+.90f*t));
                            edgeFrame.Line(prev,p,thickness);
                            prev=p;
                        }
                    }
                }
                if(s.FanAngle>0)
                {
                    float span=s.FanAngle;
                    int n=Clamp(CeilToInt(span*s.Reach/32),10,54);
                    bool invert=s.attack.invert;
                    Vector3 prev=default;
                    for(int j=0;j<=n;j++)
                    {
                        float t=(float)j/n;
                        float a=(s.FanOffset+(t-.5f)*span*(invert?-1:1))*Deg2Rad;
                        float height=s.LandingSlam ? .09f :
                            s.Upper ? .18f+1.03f*t : s.attack.descending ? .98f-.86f*t : .54f+.19f*Sin(t*PI);
                        var p=s.ground+(z*Cos(a)+x*Sin(a))*s.Reach+Y*height;
                        if(j>0) edgeFrame.Line(prev,p,thickness*(.52f+.48f*Sin(t*PI)));
                        prev=p;
                    }
                }
                int tier = payload.VisualTier(s.actionRank);
                var lines = edgeFrame.VisibleFrom(bounds, s.ground);
                // Finish the whole silhouette before spending any vertices on chips.
                for (int j = 0; j < lines.Count && points.Count < 46500; ++j)
                {
                    var line = lines[j];
                    var hue = Pigment(Pick(payload.Mask, j / 2));
                    float light = fade * (.76f + .24f * Sin(3.4f * j - age * 10));
                    float w = line.width;
                    var a = line.a;
                    var b = line.b;
                    if (tier >= 2 && payload.Mask != E.None)
                    {
                        // A compressed twin edge snaps apart in the first frames.
                        // Pull towards the strike, never expand the collision outline.
                        float split = (.13f + .17f * Min(1, age * 4)) * Sqrt(k);
                        var inside = Vector3.Cross(Y, b - a).normalized;
                        if (Vector3.Dot(inside, s.ground - a) < 0) inside = -inside;
                        var step = inside * split + Y * (s.Upper ? -.08f : .08f);
                        SegmentBand(a + step, b + step, w * .91f, Tint(hue.mid, fade * .83f));
                        SegmentBand(a + step, b + step, w * .48f, Tint(hue.light, light));
                        if (tier == 3 && j % 5 != 0)
                            Nib(a + step * 1.94f, b + step * 1.94f, w * .74f, w * .28f,
                                Tint(hue.light, fade));
                    }
                    SegmentBand(a, b, w * 1.61f, Tint(hue.dark, fade * .70f));
                    SegmentBand(a, b, w, Tint(hue.mid, fade));
                    SegmentBand(a, b, Max(cell * .54f, w * .46f), Tint(hue.hot, light));
                }
                if (payload.Mask == E.None || points.Count > 46000) continue;
                if (tier == 3 && (s.LandingSlam || s.attack.down && s.height < .3f))
                    FloorStrike(s, bounds, age, fade);
                for (int j = 0; j < lines.Count && points.Count < 45900; j += 2)
                {
                    var line = lines[j];
                    var element = Pick(payload.Mask, j / 2);
                    var tangent = (line.b - line.a).normalized;
                    var q = (line.a + line.b) * .5f;
                    float drift = Sin(j * 7.13f + s.index);
                    float h = (.49f + .22f * drift) * (.72f + .41f * tier) * Sqrt(k);
                    // Thrusts cast forward, uppercuts lift, and slams fan out from the floor.
                    var flow = s.LandingSlam ? (q - s.ground).normalized * .76f + Y :
                        s.Upper ? tangent * .67f + Y :
                        s.attack.descending ? tangent + Y * .29f :
                        tangent + Y * (.36f + drift * .25f);
                    flow.Normalize();
                    ForceAccent(element, q, flow, h * fade, fade, j / 2 + s.index, tier);
                    if (tier == 1) continue;
                    var hue = Pigment(element);
                    var chip = q + flow * (h * (.58f + age)) + Y * (age * (1 - age));
                    Nib(chip, chip + flow * (h * .35f), .057f * fade, 0, Tint(hue.light, fade));
                    if (tier == 3)
                        Tile(chip + Y * (.09f + age * .21f), Tint(hue.hot, fade));
                }
            }
        }

        // Short branching cuts in the floor and ballistic pieces of stone.
        // These are part of the strike snapshot, never moving projectiles.
        void FloorStrike(in DojoStrike s, CragBounds bounds, float age, float fade)
        {
            var center = s.Center;
            center.y = .052f;
            if (bounds != null && !bounds.Clear(s.ground, center, 0)) return;
            var x = Vector3.Cross(Y, s.facing);
            float open = 1 - Pow(1 - age, 5);
            for (int i = 0; i < 8; ++i)
            {
                float angle = 2.4f * i + s.index;
                var dir = s.facing * Cos(angle) + x * Sin(angle);
                var side = Vector3.Cross(Y, dir);
                var hue = Pigment(Pick(s.mods.infusion.Mask, i));
                float length = (.76f + .39f * Cos(3.57f * i)) * Sqrt(s.mods.infusion.BladeScale);
                var tip = center + dir * (length * (.32f + .68f * open));
                if (bounds != null && !bounds.Clear(s.ground, tip, 0)) continue;
                var bend = Vector3.Lerp(center, tip, .53f) + side * (.13f * open);
                Nib(center, bend, .106f * fade, .069f * fade, Tint(Ink(0x101324), fade));
                Nib(bend, tip, .086f * fade, 0, Tint(Ink(0x101324), fade));
                Nib(center, bend, .052f * fade, .033f * fade, Tint(hue.mid, fade));
                Nib(bend, tip, .047f * fade, 0, Tint(hue.light, fade));
                var p = tip + Y * (age * (1 - age) * (1.5f + length * 2));
                float size = (.055f + length * .052f) * fade;
                Shard(p - dir * size, p + (Y + dir) * size, size,
                    Tint(Ink(0x202436), fade), Tint(Ink(0x8A8072), fade));
                Tile(p + Y * size, Tint(hue.light, fade));
            }
        }
    }
}
