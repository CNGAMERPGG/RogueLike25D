using System.Collections.Generic;
using RogueLike25D.Moonwell;
using UnityEngine;
using Motion = RogueLike25D.Moonwell.Motion;

namespace RogueLike25D.GAS
{
    public sealed partial class MoonwellGame
    {
        readonly Dictionary<Skill, Texture2D> arms = new Dictionary<Skill, Texture2D>();
        readonly RenderTexture[] poses = new RenderTexture[2];

        Texture Body(int index)
        {
            if (index > 1) return sheets[index];
            var rt = poses[index];
            if (rt && rt.IsCreated()) return rt;
            var source = sheets[index];
            if (!rt) poses[index] = rt = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var mat = new Material(Resources.Load<Shader>("Moonwell/Disarm"));
            mat.SetFloat("_Running", index == 0 ? 1 : 0);
            Graphics.Blit(source, rt, mat);
            RenderTexture.active = previous;
            Destroy(mat);
            return rt;
        }
        static Color WeaponColor(Skill id)
        {
            switch (id)
            {
                case Skill.Magic: return new Color(.55f, .66f, 1);
                case Skill.Twins: return new Color(1, .34f, .42f);
                case Skill.Hammer: return new Color(1, .55f, .14f);
                case Skill.Spear: return new Color(.31f, .88f, 1);
                default: return new Color(.23f, .97f, .75f);
            }
        }
        // One pixel grid per weapon. Origin (19,16) is the grip, positive X runs to the tip.
        Texture2D Arm(Skill id)
        {
            if (arms.TryGetValue(id, out var cached)) return cached;
            const int width = 76, height = 34;
            var pixels = new Color[width * height];
            Color steel = new Color(.26f, .34f, .49f), shadow = new Color(.08f, .07f, .17f);
            Color brass = new Color(.73f, .36f, .12f), gem = WeaponColor(id);
            bool pole = id == Skill.Spear, maul = id == Skill.Hammer;
            int grip = pole || maul ? 40 : id == Skill.Greatsword ? 11 : 8;
            for (int x = -17; x <= 54; x++)
                for (int y = -15; y <= 15; y++)
                {
                    int a = Mathf.Abs(y);
                    Color c = Color.clear;
                    if (x >= (pole ? -17 : maul || id == Skill.Greatsword ? -12 : -7) && x <= grip && a <= (maul ? 2 : 1))
                        c = (x + 120) % 6 == 0 ? gold : y > 0 ? brass : shadow;
                    if (pole)
                    {
                        if (x >= 31 && x <= 39 && y < -1 && y >= -10 + Mathf.Abs(x - 36))
                            c = x % 3 == 0 ? gold : red;
                        if (x >= 36 && a <= Mathf.Min(4, Mathf.Min(x - 35, (55 - x) / 3)))
                            c = a == 0 ? gem : y > 0 ? ivory : steel;
                        if ((x == 34 || x == 37 || x == 39) && a <= 3) c = gold;
                    }
                    else if (maul)
                    {
                        if (x >= 30 && x <= 49 && a <= 13 && Mathf.Abs(2 * x - 79) + 2 * a <= 40)
                        {
                            c = a >= 12 ? ivory : a >= 10 ? brass : a == 9 || x == 33 || x == 46 ? gold : y > 0 ? steel : shadow;
                            if (Mathf.Abs(x - 40) + a <= 6) c = gold;
                            if (Mathf.Abs(x - 40) + a <= 4) c = shadow;
                            if (Mathf.Abs(x - 40) + a <= 2) c = gem;
                        }
                    }
                    else
                    {
                        int bend = id == Skill.Twins ? Mathf.Max(0, x - 29) / 4 : 0;
                        int d = y - bend;
                        int half = Mathf.Min(id == Skill.Greatsword ? 7 : id == Skill.Twins ? 4 : 3, (54 - x) / 2);
                        if (x > grip && Mathf.Abs(d) <= half)
                        {
                            c = d == half || x >= 51 ? ivory : d == -half ? gold : d > 0 ? gem : steel;
                            if (d == 0 && x < 46) c = shadow;
                            if (id == Skill.Greatsword && Mathf.Abs(x - 23) + a <= 4) c = gold;
                            if (id == Skill.Greatsword && Mathf.Abs(x - 23) + a <= 2) c = shadow;
                            if (id == Skill.Magic && x % 10 < 3 && a < 2) c = ivory;
                        }
                        if (a <= (id == Skill.Greatsword ? 11 : 7) && Mathf.Abs(x - grip - a / 3) <= 1) c = y >= 0 ? gold : brass;
                        if (Mathf.Abs(x - grip) + a < 4) c = gem;
                    }
                    pixels[(y + 16) * width + x + 19] = c;
                }
            var outlined = (Color[])pixels.Clone();
            for (int i = width; i < pixels.Length - width; i++)
                if (pixels[i].a == 0 && (pixels[i - 1].a + pixels[i + 1].a + pixels[i - width].a + pixels[i + width].a) > 0)
                    outlined[i] = shadow;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            tex.SetPixels(outlined); tex.Apply(false, true);
            return arms[id] = tex;
        }
        void Hold(Skill id, Vector2 wrist, Vector2 direction, float length, bool reverse = false)
        {
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.TRS(wrist, Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg),
                new Vector3(1, reverse ? -1 : 1, 1));
            float s = length / 54;
            GUI.matrix = GUI.matrix * Matrix4x4.Translate(new Vector3(-19 * s, -17 * s, 0));
            GUI.DrawTexture(new Rect(0, 0, 76 * s, 34 * s), Arm(id));
            GUI.matrix = matrix;
        }

        void ArmedPose(Fighter f, Vector2 feet)
        {
            var id = f.Slots[0];
            bool twin = id == Skill.Twins, spear = id == Skill.Spear, hammer = id == Skill.Hammer;
            var profile = WeaponProfile.Of(id, f.ChainStep);
            bool spin = f.Spin > 0 || f.SpinTime > 0;
            bool art = f.ArtTime > 0;
            bool attack = !spin && !art && f.BasicLength > 0 && f.Cd[3] > 0;
            bool jab = attack && profile.Move == Motion.Thrust;
            bool slam = attack && profile.Move == Motion.Slam;
            bool moving = !attack && !spin && !art && f.Moving && f.ChargeSlot < 0;
            V facing = attack || art ? f.SwingAim : moving ? f.Facing : f.Aim;
            var dir = new Vector2(facing.X, facing.Y).normalized;
            if (dir == Vector2.zero) dir = Vector2.right;
            float sign = dir.x < 0 ? -1 : 1;
            float length = spear ? 57 : hammer ? 39 : twin ? 27 : id == Skill.Magic ? 35 : 47;
            float t = attack ? f.BasicPhase : art ? 1 - f.ArtTime / (spear ? .35f : .31f) : 0;
            float hit = attack ? profile.Contact : 0;
            float strike = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(hit - .2f, hit + .16f, t));
            float settle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1, t));
            float lunge = 0, crouch = 0;
            int frame = 0;
            var angle = new Vector2(sign, .25f);
            if (moving)
            {
                frame = (int)(f.Stride / 11) % 8;
                angle = new Vector2(-sign, .46f);
            }
            else if (spin)
            {
                float turn = 1 - Mathf.Clamp01(f.SpinTime / (twin ? .33f : .49f));
                angle = Rotate(dir, turn * Mathf.PI * 2);
                sign = angle.x < 0 ? -1 : 1;
                frame = turn > .5f ? 6 : 7;
                crouch = 3;
            }
            else if (attack || art)
            {
                float drive = (1 - settle) * Mathf.Clamp01((t + .1f) / (hit + .1f));
                frame = t < hit * .66f ? 7 : t < .64f ? 6 : 0;
                if (jab || (spear && art))
                {
                    angle = dir;
                    lunge = (art ? 16 : !spear ? 13 : f.ChainStep == 1 ? 16 : 9) * drive - 4 * (1 - drive);
                    frame = t < hit * .6f ? 0 : t < .67f ? (f.ChainStep == 1 ? 6 : 7) : 0;
                    crouch = drive * (f.ChainStep == 1 ? 5 : 1);
                }
                else if (slam || hammer && art)
                {
                    float drop = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(hit - .24f, hit + .04f, t));
                    float tilt = Mathf.Lerp(-1.85f, .32f, drop);
                    angle = Rotate(dir, sign * tilt);
                    crouch = 6 * drop * (1 - settle) - 2 * (1 - drop);
                    lunge = 6 * drive;
                }
                else
                {
                    if (profile.Move == Motion.Reverse) frame = strike < .5f ? 6 : 0;
                    if (twin && f.ChainStep == 2) frame = 7;
                    if (profile.Move == Motion.Cleave) frame = strike < .4f ? 0 : 7;
                    float side = profile.Move == Motion.Reverse || profile.Move == Motion.Sweep ? -sign : sign;
                    float sweep = profile.Move == Motion.Sweep ? 1.88f : twin ? 1.05f : id == Skill.Magic ? .88f : 1.4f;
                    float bias = profile.Move == Motion.Cleave ? -.28f : 0;
                    angle = Rotate(dir, side * (sweep * (2 * strike - 1) + bias));
                    if (profile.Move == Motion.Sweep) frame = strike < .3f ? 0 : strike < .75f ? 6 : 7;
                    lunge = drive * (twin ? 5 : id == Skill.Magic ? 7 : 4);
                    crouch = (twin ? 1 : 3) * Mathf.Sin(t * Mathf.PI);
                }
                angle = Vector2.Lerp(angle, new Vector2(sign, .25f), settle).normalized;
            }
            else if (f.ChargeSlot >= 0) { frame = 7; angle = new Vector2(-sign, -.5f); crouch = 2; }

            var pose = feet + (dir * lunge + Vector2.up * crouch) * zoom;
            float size = HeightAt(f.Pos, 39);
            Vector2 hand = moving ? new Vector2(-10, -15) : frame == 6 ? new Vector2(12, -10) :
                frame == 7 ? new Vector2(8, -11) : new Vector2(8, -12);
            hand.x *= sign;
            Vector2 wrist = pose + hand * (size / 39);
            var off = spin ? -angle : attack && profile.Move == Motion.Cross ? Rotate(dir, sign * (1 - 2 * strike)) :
                attack ? Rotate(dir, (f.ChainStep % 2 == 1 ? 1 : -1) * sign * 1.26f) : new Vector2(-sign, .62f);
            var other = pose + new Vector2(-5 * sign, -14) * zoom;
            if (twin && !spin && (!attack || profile.Move != Motion.Cross)) Hold(id, other, off, length * zoom, true);
            bool behind = (angle.y < -.6f || angle.x * sign < -.15f) && !hammer;
            if (behind) Hold(id, wrist, angle, length * zoom, sign < 0);
            SpriteAt(moving ? 0 : 1, frame, pose, size, sign < 0,
                f.HitFlash > 0 ? Fade(new Color(1, .025f, .02f), Mathf.Min(.87f, f.HitFlash * 5)) : (Color?)null);
            if (!behind) Hold(id, wrist, angle, length * zoom, sign < 0);
            if (twin && (attack && profile.Move == Motion.Cross || spin)) Hold(id, other, off, length * zoom, true);
        }

        void StrikeFx(Skill weaponId, Vector2 pos, Vector2 aim, float radius, float t, int step = 0)
        {
            var profile = WeaponProfile.Of(weaponId, step);
            var color = WeaponColor(weaponId);
            float alpha = Mathf.Clamp01(1 - t * t);
            float hand = 12 * zoom;
            Vector2 perp = new Vector2(-aim.y, aim.x);
            Vector2 tip = pos + aim * radius;
            if (profile.Move == Motion.Thrust)
            {
                var start = pos + aim * (hand + t * radius * .66f);
                for (int i = -1; i <= 1; i++)
                {
                    var side = perp * i;
                    Line(start + side * 8 * zoom, tip, i == 0 ? 10 : 4, Fade(color, .88f * alpha));
                    Line(start + side * 6 * zoom, tip, 2, Fade(ivory, alpha));
                }
            }
            else if (profile.Move == Motion.Slam)
            {
                tip = pos + aim * radius * .7f;
                float r = radius * (.09f + .32f * t);
                Ring(tip, r, 10 * alpha, Fade(color, alpha), .7f);
                Ring(tip, r * .72f, 4, Fade(ivory, alpha), .7f);
                for (int j = 0; j < 8; j++)
                {
                    var ray = Rotate(aim, j * Mathf.PI / 4);
                    var a = tip + ray * r;
                    var b = a + Rotate(ray, .36f) * radius * .13f;
                    Line(a, b, 4, Fade(ink, alpha)); Line(b, b + ray * 9, 3, Fade(color, alpha));
                }
            }
            else
            {
                bool twin = profile.Move == Motion.Cross;
                for (int j = 0; j < (twin ? 2 : 1); j++)
                {
                    Vector2 axis = twin ? Rotate(aim, j == 0 ? -.55f : .55f) : aim;
                    if (profile.Move == Motion.Reverse) axis = Rotate(axis, -.19f * t);
                    float r = radius * (.9f + .1f * t);
                    float half = twin ? .72f : profile.HalfAngle;
                    var origin = twin ? pos + (aim - axis) * r * .87f : pos;
                    float weight = twin ? 9 : weaponId == Skill.Magic ? 13 : 23;
                    Arc(origin, axis, r, half, weight, Fade(color, .88f * alpha), true);
                    Arc(origin, axis, r + 3, half, weight * .38f, Fade(ivory, alpha), true);
                    if (weaponId == Skill.Greatsword)
                        Arc(origin, axis, r * .78f, half * .88f, 6, Fade(gold, alpha), true);
                    if (weaponId == Skill.Magic)
                        for (int k = -2; k < 3; k++)
                        {
                            var v = Rotate(axis, k * .33f);
                            Line(origin + v * r, origin + Rotate(v, .11f) * (r - 18), 3, Fade(ivory, alpha));
                        }
                }
            }
            for (int j = -2; j <= 2; j++)
            {
                var v = Rotate(aim, j * .83f);
                var a = tip + v * (2 + 19 * t);
                Line(a, a + v * (10 - 5 * t), 3, Fade(j % 2 == 0 ? ivory : color, alpha));
            }
        }
    }
}
