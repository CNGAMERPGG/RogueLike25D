using UnityEngine;
using RogueLike25D.Moonwell;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        Material maskMaterial;
        readonly RenderTexture[] masks = new RenderTexture[5];
        readonly Texture2D[] digits = new Texture2D[12];
        readonly string[] glyphs ={
            "01110100011001110101110011000101110","00100011000010000100001000010001110",
            "01110100010000100110010001000011111","11110000010000101110000010000111110",
            "00010001100101010010111110001000010","11111100001111000001000011000101110",
            "00110010001000011110100011000101110","11111000010001000100010000100001000",
            "01110100011000101110100011000101110","01110100011000101111000010001001100",
            "00100001000010000100001000000000100","00000000000000000000000000010000100"
        };
        void DisposeEffects()
        {
            foreach (var texture in arms.Values) if (texture) UnityEngine.Object.Destroy(texture);
            foreach (var rt in poses) if (rt) { rt.Release(); UnityEngine.Object.Destroy(rt); }
            foreach (var rt in masks) if (rt) { rt.Release(); UnityEngine.Object.Destroy(rt); }
            if (courtLayer) { courtLayer.Release(); UnityEngine.Object.Destroy(courtLayer); }
            if (lantern) UnityEngine.Object.Destroy(lantern);
            foreach (var heart in hearts) if (heart) UnityEngine.Object.Destroy(heart);
            foreach (var t in digits) if (t) UnityEngine.Object.Destroy(t);
            if (maskMaterial) UnityEngine.Object.Destroy(maskMaterial);
        }
        Texture Mask(int index)
        {
            var sheet = Body(index);
            if (!maskMaterial) maskMaterial = new Material(Resources.Load<Shader>("Moonwell/FlashMask"));
            var rt = masks[index];
            if (!rt || !rt.IsCreated())
            {
                if (!rt) rt = masks[index] = new RenderTexture(sheet.width, sheet.height, 0, RenderTextureFormat.ARGB32);
                var prior = RenderTexture.active;
                Graphics.Blit(sheet, rt, maskMaterial);
                RenderTexture.active = prior;
            }
            return rt;
        }
        Texture2D Digit(int n)
        {
            if (digits[n]) return digits[n];
            var tex = new Texture2D(7, 9, TextureFormat.RGBA32, false);
            var pixels = new Color32[63];
            string pattern = glyphs[n];
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < 35; i++)
                {
                    if (pattern[i] != '1') continue;
                    int c = (7 - i / 5) * 7 + 1 + i % 5;
                    if (pass == 1) pixels[c] = new Color32(255, 255, 255, 255);
                    else for (int j = -1; j <= 1; j++) for (int k = -1; k <= 1; k++) pixels[c + j * 7 + k] = new Color32(10, 17, 37, 245);
                }
            tex.SetPixels32(pixels); tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp; tex.Apply(false, true);
            return digits[n] = tex;
        }
        void DamageNumber(Cue e, Vector2 p, float t)
        {
            bool big = e.Kind == "crit";
            string value = e.Kind == "hurt" ? e.Value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) : Mathf.Max(0, Mathf.CeilToInt(e.Value)).ToString() + (big ? "!" : "");
            float pixel = Mathf.Max(2, Mathf.Round((big ? 5.4f + 2 * Mathf.Max(0, 1 - t * 4) : 3.25f) * scale)) / scale;
            float width = (6 * value.Length + 1) * pixel;
            float x = Mathf.Clamp(p.x + ((e.Tick % 5) - 2) * 18 - width / 2, 4, w - width - 4);
            float y = Mathf.Max(20, p.y - zoom * 55 - 60 - 70 * t - 23 * Mathf.Sin(t * Mathf.PI));
            if (p.y < 155) y = p.y + 20 + 50 * t;
            GUI.color = Fade(big ? new Color(1, .72f, .16f) : e.Kind == "hurt" ? new Color(1, .28f, .24f) : Color.white, 1 - t * t * t);
            for (int i = 0; i < value.Length; i++)
                GUI.DrawTexture(new Rect(Mathf.Round((x + i * 6 * pixel) * scale) / scale, Mathf.Round(y * scale) / scale, 7 * pixel, 9 * pixel), Digit(value[i] == '!' ? 10 : value[i] == '.' ? 11 : value[i] - '0'));
            GUI.color = Color.white;
        }
        static Vector2 Rotate(Vector2 v, float theta)
        {
            float a = Mathf.Cos(theta), b = Mathf.Sin(theta);
            return new Vector2(a * v.x - b * v.y, b * v.x + a * v.y);
        }
        void Arc(Vector2 p, Vector2 dir, float radius, float half, float thickness, Color color, bool taper = false)
        {
            var a = p + Rotate(dir, -half) * radius;
            for (int i = 1; i <= 24; i++)
            {
                var b = p + Rotate(dir, (i / 12f - 1) * half) * radius;
                Line(a, b, thickness * (taper ? .12f + .88f * Mathf.Sin((i - .5f) * Mathf.PI / 24) : 1), color); a = b;
            }
        }
        void ParryFlash(Vector2 feet, Vector2 dir, float t, bool? perfect)
        {
            if (dir.sqrMagnitude < .1f) dir = Vector2.right;
            var center = feet - Vector2.up * (18 * zoom);
            var contact = center + dir * (27 * zoom);
            float life = Mathf.Clamp01(1 - t * 1.65f);
            if (life > 0)
            {
                float spread = 1 - life * life;
                float radius = (27 + 19 * spread) * zoom;
                Arc(center, dir, radius, 1.35f, 17 * life, Fade(teal, life), true);
                Arc(center, dir, radius, 1.32f, 11 * life, Fade(gold, life), true);
                Arc(center, dir, radius + 2, 1.16f, 5 * life, Fade(Color.white, life), true);
                Arc(center, dir, radius + 7 + 12 * spread, 1.05f, 4 * life, Fade(mint, life), true);

                // Split sparks along the tangent, leaving the fighter's silhouette readable.
                for (int j = 0; j < 14; j++)
                {
                    var ray = Rotate(dir, (j % 2 == 0 ? 1 : -1) * (.18f + (j / 2) * .31f));
                    float length = 22 + (j * 17 % 32);
                    var tip = contact + ray * (zoom * (9 + length * (.22f + .78f * spread)));
                    var tail = tip - ray * (zoom * length * .34f * life);
                    Line(tail, tip, 4 * life, Fade(j % 3 == 0 ? mint : gold, life));
                    Box(tip.x - 2, tip.y - 2, 4, 4, Fade(ivory, life));
                }
                float flash = Mathf.Clamp01(1 - t * 4);
                if (flash > 0)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        var axis = Rotate(dir, .3f + i * Mathf.PI / 4);
                        var span = axis * ((i % 2 == 0 ? 22 : 11) * zoom * flash);
                        Line(contact - span, contact + span, 9 * flash, Fade(gold, flash));
                        Line(contact - span, contact + span, 4 * flash, Fade(Color.white, flash));
                    }
                    Box(contact.x - 7, contact.y - 7, 14, 14, Fade(Color.white, flash));
                }
            }
            if (perfect == true && life > 0)
            {
                float r = (72 - 27 * life) * zoom;
                Arc(center, dir, r, 1.5f, 6 * life, Fade(ivory, life), true);
                for (int i = -1; i <= 1; i++)
                    Glint(center + Rotate(dir, i * .8f) * r, Fade(gold, life), i == 0 ? 30 : 19);
            }
            string label = perfect == null ? "完美格挡" : perfect.Value ? "完美弹反" : "格挡";
            FloatText(label, feet.x, feet.y - 139 - 32 * t, Fade(perfect == false ? mint : gold, 1 - t * t), perfect == false ? 21 : 26);
        }

        void DrawWave(Crescent wave)
        {
            float intensity = Mathf.Clamp01((wave.Reach - wave.Distance) / 48);
            bool clipped = false;
            var last = ScreenPoint(wave.Origin);
            int segments = wave.Expanding ? 36 : 14;
            float thickness = wave.Expanding ? 1 : .64f;
            for (int i = 0; i <= segments; i++)
            {
                var end = wave.Point((2f * i / segments - 1) * Crescent.HalfAngle);
                bool blocked = !Court.Clear(wave.Origin, end);
                var tip = ScreenPoint(end);
                if (i > 0 && !blocked && !clipped)
                {
                    float width = Mathf.Sin((i - .5f) * Mathf.PI / segments) * thickness;
                    Line(last, tip, 27 * width, Fade(wave.Expanding ? ink : teal, .7f * intensity));
                    Line(last, tip, 16 * width, Fade(wave.Expanding ? gold : mint, .98f * intensity));
                    Line(last, tip, 6 * width, Fade(ivory, intensity));
                }
                last = tip; clipped = blocked;
            }
        }
        // Show the full safe-to-wall segment from the first frame. Only the chevrons
        // and brightness animate, so the player can read the gaps before a volley.
        void ShotWarning(Enemy enemy, float progress)
        {
            bool barrage = enemy.Attack == Pattern.Barrage;
            if (barrage) Ring(ScreenPoint(enemy.Pos), zoom * 55 * (1 + progress), 4, gold);
            if (enemy.ShotPaths == null) return;
            float flash = Mathf.SmoothStep(0, 1, (progress - .65f) / .35f);
            var core = Color.Lerp(new Color(1, .33f, .19f), ivory, flash);
            var flare = Color.Lerp(gold, Color.white, flash);
            float stroke = (barrage ? 2.2f : 3.2f) + flash;
            foreach (var path in enemy.ShotPaths)
            {
                var a = ScreenPoint(path.Origin);
                var b = ScreenPoint(path.End);
                var ray = b - a;
                float length = ray.magnitude;
                if (length < 2 || Mathf.Max(a.x, b.x) < -16 || Mathf.Min(a.x, b.x) > w + 16 ||
                    Mathf.Max(a.y, b.y) < -16 || Mathf.Min(a.y, b.y) > h + 16) continue;
                var old = GUI.matrix;
                GUI.matrix = old * Matrix4x4.TRS(a, Quaternion.Euler(0, 0,
                    Mathf.Atan2(ray.y, ray.x) * Mathf.Rad2Deg), Vector3.one);
                try
                {
                    float band = (barrage ? 6 : 10) * zoom;
                    Box(0, -band * .5f, length, band, Fade(red, .13f + .13f * progress));
                    Box(0, -stroke, length, 2 * stroke, Fade(ink, .82f));
                    Box(0, -stroke * .5f, length, stroke, core);
                    Box(length - 2, -5, 2, 10, flare);
                    // Stepped arrowheads travel outwards. Use simulation windup time
                    // so pausing or slowing time keeps the cues in sync with the shot.
                    float pitch = barrage ? 138 : 106;
                    for (float x = 24 + progress * pitch; x < length - 3; x += pitch)
                    {
                        for (int j = 0; j < 3; j++)
                        {
                            float dx = x - j * 3, dy = 2 + j * 2;
                            Box(dx, dy - 2, 3, 4, flare);
                            Box(dx, -dy - 2, 3, 4, flare);
                        }
                    }
                }
                finally { GUI.matrix = old; }
            }
        }

        void Warn(Enemy e)
        {
            float t = Mathf.Clamp01(1 - e.Windup / e.Tell);
            if (e.Attack == Pattern.Bolt || e.Attack == Pattern.Fan || e.Attack == Pattern.Barrage)
            {
                ShotWarning(e, t);
                return;
            }
            var p = ScreenPoint(e.Pos);
            var dir = new Vector2(e.Dir.X, e.Dir.Y);
            if (e.Attack == Pattern.Rain)
            {
                foreach (var mark in e.Marks)
                {
                    var pt = ScreenPoint(mark);
                    float r = e.ImpactRadius * zoom;
                    Ring(pt, r * .5f, r, Fade(red, .18f));
                    Ring(pt, r, 4, red); Ring(pt, r * Mathf.Max(.04f, 1 - t), 3, gold);
                    Line(pt - Vector2.up * 9, pt + Vector2.up * 9, 3, ivory);
                    Line(pt - Vector2.right * 9, pt + Vector2.right * 9, 3, ivory);
                }
            }
            else if (e.Attack == Pattern.Sweep || e.Attack == Pattern.Heavy || e.Attack == Pattern.Nova)
            {
                float half = e.Attack == Pattern.Nova ? Mathf.PI : e.HalfAngle;
                float radius = e.SweepRadius * zoom;
                Arc(p, dir, radius * .5f, half, radius, Fade(red, .24f));
                Arc(p, dir, radius, half, 4, red);
                Arc(p, dir, radius * t, half, 4, gold);
                if (e.Attack == Pattern.Sweep || e.Attack == Pattern.Heavy)
                {
                    Line(p, p + Rotate(dir, -half) * radius, 3, red);
                    Line(p, p + Rotate(dir, half) * radius, 3, red);
                }
            }
            else
            {
                var b = ScreenPoint(e.Aim);
                var side = new Vector2(-dir.y, dir.x) * e.Width * zoom;
                Line(p, b, 2 * e.Width * zoom, Fade(red, .29f));
                Line(p, p + (b - p) * t, 2 * e.Width * zoom, Fade(red, .36f));
                Line(p + side, b + side, 3, red); Line(p - side, b - side, 3, red);
                Line(b - side, b + side, 4, gold); Line(p + (b - p) * t - side, p + (b - p) * t + side, 3, ivory);
            }
        }
        void Shrine()
        {
            var center = ScreenPoint(Court.Shrine);
            bool close = (Self.Pos - Court.Shrine).Length <= Court.Reach;
            float wave = Mathf.Sin(Time.unscaledTime * 3);
            var tone = close ? gold : mint;
            Ring(center, Court.Reach * zoom, 3, Fade(tone, .65f));
            Ring(center, 45 + wave * 6, 6, teal, .55f); Ring(center, 42 + wave * 6, 3, gold, .55f);
            Line(center, center - Vector2.up * 124, 30, Fade(mint, .27f));
            var p = center - Vector2.up * (65 + wave * 8);
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = Rotate(Vector2.up, i * Mathf.PI / 2), b = Rotate(Vector2.up, (i + 1) * Mathf.PI / 2);
                Line(p + a * 19, p + b * 19, 6, teal); Line(p + a * 18, p + b * 18, 3, gold);
            }
            Box(p.x - 6, p.y - 6, 12, 12, ivory);
            var pointer = new Vector2(Mathf.Clamp(center.x, 95, w - 95), Mathf.Clamp(center.y, 142, h - 160));
            if ((pointer - center).magnitude > 25)
            {
                var d = (center - pointer).normalized;
                Line(pointer, pointer + 32 * d, 5, gold);
                Line(pointer + 32 * d, pointer + 32 * d - Rotate(d, .61f) * 17, 5, gold);
                Line(pointer + 32 * d, pointer + 32 * d - Rotate(d, -.61f) * 17, 5, gold);
                FloatText("祭坛", pointer.x, pointer.y - 30, gold, 21);
            }
        }
        Vector2 DashTrail(Fighter f, Vector2 current)
        {
            for (int i = visuals.Count - 1; i >= 0; i--)
            {
                var hit = visuals[i];
                if (hit.Kind != "dash" || hit.Owner != f.Id) continue;
                var a = ScreenPoint(hit.From); var b = ScreenPoint(hit.To);
                var dir = (b - a).normalized; var side = new Vector2(-dir.y, dir.x);
                float t = Mathf.Clamp01((State.Tick - hit.Tick + 1) / 9f);
                float opacity = 1 - (State.Tick - hit.Tick) / 15f;
                var head = Vector2.Lerp(a, current, 1 - (1 - t) * (1 - t));
                for (int k = 0; k < 4; k++)
                {
                    GUI.color = Fade(mint, (.15f + .08f * k) * opacity);
                    SpriteAt(1, 3, Vector2.Lerp(a, head, k / 4f), HeightAt(f.Pos, 39), dir.x < 0);
                }
                GUI.color = Color.white;
                var p = a - Vector2.up * 20; var tip = head - Vector2.up * 20 + dir * 35;
                Line(p, tip, 23, Fade(mint, opacity * .52f)); Line(p, tip, 5, Fade(ivory, opacity));
                for (int k = -1; k <= 1; k += 2)
                    Line(p + side * (23 * k), tip, 3, Fade(gold, opacity));
                return head;
            }
            return current;
        }
    }
}
