using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoTargets : IDisposable
    {
        static readonly Vector3[] Layout =
        {
            // World-space positions, staggered so the first target clears the player's silhouette.
            new Vector3(1.42f,0,-1.04f), new Vector3(-3.82f,0,.82f), new Vector3(2.74f,0,3.8f),
            new Vector3(-6.9f,0,-3.25f), new Vector3(6.1f,0,-.22f), new Vector3(-1.04f,0,6.55f),
            new Vector3(-7.05f,0,5.28f), new Vector3(8.3f,0,4.24f), new Vector3(-10.65f,0,-.1f),
            new Vector3(10.75f,0,-2.75f), new Vector3(-3.18f,0,-7.38f), new Vector3(3.85f,0,-6.2f)
        };

        sealed class Post
        {
            public Transform model;
            public MeshRenderer renderer;
            public Vector3 axis, offset, goal;
            public float driftTime, recoilAge;
            public bool wasLocked;
            public DojoStatus status;
            public int chain;
            public float stagger, age, swing, height, velocity, hold, squash;
        }

        struct Number
        {
            public string text;
            public int target, amount;
            public Vector3 point;
            public float time, drift;
            public bool heavy;
            public DojoElement element;
        }

        const float Life = .81f;
        const int Segments = 20, Layers = 3;
        static readonly int Flash = Shader.PropertyToID("_Flash");
        readonly GameObject root;
        readonly Post[] posts = new Post[Layout.Length];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly List<Number> numbers = new List<Number>(48);
        readonly Texture2D digits;
        readonly Material ink;
        readonly Mesh shadows;
        readonly Vector3[] points = new Vector3[(Layout.Length+1)*Layers*Segments];
        readonly Color32[] colors = new Color32[(Layout.Length+1)*Layers*Segments];
        readonly Vector3[] circle = new Vector3[Segments];
        bool disposed;

        public int Count { get; private set; }
        public int Hits { get; private set; }
        public int Total { get; private set; }

        public DojoTargets(Transform parent, Transform stage = null)
        {
            arena = stage;
            root = new GameObject("演武场 · 木人阵");
            root.transform.SetParent(parent, false);
            digits = MakeDigits();
            shadows = new Mesh { name = "Dojo contact shadows" };
            shadows.MarkDynamic();
            ink = new Material(Shader.Find("Moonwell/Dojo Ink")) { name = "Dojo shadows", renderQueue = 2980 };
            root.AddComponent<MeshFilter>().sharedMesh = shadows;
            var draw = root.AddComponent<MeshRenderer>();
            draw.sharedMaterial = ink;
            draw.shadowCastingMode = ShadowCastingMode.Off;
            draw.receiveShadows = false;
            for (int i = 0; i < Segments; i++)
            {
                float a = i * 2*PI / Segments;
                circle[i] = new Vector3(Cos(a),0,Sin(a)*.79f);
            }
            SetCount(3);
        }

        internal CragBounds Boundary { get; set; }
        Vector3 Home(int i) => Boundary != null ? FossilRim.Post(i) : Layout[i];
        public Vector3 Position(int i) => Fighting ? foes[i].Position : Home(i) + posts[i].offset;
        internal bool Clear(Vector3 from,Vector3 to) => Boundary == null || Boundary.Clear(from,to,0);
        public Vector3 Center(int i) => Position(i) + Vector3.up * (1.13f + posts[i].height);
        public DojoStatus Status(int i) => posts[i].status;

        // Feedback dummies move briefly, then return to their home marks.
        // Collision, shadows, effects and floating numbers all follow the same position.
        public void Displace(int i, Vector3 delta)
        {
            if (!CanHit(i)) return;
            var p = posts[i];
            delta.y = 0;
            if (Fighting)
            {
                p.goal = Vector3.ClampMagnitude(p.goal + delta, 3.4f);
                return;
            }
            p.goal = Vector3.ClampMagnitude(p.offset + delta, 3.4f);
            if (Boundary != null)
            {
                // Keep the return path to the post clear, even for repeated pulls.
                Vector3 home = Home(i);
                var point = Boundary.Move(Position(i), home+p.goal, .36f);
                if (Boundary.Clear(home,point,.36f)) p.goal = point-home;
                else p.goal = p.offset;
            }
            p.driftTime = .72f;
        }

        public void SetCount(int count)
        {
            count = Clamp(count, 1, Fighting ? SentinelRules.MaxFoes : posts.Length);
            if (Fighting) foeCount = count;
            else dummyCount = count;
            for (int i = count; i < Count; i++) ShowTarget(i, false);
            for (int i = Count; i < count; i++)
            {
                if (posts[i] == null)
                {
                    var model = MoonCourt.Dummy(root.transform);
                    posts[i] = new Post { model = model, renderer = model.GetComponent<MeshRenderer>() };
                }
                ShowTarget(i, true);
                Restore(i);
            }
            Count = count;
            // One draw call for the player and all active posts. Only the
            // centers, radii and opacity change while the formation is fixed.
            var triangles = new int[(Count+1)*Layers*(Segments-2)*3];
            int k = 0;
            for (int n = 0; n < (Count+1)*Layers*Segments; n += Segments)
                for (int j = 1; j < Segments-1; j++)
                {
                    triangles[k++] = n;
                    triangles[k++] = n+j;
                    triangles[k++] = n+j+1;
                }
            shadows.vertices = points;
            shadows.colors32 = colors;
            shadows.triangles = triangles;
        }

        public void Reset()
        {
            turn = 0;
            Hits = Total = 0;
            numbers.Clear();
            for (int i = 0; i < Count; i++) Restore(i);
        }

        void Restore(int i, bool revive = false)
        {
            var p = posts[i];
            p.status = new DojoStatus();
            p.offset = p.goal = Vector3.zero;
            p.driftTime = 0;
            p.wasLocked = false;
            p.stagger = 0;
            p.age = p.recoilAge = 2;
            p.chain = 0;
            p.height = p.velocity = p.hold = p.swing = p.squash = 0;
            if (Fighting)
            {
                foes[i].Reset(i, revive, Boundary != null);
                PoseFoe(i, null);
                return;
            }
            p.model.SetPositionAndRotation(Home(i), Quaternion.identity);
            p.model.localScale = Vector3.one;
            p.renderer.SetPropertyBlock(null);
        }

        void FlashPost(Post p, float value)
        {
            if (Fighting) return;
            block.SetFloat(Flash, value);
            p.renderer.SetPropertyBlock(block);
        }

        public void Deflect(int i, Vector3 dir, float stagger, bool perfect = false)
        {
            if (!CanHit(i)) return;
            if (Fighting) foes[i].Deflect(perfect, stagger);
            var p=posts[i];
            p.stagger=stagger;
            p.age=p.recoilAge=0;
            p.swing=21;
            p.axis=Vector3.Cross(Vector3.up,dir);
            FlashPost(p,1);
        }

        public void Hit(int i, int damage, Vector3 dir, float lift, float hang, bool slam, DojoElement element = DojoElement.None, bool secondary = false)
        {
            if (!CanHit(i) || damage <= 0) return;
            var p = posts[i];
            if (p.status.sunderTime > 0) damage = RoundToInt(damage * (1 + .10f * p.status.sunder));
            if (Fighting)
            {
                damage = foes[i].Receive(damage, secondary, lift > 0, slam || lift > 0);
                if (!foes[i].Targetable)
                {
                    p.height = p.velocity = p.hold = 0;
                    lift = 0;
                    slam = false;
                }
                else if (!secondary && !foes[i].Attacking)
                    Displace(i, dir.normalized * (slam ? .32f : .12f));
            }
            Hits++;
            Total += damage;
            dir.y = 0;
            p.axis = Vector3.Cross(Vector3.up, dir.sqrMagnitude < .0001f ? Vector3.forward : dir.normalized);
            p.stagger=0;
            p.swing = slam ? 32 : Clamp(16 + damage*.075f, 18, 31);
            p.chain = p.age < .48f ? (p.chain+1)%3 : 0;
            p.age = p.recoilAge = 0;
            FlashPost(p, 1);
            if (slam)
            {
                p.hold = 0;
                p.velocity = -Max(12, p.height * 14);
                if (p.height <= .001f) p.squash = .23f;
            }
            else
            {
                if (lift > 0) p.velocity = Max(p.velocity, Sqrt(2 * Gravity * lift));
                if (lift > 0 || p.height > 0 || p.velocity > 0)
                    p.hold = Max(p.hold, hang);
            }
            // Merge same-frame secondary impacts instead of overprinting digits.
            for (int k = numbers.Count-1; k >= 0 && numbers[k].time < .045f; k--)
            {
                var prior = numbers[k];
                if (prior.target != i) continue;
                prior.amount += damage;
                prior.text = prior.amount.ToString();
                if (element != DojoElement.None) prior.element = element;
                numbers[k] = prior;
                return;
            }
            numbers.Add(new Number
            {
                target = i, amount = damage, element = element,
                text = damage.ToString(),
                point = Position(i) + Vector3.up * ((Fighting ? 3.18f : 2.23f) + p.height),
                drift = p.chain == 0 ? 0 : p.chain == 1 ? -1 : 1,
                heavy = slam || lift > 0
            });
        }

        const float Gravity = 23f;

        public void Step(float dt, Vector3 hero)
        {
            dt = Max(0, dt);
            var local = root.transform.worldToLocalMatrix;
            Shade(0, hero, .81f, local);
            for (int i = 0; i < Count; i++)
            {
                var p = posts[i];
                if (p.age < .105f) FlashPost(p, Clamp01((.105f - p.age - dt)*16));
                var state = p.status;
                float motion = Motion(i, dt);
                if (state.locked > 0) FlashPost(p, .36f);
                else if (p.wasLocked && p.age >= .105f) FlashPost(p, 0);
                p.wasLocked = state.locked > 0;
                p.age += dt;
                p.recoilAge += motion;
                if (!Fighting)
                {
                    p.driftTime -= motion;
                    if (p.driftTime <= 0) p.goal = Vector3.zero;
                    p.offset = Vector3.Lerp(p.offset, p.goal, 1 - Exp(-(p.driftTime > 0 ? 17 : 5)*motion));
                    if (p.driftTime <= 0 && p.offset.sqrMagnitude < .00001f) p.offset = Vector3.zero;
                }
                p.squash *= Exp(-16 * motion);
                if (p.height > 0 || p.velocity != 0)
                {
                    float left = motion;
                    if (p.velocity > 0)
                    {
                        float up = Min(left, p.velocity/Gravity);
                        p.height += up * (p.velocity - Gravity * up * .5f);
                        p.velocity = Max(0, p.velocity - Gravity * up);
                        left -= up;
                    }
                    if (left > 0 && p.hold > 0)
                    {
                        float held = Min(left, p.hold);
                        p.hold -= held;
                        left -= held;
                        p.velocity = 0;
                    }
                    p.height += left * (p.velocity - Gravity * left * .5f);
                    p.velocity -= left * Gravity;
                    if (p.height <= 0)
                    {
                        p.squash = Clamp(-p.velocity * .016f, .1f, .24f);
                        p.height = p.velocity = p.hold = 0;
                    }
                }
                Vector3 pos = Position(i) + Vector3.up*p.height;
                if (Fighting)
                {
                    Shade(i+1, pos, .92f, local);
                    continue;
                }
                float recoil = p.recoilAge - Clamp(p.recoilAge-.06f,0,p.stagger);
                float tilt = p.swing * Sin(recoil*24) * Exp(-recoil*6.4f);
                p.model.SetPositionAndRotation(pos, Abs(tilt) < .01f ? Quaternion.identity : Quaternion.AngleAxis(tilt, p.axis));
                p.model.localScale = new Vector3(1+p.squash*.5f, 1-p.squash, 1+p.squash*.5f);
                Shade(i+1, pos, .67f, local);
            }
            shadows.vertices = points;
            shadows.colors32 = colors;
            shadows.RecalculateBounds();
            for (int i = numbers.Count-1; i >= 0; i--)
            {
                Number n = numbers[i];
                n.time += dt;
                if (n.time >= Life) numbers.RemoveAt(i);
                else numbers[i] = n;
            }
        }

        void Shade(int slot, Vector3 center, float radius, Matrix4x4 local)
        {
            float air = Clamp01(center.y * .43f);
            center.y = .041f;
            int k = slot*Segments*Layers;
            for (int layer = 0; layer < Layers; layer++)
            {
                float r = radius * (1-layer*.231f) * (1-air*.22f);
                var color = new Color32(5, 13, 30, (byte)((51+layer*32)*(1-air*.57f)));
                for (int i = 0; i < Segments; i++)
                {
                    points[k] = local.MultiplyPoint3x4(center + circle[i]*r);
                    colors[k++] = color;
                }
            }
        }

        // Small 3 x 5 glyphs, with one pixel of outline per side. Point
        // sampling and whole-pixel scale keep the numbers clear at any zoom.
        static Texture2D MakeDigits()
        {
            string[] masks =
            {
                "111101101101111", "010110010010111", "111001111100111",
                "111001111001111", "101101111001001", "111100111001111",
                "111100111101111", "111001001010010", "111101111101111",
                "111101111001111"
            };
            var atlas = new Texture2D(50,7,TextureFormat.RGBA32,false)
            {
                name = "Dojo numbers", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            Color32[] pixels = new Color32[50*7];
            for (int pass = 0; pass <= 1; pass++)
                for (int n = 0; n < 10; n++)
                    for (int j = 0; j < 15; j++)
                    {
                        if (masks[n][j] != '1') continue;
                        int p = 50 * (5 - j/3) + 5*n + 1 + j%3;
                        if (pass == 1) pixels[p] = new Color32(255,255,255,255);
                        else
                            for (int y = -1; y <= 1; y++)
                                for (int x = -1; x <= 1; x++)
                                    pixels[p+x+y*50] = new Color32(7,13,28,245);
                    }
            atlas.SetPixels32(pixels);
            atlas.Apply(false,true);
            return atlas;
        }

        public void Draw(Camera cam)
        {
            if (!cam || Event.current.type != EventType.Repaint) return;
            Color saved = GUI.color;
            float scale = Max(1, Screen.height / 800f);
            // A colored timer at the base shows the element available for the next strike.
            for (int i = 0; i < Count; i++)
            {
                if (!CanHit(i)) continue;
                if (Fighting) DrawBars(i, cam, scale);
                var state = posts[i].status;
                if (state.markTime <= 0 && state.sunderTime <= 0) continue;
                var uv = cam.WorldToViewportPoint(Position(i));
                float x = Round(uv.x * Screen.width - 15*scale);
                float y = Round((1-uv.y) * Screen.height + 9*scale);
                if (state.markTime > 0)
                    Gauge(x, y, scale, state.markTime/DojoStatus.MarkLife, DojoFX.ElementColor(state.mark));
                if (state.sunderTime > 0)
                    Gauge(x, y+5*scale, scale, state.sunderTime/DojoStatus.SunderLife, new Color32(248,170,72,255));
            }
            foreach (var n in numbers)
            {
                Vector3 screen = cam.WorldToViewportPoint(n.point);
                if (screen.z <= 0) continue;
                float t = n.time/Life;
                int unit = RoundToInt(scale * ((n.heavy ? 4f : 3f) + Max(0, 1-t*6)));
                float x = Round(screen.x*Screen.width + scale*n.drift*(22+20*t) - n.text.Length*2.5f*unit);
                float y = Round((1-screen.y)*Screen.height - scale*(14 + 59*t*(2-t)) - unit*3.5f);
                Color tint = n.heavy ? new Color(1,.76f,.33f) : new Color(1,.97f,.83f);
                if (n.element != DojoElement.None) tint = DojoFX.ElementColor(n.element);
                tint.a = Clamp01((1-t)*3.7f);
                GUI.color = tint;
                foreach (char digit in n.text)
                {
                    GUI.DrawTextureWithTexCoords(new Rect(x,y,unit*5,unit*7), digits,
                        new Rect((digit-'0')*.1f,0,.1f,1));
                    x += unit*5;
                }
            }
            GUI.color = saved;
        }

        static void Gauge(float x, float y, float scale, float value, Color color)
        {
            GUI.color = new Color32(8,16,32,225);
            GUI.DrawTexture(new Rect(x-1,y-1,30*scale+2,3*scale+2),Texture2D.whiteTexture);
            GUI.color = color;
            GUI.DrawTexture(new Rect(x,y,Ceil(30*scale*Clamp01(value)),3*scale),Texture2D.whiteTexture);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var rig in rigs) rig?.Dispose();
            Release(root);
            Release(shadows);
            Release(ink);
            Release(digits);
        }

        static void Release(Object resource)
        {
            if (!resource) return;
            if (Application.isPlaying) Object.Destroy(resource);
            else Object.DestroyImmediate(resource);
        }
    }
}
