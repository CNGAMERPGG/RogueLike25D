using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoFX
    {
        // One apparition, one call per frame. Its world trajectory follows the spell.
        // Keep the side profile readable even for attacks directly up/down the screen.
        internal void Spirit(DojoElement element, Vector3 start, Vector3 target, Vector3 dir, float phase, float scale)
        {
            if (phase <= 0 || phase >= 1 || element == DojoElement.None || points.Count > 57000) return;
            float side = Vector3.Dot(dir, across) < 0 ? -1 : 1;
            float rise = SmoothStep(0, 1, phase * 3.6f);
            float dive = SmoothStep(0, 1, (phase - .34f) * 2.3f);
            float travel = SmoothStep(0, 1, phase / .79f);
            float ash = SmoothStep(0, 1, (phase - .69f) / .31f);
            float size = .044f * scale * (.46f + .54f * rise);
            // Hold the eye above the impact decal. At melee distance lift the
            // apparition over the caster's head instead of painting over the rig.
            float close = 1 - SmoothStep(0, 1, Vector3.Distance(start, target) / 5);
            float alt = (element == DojoElement.Frost ? 3.4f : 2.9f) + close * 1.3f;
            Vector3 eye = Vector3.Lerp(start, target, travel)
                + Y * (rise * scale * (alt + .64f - .9f * dive) + .42f * ash)
                + across * (size * side * (8 * rise - 15 * dive + 4 * ash));
            var shape = new Familiar(this, Snap(eye), size, side, element, phase, ash, target);
            shape.Draw(element);
        }

        // Hand-drawn in profile with (0,0) at the eye. Each curve joins two
        // anatomical landmarks. The crest, limbs and coils move independently.
        // These facets go into the existing low-resolution ink pass; no textures,
        // temporary arrays, particle emitters or additional draw calls.
        readonly struct Familiar
        {
            readonly DojoFX fx;
            readonly Vector3 origin, x, y, impact;
            readonly Color32 ink, dusk, body, edge, gleam;
            readonly float t, fade, ash, angle;
            readonly bool detail;

            public Familiar(DojoFX fx, Vector3 position, float unit, float side, DojoElement element,
                float phase, float dissolve, Vector3 target)
            {
                this.fx = fx;
                t = phase;
                ash = dissolve;
                impact = target;
                origin = position;
                angle = phase * Tau;
                detail = fx.points.Count < 39000;
                float tilt = .10f - .21f * SmoothStep(0, 1, (phase - .34f) * 2.45f);
                x = (fx.across * (side * Cos(tilt)) + fx.up * Sin(tilt)) * unit;
                y = (fx.up * Cos(tilt) - fx.across * (side * Sin(tilt))) * unit;
                fade = SmoothStep(0, 1, phase * 6) * (1 - dissolve);
                var palette = element switch
                {
                    DojoElement.Wind => new Ramp(0x08655F, 0x24B794, 0x82F4BF, 0xE7FFD8),
                    DojoElement.Thunder => new Ramp(0x50199A, 0xA953F9, 0xDCAAFF, 0xFFF3FF),
                    DojoElement.Frost => new Ramp(0x2151C0, 0x4FADFF, 0xA6F4FF, 0xF6FFFF),
                    _ => new Ramp(0xBE163B, 0xFF571B, 0xFFCA36, 0xFFFCCA)
                };
                ink = Tint(Ink(element == DojoElement.Fire ? 0x730D2C :
                    element == DojoElement.Wind ? 0x073B4D : 0x261568), fade);
                dusk = Tint(palette.dark, fade * .84f);
                body = Tint(palette.mid, fade * .93f);
                edge = Tint(palette.light, fade);
                gleam = Tint(palette.hot, fade);
            }

            Vector3 P(Vector2 p) => origin + x * p.x + y * p.y;

            void Face(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
            {
                fx.Quad(P(a), P(b), P(c), P(d), color, color);
            }

            void Tip(Vector2 a, Vector2 b, Vector2 c, Color32 color)
            {
                fx.Quad(P(a), P(b), P(c), P(c), color, color);
            }

            // Tapered, faceted quadratic. Widths are half-widths at start,
            // control and end. The thin vein catches light along just one edge.
            void Plume(Vector2 a, Vector2 b, Vector2 c, float start, float belly, float end,
                Color32 fill, Color32 rim, int count = 5)
            {
                if (!detail) count = Min(3, count);
                var p = a;
                var tangent = (b - a).normalized;
                var band = new Vector2(-tangent.y, tangent.x) * start;
                for (int i = 1; i <= count; ++i)
                {
                    float u = (float)i / count, v = 1 - u;
                    float w = start*v*v + 2*belly*u*v + end*u*u;
                    var q = a*(v*v) + b*(2*u*v) + c*(u*u);
                    tangent = ((b-a)*v + (c-b)*u).normalized;
                    var next = new Vector2(-tangent.y, tangent.x) * w;
                    Face(p-band, q-next, q+next, p+band, fill);
                    Face(p+band*.38f, q+next*.38f, q+next, p+band, rim);
                    p = q;
                    band = next;
                }
            }

            void Gem(Vector2 a, Vector2 b, float width, Color32 color, Color32 light)
            {
                var d = b-a;
                var p = a+d*.54f;
                var n = new Vector2(-d.y, d.x).normalized * width;
                Tip(a, p-n, b, color);
                Tip(a, p+n, b, light);
            }

            void Eye(float slope)
            {
                Face(new(-5,2+slope), new(2,2), new(3,-1), new(-1,-2), ink);
                Tip(new(-2,1+slope), new(1,1), new(2,-1), gleam);
                Tip(new(-6,3+slope), new(4,1), new(-2,4+slope), gleam);
            }

            public void Draw(DojoElement element)
            {
                switch (element)
                {
                    case DojoElement.Fire: Phoenix(); break;
                    case DojoElement.Frost: Stag(); break;
                    case DojoElement.Thunder: Dragon(); break;
                    case DojoElement.Wind: Wolf(); break;
                    default: return;
                }
                // Material sheds from the trailing edge first; each fragment
                // keeps a stable trajectory as the head dissolves into the hit.
                if (!detail) return;
                for (int i = 0; i < 30; i++)
                {
                    float u = Repeat(i * .618f + t * 1.17f, 1);
                    float power = Sin(u * PI);
                    float h = Sin(i * 2.72f + u * .8f);
                    float spread = 13 + u * 21 + 11 * ash;
                    var p = new Vector2(8 - (i * 19 % 69) * (1 - ash) - u * 30, spread * h + 8 * ash);
                    var d = new Vector2(-1, h * .77f + .23f) * power * (2 + i % 5);
                    Gem(p, p+d, power * (i%4 == 0 ? 1.62f : .92f), body, i%3 == 0 ? gleam : edge);
                    if (i % 7 == 0 && power > .66f)
                        fx.Star(P(p), .14f * power, gleam);
                }
            }

            void Phoenix()
            {
                float lift = Sin(angle - .7f), beat = Sin(angle * 2 - .8f);
                // Far wing folds up behind the neck, with the near wing
                // eclipsing it at the bottom of the stroke.
                for (int i = 0; i < 5; i++)
                {
                    var root = new Vector2(-12 + i, 8 + i*3);
                    var tip = new Vector2(-3 + i * 1.55f + 6 * lift, 48 - i*3 + 5 * beat);
                    Plume(root, new(-19 + i*5, 25 + 3 * lift), tip, 3, 6, 0, dusk, body);
                    Plume(root, new(-13 + i*4, 24 + 3 * lift), tip + new Vector2(1,-8),
                        2, 3.6f, 0, body, edge);
                }
                Plume(new(-11,6), new(-13,22), new(5 + 6 * lift,29 + 5 * beat), 4, 6, 0, edge, gleam);

                // Three flame streamers, including the recurved lower plume.
                var curl = new Vector2(-63,-3 + 4*beat);
                Plume(new(-18,9), new(-41,-3+6*lift), curl, 6, 6, 4, dusk, body, 7);
                Plume(curl, new(-88,4+5*beat), new(-100,-8+5*lift), 4, 5, 0, body, edge);
                Plume(new(-20,8), new(-43,10*lift), new(-82,12+6*beat), 2, 4, 0, body, edge);
                var loop = new Vector2(-70,-7+4*lift);
                Plume(new(-22,7), new(-56,20+3*beat), loop, 3, 7, 3, dusk, body, 7);
                Plume(loop, new(-81,-29+4*lift), new(-47,-17+3*beat), 3, 4, 0, body, edge, 8);
                Plume(new(-32,9), new(-67,21+4*beat), loop + new Vector2(2,-9), 1, 2, 0, edge, gleam);
                Plume(new(-49,4), new(-65,12+3*lift), new(-74,-5+6*lift), 1, 2, 0, edge, gleam);
                Plume(new(-2,1), new(-17,16), new(-47,2+3*lift), 4, 11, 0, body, edge);
                Plume(new(-2,0), new(-18,10), new(-38,-3+4*lift), 3, 4, 0, edge, gleam);

                // Broad, layered flight feathers. Phase lag opens a fan, then
                // the primaries whip down after the wrist.
                float wrist = 28 + 8 * lift;
                for (int i = 0; i < 8; ++i)
                {
                    float sway = 9 * Sin(angle - 1.35f - i * .11f);
                    var a = new Vector2(-19 - i * 1.35f, 8 + i * 1.88f + i * lift * .6f);
                    var b = new Vector2(-38 - 2*i, 5 + i * 3.6f + lift * i);
                    var c = new Vector2(-57 - 2*i - 4*Sin(i), 6 + i * 5.9f + sway + ash*i);
                    Plume(a, b, c, 3.1f, 6.6f, 0, dusk, body);
                    Plume(a, b + Vector2.up * 2, Vector2.Lerp(a,c,.81f), 2.4f, 4.7f, 0, body, edge);
                    Plume(a, a+new Vector2(-6, -1), Vector2.Lerp(a,c,.56f),
                        2.2f, 3.4f, 0, edge, gleam, 4);
                }
                Plume(new(-11,8), new(-31,16), new(-31,wrist), 5, 6, 2, edge, gleam);
                Plume(new(-31,wrist), new(-29,wrist+6), new(-39,wrist+15), 2, 5, 0, edge, gleam);
                for (int i = 0; i < 5; ++i)
                {
                    var p = new Vector2(-13-i*4, 10+i*i*.76f + i * lift);
                    Plume(p, p+new Vector2(-7,-2), p+new Vector2(-15,1+i), 2, 4, 0, gleam, edge, 3);
                }
                // Head and hooked bill stay bright when the feathers cross.
                Plume(new(2,-2), new(-6,13), new(-25,10), 2, 9, 1, edge, gleam);
                for (int i = 0; i < 3; i++)
                    Plume(new(1,1), new(-3-i*3, 6+i), new(-8-i*5,20-i*2+beat*2),
                        2, 3, 0, i == 1 ? edge : body, gleam);
                Face(new(0,2), new(5,-2), new(6,-6), new(0,-3), edge);
                Tip(new(3,-4), new(6,-5), new(4,-9-2*beat), gleam);
                Eye(2);
            }

            // Two antler racks. Each tine forks off a shared sweeping spine.
            void Antler(Vector2 root, float extent, float lift)
            {
                var fork = root + new Vector2(-15, 5);
                var end = root + new Vector2(-32*extent, 5 + lift);
                Gem(root, fork, 2.75f, body, gleam);
                Plume(fork, fork+new Vector2(-11,-3), end, 1.75f, 2.4f, 1.36f, body, gleam);
                Gem(end+new Vector2(2,-1), end+new Vector2(-13,8), 1.88f, edge, gleam);
                Gem(end, end+new Vector2(-14,-1), 1.48f, body, gleam);
                Gem(end+new Vector2(-6,-1), end+new Vector2(-11,3), .96f, edge, gleam);
                Plume(fork+new Vector2(-4,-1), fork+new Vector2(-10,1),
                    fork+new Vector2(-13,11+lift), 1.91f, 2.36f, 0, body, gleam);
                Gem(fork+new Vector2(-9,4), fork+new Vector2(-17,8), 1.33f, edge, gleam);
                Plume(root+new Vector2(-4,0), root+new Vector2(-8,4),
                    root+new Vector2(-7,12+lift*.5f), 2.12f, 1.74f, 0, body, gleam);
                Gem(root+new Vector2(-7,6), root+new Vector2(-12,11), 1.21f, body, gleam);
                Plume(fork+new Vector2(2,1), fork+new Vector2(-6,-7),
                    fork+new Vector2(-16,-5), 1.64f, 1.7f, 0, edge, gleam);
            }

            void Hoof(Vector2 shoulder, Vector2 knee, Vector2 ankle, bool far)
            {
                var shine = far ? edge : gleam;
                Plume(shoulder, shoulder+new Vector2(-3,-5), knee, 3.82f, 2.24f, 1.75f, body, shine, 4);
                Gem(shoulder+new Vector2(1,1), knee+new Vector2(1.25f,0), 1.63f, edge, shine);
                Plume(knee, knee+new Vector2(-1,-4), ankle, 1.62f, 1.4f, 1, body, shine, 3);
                Gem(ankle+Vector2.up, ankle+new Vector2(-3,-5), 2.03f, body, shine);
            }

            void Stag()
            {
                float leap = Sin(angle-.72f), kick = Sin(angle-1.6f);
                var rump = new Vector2(-34, -18 + kick*4);
                var chest = new Vector2(-9,-16);
                Antler(new(-2,2), .72f, 9);
                Hoof(chest + new Vector2(3,-1), new(10,-17+leap*3), new(10+kick*3,-26+leap*3), true);
                // The hindquarters break up into crystalline blades.
                for (int i = 0; i < 5; ++i)
                {
                    var hock = rump + new Vector2(-10-i*3, -4-i*2+leap*2);
                    var end = new Vector2(-58-i*4, -40+i*6+kick*6);
                    Plume(rump, hock, end, 3, 4, 0, dusk, body);
                    Gem(hock+new Vector2(1,2), end, 1.9f, body, gleam);
                }
                Plume(rump+new Vector2(-13,-10), rump, chest, 0, 10, 7, dusk, edge);
                Plume(chest, new(-3,-13), new(-5,0), 7, 4.4f, 3, body, gleam);
                Plume(new(-1,-3), new(-12,-10), rump+new Vector2(-8,2), 2, 5, 0, body, gleam);
                Gem(chest+new Vector2(3,7), rump+new Vector2(4,-7), 5.1f, dusk, body);
                Gem(rump+new Vector2(4,3), rump+new Vector2(-13,-10), 4.8f, body, gleam);
                Gem(new(-1,-6), new(-11,-22), 4.1f, body, edge);
                Gem(new(-6,-12), new(-14,-20), 2.1f, body, gleam);
                for (int i = 0; i < 6; ++i)
                {
                    var at = new Vector2(-8-4*i, -9-i*1.43f + kick*i*.6f);
                    Gem(at, at+new Vector2(-9, i%2==0 ? -6 : 1), 1.87f, body, gleam);
                }
                Hoof(chest + new Vector2(-4,-1), new(3,-21+kick*3), new(-3+leap*4,-29+kick*3), false);
                Antler(new(-3,1), 1.14f, -1);
                Gem(new(-3,0), new(-17,-2), 2.86f, body, gleam);
                Face(new(-7,2), new(0,4), new(8,0), new(-3,-5), body);
                Face(new(-5,-3), new(7,0), new(9,-2), new(1,-5), edge);
                Gem(new(-4,-5), new(8,-2), 1.33f, edge, gleam);
                Tip(new(6,0), new(10,0), new(8,-3), body);
                Eye(-1);
            }

            // Two offset sets of ridges run down the back of the eel-like coil.
            void Coil(Vector2 a, Vector2 b, Vector2 c, float head, float tail)
            {
                Plume(a,b,c,head, (head+tail)*.63f, tail, dusk, body, 9);
                Plume(a,b,c,head*.65f, (head+tail)*.32f, tail*.65f, body, edge, 9);
                for (int i = 1; i < 8; ++i)
                {
                    float u = i / 8f, v = 1-u, w = Lerp(head,tail,u);
                    var p = a*(v*v) + b*(2*u*v) + c*(u*u);
                    var tangent = ((b-a)*v + (c-b)*u).normalized;
                    var spine = new Vector2(tangent.y,-tangent.x);
                    var tip = p + tangent*w*1.65f + spine*w*(1.25f+.36f*Sin(angle*2+i));
                    Gem(p + spine*.35f*w, tip, w*.28f, body, edge);
                    Tip(p - spine*.36f*w, p - spine*.79f*w, p + tangent*w*.78f, edge);
                }
            }

            void Dragon()
            {
                float roar = SmoothStep(0, 1, (t-.16f)*3.81f);
                float snap = Sin(angle*2);
                var nape = new Vector2(-13,6);
                var coil = new Vector2(-56 - snap*3,8 + 4*Cos(angle));
                var chin = new Vector2(-38 + 6*Cos(angle),-16+snap*4);
                var tail = new Vector2(-77,-20+6*Cos(angle));
                Coil(chin, new(-71,10+snap*6), tail, 3, .1f);
                Coil(coil, new(-21,-26+snap*4), chin, 5.6f, 3);
                Coil(nape, new(-54,29+snap*6), coil, 7, 5.6f);
                if (detail)
                {
                    for (int i=0; i<3; i++)
                    {
                        var p = P(new(-28-i*11,16+snap*3));
                        var q = P(new(-54-i*14,27-i*10 + 6*Cos(angle+i)));
                        ArcBolt(p,q,fx.beat + i * 17,3.9f);
                    }
                    ArcBolt(P(chin), P(tail+new Vector2(-9,-5)),fx.beat,3.42f);
                }
                // Swept antlers, forks, crown, and cheek streamers.
                for (int i=0; i<2; i++)
                {
                    var root = new Vector2(-3-i*4, 3+i);
                    var fork = new Vector2(-13-i*8,10+i*3);
                    Plume(root, fork+new Vector2(-4,1), new(-17-i*18,24+i*3+snap*2),
                        3, 3, 0, body, gleam);
                    Gem(fork+new Vector2(3,-1), fork+new Vector2(-12,5+snap), 1.91f, body, gleam);
                    Gem(fork+new Vector2(2,-1), fork+new Vector2(-3,11), 1.69f, edge, gleam);
                }
                for (int i=0; i<5; ++i)
                {
                    var root = new Vector2(-2,3-1.84f*i);
                    var tip = new Vector2(-24-i*2,13-5*i + snap*2);
                    Plume(root,new(-12,5-i*3),tip,2,4,0,body,edge,4);
                    Gem(root,tip+new Vector2(4,1),1.19f,edge,gleam);
                }
                // Long narrow muzzle, separated fangs and a hinged lower jaw.
                Face(new(-11,3), new(-2,5), new(11,-3), new(-8,-6), dusk);
                Face(new(-5,4), new(5,0), new(11,-3), new(0,-3), body);
                Face(new(-7,-3), new(10,-2), new(12,-5), new(-6,-5), edge);
                Gem(new(6,-3),new(14,-3),2.81f,edge,gleam);
                Tip(new(10,-2),new(12,-3),new(10,-4),ink);
                Eye(1);
                for (int j = 0; j<5; ++j)
                {
                    float k = 3 + 2*j;
                    Tip(new(k,-4),new(k+2,-4),new(k-.6f,j==3 ? -10 : -7),gleam);
                }
                var jaw = new Vector2(10-4*roar,-8-9*roar);
                Plume(new(-8,-4), new(-4,-8-8*roar), jaw, 2, 3.3f, 1.65f, body, gleam);
                Tip(jaw+new Vector2(-2,-1),jaw+new Vector2(1,0),jaw+new Vector2(1,4),gleam);
                Plume(new(6,-4),new(17,-8),new(18,5+snap*4),.9f,1.3f,0,edge,gleam);
                Plume(new(-5,-4),new(-12,-14-4*roar),new(-27,-8+snap*4),1,1.3f,0,edge,gleam);
                if (t > .39f)
                {
                    var muzzle = P(new(9,-9));
                    var elbow = P(new(16+3*snap,-16));
                    var to = Vector3.Lerp(elbow,impact + Y*.15f, SmoothStep(0,1,(t-.39f)*4.7f));
                    ArcBolt(muzzle, elbow, fx.beat, 1.9f);
                    ArcBolt(elbow, to, fx.beat + 13, 4.45f);
                }
            }

            // Restrict arc width and subdivision count independently from range.
            void ArcBolt(Vector3 a, Vector3 b, int seed, float kink)
            {
                Vector3 p = a;
                int n = detail ? 9 : 5;
                for (int i=1; i<=n; i++)
                {
                    Vector3 q = Vector3.Lerp(a,b,(float)i/n);
                    if (i<n) q += (y*Cos(seed+i*2.8f)+x*Sin(seed+i*2.6f)) * kink;
                    Vector3 normal = Vector3.Cross(fx.forward,q-p).normalized * x.magnitude;
                    fx.Quad(p-normal,q-normal,q+normal,p+normal,body,body);
                    fx.Quad(p,q,q+normal*.75f,p+normal*.75f,gleam,gleam);
                    p = q;
                }
            }

            void Paw(Vector2 joint, Vector2 elbow, Vector2 toe, bool near)
            {
                var baseColor = near ? body : dusk;
                var rim = near ? gleam : body;
                Plume(joint, joint+new Vector2(-4,-4), elbow, 4.1f, 3.5f, 2, baseColor, rim);
                Plume(elbow, Vector2.Lerp(elbow,toe,.58f)+Vector2.up, toe, 2, 1.7f, 1.95f, baseColor,rim,3);
                Gem(toe+new Vector2(-2,2),toe+new Vector2(3,-1),2.06f,baseColor,rim);
                if (near)
                {
                    Gem(elbow-Vector2.up, toe+new Vector2(2,-1), 1, edge, gleam);
                    Tip(toe+Vector2.up, toe+new Vector2(3,-1), toe+new Vector2(4,-2), gleam);
                }
            }

            void Wolf()
            {
                float gallop = Sin(angle * 1.44f - .61f);
                float leap = Sin(angle * 1.44f - 1.42f);
                var haunch = new Vector2(-46+3*leap,-10+4*gallop);
                var shoulder = new Vector2(-15,-6);
                var knee = haunch+new Vector2(-7+7*leap,-9);
                Paw(haunch,knee+new Vector2(8,0),knee+new Vector2(1,-8), false);
                Paw(shoulder,new(-9-6*leap,-15),new(-4-8*leap,-24),false);

                // The tail is three opposed S curves of wind. Negative space
                // between the tips distinguishes them from a solid fur plume.
                for (int i=0; i<3; ++i)
                {
                    float swish = 5*Sin(angle*1.5f-i*.62f);
                    var turn = new Vector2(-67+3*i, -7+swish+i*3);
                    Plume(haunch,new(-55,10+swish+3*i),turn,3,5,3,dusk,body);
                    Plume(turn,new(-79,-15+swish+i*3),new(-92+4*i,2+swish+2*i),3,5,0,body,edge);
                    Plume(haunch,new(-52,16+swish+3*i),turn+new Vector2(-4,-1),1,2,0,edge,gleam);
                }
                Plume(haunch,new(-36,-14),shoulder,7.21f,4.1f,8.7f,dusk,body);
                Plume(haunch,new(-34,-5+leap*3),shoulder,5,4,6,body,edge);
                Plume(haunch+new Vector2(-9,-4),new(-41,2+leap*5),new(-23,-4),2,4,0,body,gleam);
                Plume(shoulder,new(-29,-21),haunch+new Vector2(9,-5),5,2,0,body,edge);
                Plume(haunch,new(-47,-19),knee,6,4.7f,2.15f,body,edge);
                Plume(knee,new(-62+8*leap,-24),new(-68+10*leap,-31+6*gallop),2.31f,2,1.82f,edge,gleam);
                Gem(new(-70+10*leap,-32+6*gallop),new(-65+10*leap,-28+6*gallop),2,body,gleam);
                Paw(shoulder,new(-2+3*leap,-14+3*gallop),new(9+4*leap,-20+5*gallop),true);

                Plume(new(-1,0),new(-11,2),new(-27,-10),6,13,0,body,edge);
                for (int i=0; i<6; ++i)
                {
                    var root = new Vector2(-5,4-2.1f*i);
                    Plume(root,new(-15,11-4*i),new(-37+3*Cos(i),9-4*i+leap*3),
                        3.3f,5,0,i%2 == 0 ? body : dusk,edge,6);
                    Plume(root,new(-16,12-4*i),new(-31,9-4*i+leap*3),1.77f,2,0,edge,gleam);
                }
                // Pointed ears and the long bridge of the wolf's nose.
                Tip(new(2,4),new(-5,3),new(-7,15+leap),edge);
                Tip(new(-4,2),new(-12,2),new(-15,14+gallop),gleam);
                Tip(new(-7,4),new(-10,3),new(-13,11+gallop),dusk);
                Face(new(-9,5),new(-2,5),new(6,-2),new(-4,-5),edge);
                Face(new(1,1),new(10,-3),new(8,-6),new(-3,-5),gleam);
                Tip(new(8,-2),new(11,-2),new(9,-5),dusk);
                Tip(new(-3,-4),new(9,-6),new(6,-7),ink);
                Tip(new(-4,-4),new(8,-7),new(4,-8),edge);
                Eye(1);
                Plume(new(-3,-3),new(-8,-2),new(-21,-12),1.5f,3,0,gleam,edge);
                if (detail)
                {
                    Plume(new(-53,12),new(-97,19),new(-85,-11+leap*4),0,3.5f,0,body,gleam,10);
                    Plume(new(14,-15),new(22,-34),new(-35,-36+leap*4),0,4.5f,0,body,gleam,12);
                }
            }
        }
    }
}
