using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    // All points are sampled in world space. A dash or camera turn cannot drag a
    // previous blade stroke along with the actor. Crossed cards are visible edge-on.
    internal sealed partial class DojoFX : IDisposable
    {
        const float Tau = PI * 2;
        static readonly Vector3 Y = Vector3.up;
        static readonly Color32 Teal = Ink(0x0D798E), Sea = Ink(0x28DADB), Mint = Ink(0x9EFFF7);
        static readonly Color32 White = Ink(0xFFFFE6), Lemon = Ink(0xFFED96), Gold = Ink(0xFFC659);
        static readonly Color32 Ember = Ink(0xB54734), Red = Ink(0xFF7851), Indigo = Ink(0x5947B8);
        static readonly Color32 Violet = Ink(0xAB88FF), Lilac = Ink(0xE3D5FF);

        struct Stroke
        {
            public int serial, strike, rank, tier;
            public DojoElement elements;
            public string key;
            public float time, phase, life;
            public Vector3 basePoint, axis;
        }

        struct Cue
        {
            public string key;
            public int rank;
            public DojoElement elements;
            public float start, life;
            public Vector3 origin, pos, dir;
        }

        readonly List<Stroke> strokes = new List<Stroke>(80);
        readonly List<Cue> cues = new List<Cue>(64);
        readonly List<Vector3> points = new List<Vector3>(8192);
        readonly List<Color32> colors = new List<Color32>(8192);
        readonly List<int> indices = new List<int>(12288);
        readonly Mesh mesh;
        readonly Material paint;
        readonly MeshRenderer renderer;
        readonly GameObject root;
        float time;
        bool dirty, disposed;
        Matrix4x4 local;

        public DojoFX(Transform parent, Camera view = null)
        {
            pixelView = view;
            root = new GameObject("剑痕与火花");
            root.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Dojo strokes" };
            mesh.MarkDynamic();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = root.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;
            paint = new Material(Shader.Find("Moonwell/Dojo Ink")) { name = "Dojo ink" };
            renderer.sharedMaterial = paint;
            RenderPipelineManager.beginCameraRendering += BeforeRender;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            RenderPipelineManager.beginCameraRendering -= BeforeRender;
            Release(root);
            Release(mesh);
            Release(paint);
        }

        static void Release(UnityEngine.Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }

        public void Clear()
        {
            strokes.Clear();
            cues.Clear();
            effects.Clear();
            waveSegments.Clear();
            cuts.Clear();
            blade = DojoElement.None;
            points.Clear();
            indices.Clear();
            colors.Clear();
            dirty = false;
            if (renderer) renderer.enabled = false;
        }

        // Step starts a frame. Move and Swing can append instantaneous effects
        // after this point. Only one mesh upload is needed before the camera.
        public void Step(float dt)
        {
            time += Max(0f, dt);
            BeginElementStep();
            for (int i = strokes.Count - 1; i >= 0; i--)
                if (time - strokes[i].time > strokes[i].life) strokes.RemoveAt(i);
            for (int i = cues.Count - 1; i >= 0; i--)
                if (time - cues[i].start > cues[i].life) cues.RemoveAt(i);
            if (disposed || !root) return;
            local = root.transform.worldToLocalMatrix;
            points.Clear();
            colors.Clear();
            indices.Clear();
            dirty = true;
        }

        void BeforeRender(ScriptableRenderContext _, Camera __) => Flush();

        public void Flush()
        {
            if (!dirty || disposed || !root) return;
            dirty = false;
            for (int i = 1; i < strokes.Count; i++)
            {
                var a = strokes[i - 1];
                var b = strokes[i];
                if (a.serial == b.serial && a.strike == b.strike && a.key == b.key &&
                    b.phase >= a.phase && b.time - a.time < .12f) Ribbon(a, b);
            }
            foreach (var c in cues) Pulse(c, Clamp01((time - c.start) / c.life));
            DrawElements();
            renderer.enabled = points.Count > 0;
            if (!renderer.enabled) return;
            mesh.Clear(false);
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, true);
        }

        public void Swing(int serial, string key, int rank, int strike, Vector3 origin, Vector3 pos,
            Vector3 dir, Vector3 hilt, Vector3 tip, float phase)
        {
            dirty = true;
            float p = Clamp01(phase);
            var hue = Pigment(blade);
            if (key is "b4" or "b5")
            {
                float glint = Sin(p*PI);
                Shard(hilt,tip+(tip-hilt).normalized*(.21f*glint),.055f*glint,hue.mid,hue.hot);
                Star(tip,.16f*glint,hue.light);
            }
            if (key == "thrust")
            {
                if (rank >= 6) return; // Travel is continuous through all five hit windows.
                float charge = Sin(p * PI);
                Shard(hilt, tip + dir * (.38f * charge), .09f * charge, hue.mid, hue.hot);
                Star(tip, charge * (strike == 5 ? .37f : .23f), hue.light);
            }
            if ((key is "iaiWide" or "iaiReturn" or "iaiAir") && rank >= 6)
            {
                float width = .043f + .032f * p;
                Arc(pos + Y, dir, 3.84f, width, 2.15f, -p * Tau, blade == DojoElement.None ? Lilac : hue.light, White, .90f);
            }
            if ((key is "iaiUp" or "iaiTurn" or "iaiDive") && rank >= 3)
            {
                Shard(origin + Y * .06f, pos + Y * .06f + dir * .46f, .105f, blade == DojoElement.None && rank >= 6 ? Violet : hue.mid, White);
            }
            var axis = tip - hilt;
            if (axis.sqrMagnitude < .001f) return;
            if (strokes.Count >= 160) strokes.RemoveAt(0);
            strokes.Add(new Stroke
            {
                serial = serial, strike = strike, rank = rank, key = key, time = time, phase = p, elements = blade, tier = bladeTier,
                basePoint = hilt, axis = axis, life = key == "thrust" ? .095f : rank >= 6 ? .195f : .148f
            });
        }

        void Ribbon(Stroke a, Stroke b)
        {
            bool wide = b.key is "iaiWide" or "iaiReturn" or "iaiAir";
            bool draw = wide || b.key is "iaiUp" or "iaiTurn" or "iaiDive";
            bool warm = b.key is "reverse" or "cleave" or "b1" or "b2" or "b5";
            bool purple = draw && b.rank >= 6;
            var shade = purple ? Indigo : warm ? Ember : Teal;
            var mid = purple ? Violet : warm ? Red : Sea;
            var edge = purple ? Lilac : warm ? Lemon : Mint;
            float reach = wide ? (b.rank >= 6 ? .68f : b.rank >= 3 ? .49f : .12f)
                : draw ? .32f : .08f + .034f * (b.rank - 1);
            // Fill wide angular intervals at low frame rates without slowing the swing.
            int steps = Clamp(CeilToInt(Vector3.Angle(a.axis, b.axis) / 12f), 1, 10);
            Vector3 prev = default, band = default;
            float prevFade = 0;
            bool enchanted = b.elements != DojoElement.None;
            if (enchanted)
            {
                var hue = Pigment(Pick(b.elements, FloorToInt(b.phase * 5)));
                shade = hue.dark;
                mid = hue.mid;
                edge = hue.light;
            }
            for (int i = 0; i <= steps; ++i)
            {
                float t = (float)i / steps;
                var axis = Vector3.Slerp(a.axis, b.axis, t);
                float phase = Lerp(a.phase, b.phase, t);
                float age = (time - Lerp(a.time, b.time, t)) / b.life;
                float f = Clamp01(1f - age);
                float width = Sqrt(Max(0f, Sin(phase * PI)) * f);
                Vector3 rim = Vector3.Lerp(a.basePoint, b.basePoint, t) + axis * (1f + reach * width);
                var span = axis * width;
                if (i > 0)
                {
                    float opacity = Min(1f, (prevFade + f) * 1.18f);
                    if (enchanted)
                    {
                        // Quantise the two ends of each band, retaining the exact swept arc.
                        // Inner compression streaks follow the same interpolated pose.
                        // The outer edge stays at the weapon's actual sweep.
                        if (b.tier >= 2)
                        {
                            InkBand(prev, rim, band, span, -.81f, -.70f, mid, opacity * .77f);
                            InkBand(prev, rim, band, span, -.70f, -.64f, edge, opacity);
                        }
                        if (b.tier >= 3)
                            InkBand(prev, rim, band, span, -.96f, -.90f, edge, opacity * .82f);
                        InkBand(prev, rim, band, span, -.56f, -.28f, shade, opacity);
                        InkBand(prev, rim, band, span, -.28f, -.12f, mid, opacity);
                        InkBand(prev, rim, band, span, -.12f, -.04f, edge, opacity);
                        InkBand(prev, rim, band, span, -.04f, .03f, White, opacity);
                        if (i == steps && width > .36f && points.Count < 30000)
                        {
                            int seed = b.strike + FloorToInt(b.phase * 10);
                            var wake = ((prev - rim).normalized - axis.normalized * .71f).normalized;
                            ForceAccent(Pick(b.elements, seed), rim, wake,
                                width * (.34f + .17f * b.tier), opacity, seed, b.tier);
                        }
                    }
                    else
                    {
                        Strip(prev, rim, band, span, -.78f, -.35f, shade, mid, opacity * .46f);
                        Strip(prev, rim, band, span, -.35f, -.13f, mid, edge, opacity * .88f);
                        Strip(prev, rim, band, span, -.13f, -.055f, edge, edge, opacity);
                        Strip(prev, rim, band, span, -.055f, .022f, White, White, opacity);
                        if (draw || b.rank >= 6)
                            Strip(prev, rim, band, span, .088f, .122f, Gold, Lemon, opacity);
                    }
                }
                prev = rim; band = span; prevFade = f;
            }
        }

        void Strip(Vector3 a, Vector3 b, Vector3 x, Vector3 y, float inner, float outer,
            Color32 dim, Color32 bright, float opacity)
        {
            Quad(a + x * inner, b + y * inner, b + y * outer, a + x * outer,
                Tint(dim, opacity), Tint(bright, opacity));
        }

        internal void TipFlash(Vector3 point) =>
            Queue("waveTip",1,point,point,Vector3.forward,.17f);

        public void Impact(Vector3 point, bool heavy)
        {
            Queue("impact", heavy ? 6 : 1, point, point, Vector3.forward, heavy ? .27f : .185f);
        }

        public void Hit(string key, int rank, Vector3 origin, Vector3 pos, Vector3 dir)
        {
            if (key is "slash" or "reverse" or "rise" or "b1" or "b2" or "b3" or "b4" ||
                key == "thrust" && rank >= 6) return;
            Queue(key, rank, origin, pos, Facing(dir), key == "thrust" ? .134f : .26f);
        }

        public void DashLink(Vector3 pos, Vector3 from, Vector3 to)
        {
            // Keep the heel mark on the incoming path and at the actual take-off height.
            var pivot = pos + Y * .075f;
            Queue("dashLink", 1, pivot - Facing(from) * .16f, pivot, Facing(to), .23f);
        }

        void Queue(string key, int rank, Vector3 origin, Vector3 pos, Vector3 dir, float life)
        {
            if (cues.Count >= 96) cues.RemoveAt(0);
            cues.Add(new Cue { key = key, rank = rank, elements = key == "impact" ? DojoElement.None : blade,
                origin = origin, pos = pos, dir = dir, start = time, life = life });
            dirty = true;
        }

        void Pulse(Cue c, float t)
        {
            float f = 1f - t;
            bool high = c.rank >= 6, mid = c.rank >= 3;
            var right = Vector3.Cross(Y, c.dir);
            bool infused = c.elements != DojoElement.None;
            var hue = Pigment(c.elements);
            var fire = infused ? hue.mid : high ? Violet : Sea;
            var deep = infused ? hue.dark : high ? Indigo : Teal;
            var bright = infused ? hue.light : high ? Lilac : Mint;
            var spark = infused ? hue.light : Gold;
            switch (c.key)
            {
                case "waveTip":
                    Star(c.pos,.22f*f,bright);
                    break;
                case "dashLink":
                    KickOff(c, right, t, f);
                    break;
                case "impact":
                    Star(c.pos, (high ? .72f : .43f) * f * f, Lemon);
                    Burst(c.pos, t, high ? 1.12f : .69f, high ? 13 : 8, Gold);
                    break;
                case "b5":
                    var point = c.pos+c.dir*1.76f;
                    point.y = .05f;
                    Burst(point,t,mid?.76f:.43f,mid?12:6,spark);
                    break;
                case "cleave":
                case "JD":
                    var ground = c.pos + c.dir * (c.key == "JD" ? .15f : 1.54f);
                    ground.y = .057f;
                    Burst(ground, t, mid ? 1.03f : .66f, mid ? 17 : 9, infused ? fire : Red);
                    if (c.key == "JD")
                        Arc(ground, c.dir, 1.84f * (1f - f * f * f), .145f * f, 0, Tau, infused ? fire : Red, spark, f, 9);
                    break;
                case "thrust":
                    var center = c.pos + Y * 1.23f;
                    for (int i = 0; i < 6; i++)
                    {
                        float angle = i * Tau / 6f;
                        var offset = (right * Cos(angle) + Y * Sin(angle)) * .16f;
                        Shard(center + offset + c.dir * (.42f + t), center + offset * .37f + c.dir * 2.53f, .037f * f, hue.mid, hue.light);
                    }
                    break;
                case "iaiReturn":
                case "iaiAir":
                case "iaiWide":
                    float radius = high ? 3.84f : mid ? 3f : 2.16f;
                    float width = high ? Tau : (mid ? 270f : 160f) * Deg2Rad;
                    float power = f * (.46f + .54f * Sin(PI * Min(t * 2.6f, 1f)));
                    var pivot = c.pos + Y;
                    Arc(pivot, c.dir, radius, .39f * power, -width / 2f, width, deep, fire, power);
                    Arc(pivot, c.dir, radius, .108f * power, -width / 2f, width, bright, White, f);
                    Arc(pivot, c.dir, radius + .16f, .052f * f, -width / 2f, width, spark, White, f, 6);
                    for (int i = 0; i <= (high ? 21 : 9); i++)
                    {
                        float angle = width * ((float)i / (high ? 21 : 9) - .5f);
                        var ray = c.dir * Cos(angle) + right * Sin(angle);
                        var p = pivot + ray * radius;
                        Shard(p, p + (ray + right * .37f + Y * Sin(i * 2.4f)) * (.19f + t), .042f * f, spark, White);
                    }
                    break;
                case "iaiDive":
                case "iaiTurn":
                case "iaiUp":
                    var a = c.origin + Y * .075f;
                    var b = c.pos + c.dir * .5f + Y * .075f;
                    Shard(a, b, .24f * f, deep, fire);
                    Shard(a + Y * .021f, b + Y * .021f, .068f * f, hue.light, White);
                    if (!mid) break;
                    int count = high ? 21 : 13;
                    float extent = (high ? 1.8f : 1.2f) * .6f;
                    for (int i = 0; i < count; i++)
                    {
                        float q = (i + .5f) / count;
                        float age = Clamp01(t - (high ? (1f - q) * .065f : q * .22f));
                        float size = Sin(PI * Pow(age, .69f));
                        float h = size * (high ? 3.2f : 1.95f) * (.47f + .43f * Sin(q * PI) + .18f * Cos(36f * q));
                        float side = (i % 2 == 0 ? -1f : 1f) * extent;
                        var start = Vector3.Lerp(a, b, q) + right * (side * .12f);
                        var end = start + Y * h + right * (side * .37f * size) + c.dir * (.3f * size);
                        Shard(start, end, .149f * size, deep, fire);
                        Shard(start, end, .049f * size, bright, White);
                        Shard(end, end + (Y + right * side) * (.43f * size), .037f * size, i % 3 == 0 ? spark : hue.light, White);
                    }
                    break;
                case "guard":
                case "perfect":
                    var guard = c.pos + c.dir * .88f + Y * 1.32f;
                    bool parry = c.key == "perfect";
                    Star(guard, (parry ? .91f : .46f) * f, parry ? Gold : Mint);
                    Burst(guard, t, parry ? 1.22f : .64f, 13, parry ? Gold : Sea);
                    break;
            }
        }

        void KickOff(Cue c, Vector3 right, float t, float f)
        {
            var back = Facing(c.origin - c.pos);
            float spread = 1f - f * f * f;
            Arc(c.origin, back, .33f + .91f * spread, .092f * f, -1.04f, 2.08f, Sea, Mint, .77f * f);
            Arc(c.pos, -c.dir, .27f + .62f * spread, .14f * f, -1.32f, 2.64f, Teal, Mint, .94f * f);

            // The spray carries incoming momentum across a turn. Bias it backwards
            // even for a straight double dash, where subtracting equal vectors gives zero.
            var kick = Facing(-back - c.dir * 1.5f);
            var side = Vector3.Cross(Y, kick);
            for (int i = -3; i <= 3; ++i)
            {
                float angle = i * .35f;
                var ray = kick * Cos(angle) + side * Sin(angle);
                float length = i % 2 == 0 ? 1.35f : .93f;
                var tip = c.pos + ray * (.3f + spread * length) + Y * (.15f * Sin(t * PI));
                Shard(tip - ray * (.42f * f), tip, .056f * f, Tint(Teal, .32f * f), Tint(Mint, f));
            }

            // The second push leaves two short, low rails along the outgoing path.
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var edge = c.pos + right * (sign * .61f) + Y * .12f;
                var tail = edge + c.dir * (1.84f * t * t - .35f);
                var nose = edge + c.dir * (.13f + 2.44f * t);
                Shard(tail, nose, .074f * f, Tint(Sea, .42f * f), Tint(Lemon, f));
            }
        }

        public void Move(string key, float phase, Vector3 pos, Vector3 dir)
        {
            dirty = true;
            float p = Clamp01(phase);
            dir = Facing(dir);
            var side = Vector3.Cross(Y, dir);
            var ground = new Vector3(pos.x, .055f, pos.z);
            float strength = Min(1f, Min(p * 8f, (1f - p) * 6f));
            switch (key)
            {
                case "flight":
                case "ride":
                case "thrust":
                case "dash":
                    bool ride = key != "dash";
                    var hue = Pigment(ride ? blade : DojoElement.None);
                    int n = ride ? 13 : 8;
                    var anchor = pos + Y * (ride ? .24f : .77f);
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * Tau / n + (ride ? p * 5f : .33f);
                        var offset = side * (.54f * Cos(a)) + Y * ((ride ? .24f : .61f) * Sin(a));
                        float length = (ride ? 2.85f : 1.59f) + .57f * Sin(i * 3.76f + time * 23f);
                        var tail = anchor + offset * 1.24f - dir * (length * strength);
                        var front = anchor + offset * (ride ? .48f : 1f) + dir * (ride ? .71f : .05f);
                        Shard(tail, front, (ride ? .061f : .041f) * strength,
                            Tint(hue.dark, .21f), Tint(ride && i % 4 == 1 ? hue.hot : hue.light, strength * .89f));
                    }
                    if (ride)
                    {
                        var nose = anchor + dir * 1.52f;
                        Shard(anchor - dir * 2.8f, nose, .24f * strength, Tint(blade == DojoElement.None ? Indigo : hue.dark, .2f), hue.light);
                        Shard(anchor - dir * 1.8f, nose, .079f * strength, hue.mid, White);
                        Star(nose, .34f * strength, blade == DojoElement.None ? Lemon : hue.light);
                    }
                    break;
                case "jump":
                    float lift = Max(0f, 1f - p * 3.2f), land = Max(0f, p * 6f - 5f);
                    float power = Max(lift, land);
                    if (power > 0)
                        Arc(ground, dir, .61f + .53f * (1f - power), .082f * power, 0, Tau, Sea, Mint, power * .78f, 7);
                    break;
                case "guard":
                    var center = pos + Y * 1.26f;
                    float angle = 1.08f;
                    float flash = Max(0f, 1f - p * 4f);
                    Arc(center, dir, 1.08f, .23f, -angle, 2f * angle, Teal, Sea, .29f + .42f * flash);
                    Arc(center, dir, 1.08f, .055f, -angle, 2f * angle, Mint, White, .76f);
                    for (int i = -1; i <= 1; i++)
                    {
                        float a = i * angle;
                        var knot = center + (dir * Cos(a) + side * Sin(a)) * 1.08f;
                        Star(knot, (i == 0 ? .25f : .15f) * (1f + flash), Mint);
                    }
                    break;
                case "charge":
                    var focus = pos + Y * 1.06f - side * .33f + dir * .26f;
                    for (int i = 0; i < 12; i++)
                    {
                        float a = 2.4f * i + time * .7f;
                        float r = Repeat(i * .38f - time * 2.3f, 1f);
                        var ray = dir * Cos(a) + side * Sin(a) + Y * (.48f * Sin(i * 4.27f));
                        var at = focus + ray * (r * 1.18f);
                        Shard(at + ray * .33f, at, .043f * (1f - r), Tint(Teal, .16f), p > .85f ? Lemon : Mint);
                    }
                    Star(focus, .10f + .23f * p + .25f * Clamp01(10f * p - 9f), p > .85f ? Gold : Mint);
                    break;
            }
        }

        static Vector3 Facing(Vector3 dir)
        {
            dir.y = 0;
            return dir.sqrMagnitude > .0001f ? dir.normalized : Vector3.forward;
        }

        static Color32 Ink(int value) => new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);

        static Color32 Tint(Color32 c, float alpha)
        {
            c.a = (byte)RoundToInt(255f * Clamp01(alpha));
            return c;
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 inner, Color32 outer)
        {
            int n = points.Count;
            if (n >= 65528) return;
            points.Add(local.MultiplyPoint3x4(a));
            points.Add(local.MultiplyPoint3x4(b));
            points.Add(local.MultiplyPoint3x4(c));
            points.Add(local.MultiplyPoint3x4(d));
            colors.Add(inner); colors.Add(inner);
            colors.Add(outer); colors.Add(outer);
            indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
            indices.Add(n); indices.Add(n + 2); indices.Add(n + 3);
        }

        void Shard(Vector3 a, Vector3 b, float radius, Color32 from, Color32 to)
        {
            var ray = b - a;
            if (radius < .003f || ray.sqrMagnitude < .0001f) return;
            ray.Normalize();
            var x = Vector3.Cross(ray, Abs(ray.y) > .85f ? Vector3.right : Y).normalized * radius;
            var y = Vector3.Cross(ray, x);
            var m = Vector3.Lerp(a, b, .59f);
            Quad(a, m + x, b, m - x, from, to);
            Quad(a, m + y, b, m - y, from, to);
        }

        void Star(Vector3 p, float size, Color32 ink)
        {
            var y = Y * size;
            var x = Vector3.right * (size * .81f);
            var z = Vector3.forward * (size * .73f);
            Shard(p - y, p + y, size * .12f, ink, White);
            Shard(p - x, p + x, size * .098f, ink, White);
            Shard(p - z, p + z, size * .098f, ink, White);
        }

        void Burst(Vector3 p, float t, float size, int count, Color32 ink)
        {
            float f = 1f - t;
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2.4f;
                var ray = new Vector3(Cos(angle), .22f + .21f * (i % 6), Sin(angle)) * (size * (.47f + .09f * (i % 7)));
                var at = p + ray * (1f - f * f) - Y * (.69f * t * t);
                Shard(at, at + ray * (.42f * f), .061f * f * size, ink, i % 3 == 2 ? Lemon : White);
            }
        }

        void Arc(Vector3 pivot, Vector3 direction, float radius, float width, float start, float span,
            Color32 inner, Color32 outer, float opacity, int breaks = 0)
        {
            if (radius < .01f || width < .003f || Abs(span) < .01f) return;
            int n = Max(4, CeilToInt(Abs(span) * 12f));
            var side = Vector3.Cross(Y, direction);
            var prev = direction * Cos(start) + side * Sin(start);
            var a = Tint(inner, opacity);
            var b = Tint(outer, opacity);
            float r = Max(0f, radius - width);
            for (int i = 1; i <= n; i++)
            {
                float angle = start + span * i / n;
                var next = direction * Cos(angle) + side * Sin(angle);
                if (breaks == 0 || i % breaks != 0)
                    Quad(pivot + prev * r, pivot + next * r, pivot + next * radius, pivot + prev * radius, a, b);
                prev = next;
            }
        }
    }
}
