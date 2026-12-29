using System;
using System.Collections.Generic;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed class MoonwellPoses
    {
        [Serializable]
        sealed class PoseLibrary { public PoseSheet[] clips; }

        [Serializable]
        sealed class PoseSheet
        {
            public string name;
            public int rows;
            public int[] timing, boxes, anchors;
            [NonSerialized] public Texture2D texture;
            [NonSerialized] public int[] start;
            [NonSerialized] public int stride;

            public void Validate(Skill id)
            {
                int count = WeaponProfile.Count(id);
                if (timing.Length != 4 * count) throw new InvalidOperationException(name);
                start = new int[count];
                stride = 1; // Each view starts with a grounded neutral frame.
                for (int j = 0; j < count; j++)
                {
                    var timingData = WeaponProfile.Of(id, j).Timing;
                    int i = 4 * j;
                    if (timing[i] != timingData.Length || timing[i + 1] != timingData.Contact ||
                        timing[i + 2] != timingData.Drive || timing[i + 3] != timingData.Hold)
                        throw new InvalidOperationException($"Stale pose track {name}, step {j}");
                    start[j] = stride;
                    stride += timingData.Length + 1;
                }
                if (boxes.Length != 5 * stride * 6 || anchors.Length != 5 * stride * 4) throw new InvalidOperationException(name);
            }
        }

        readonly Dictionary<Skill, PoseSheet> comboSheets = new Dictionary<Skill, PoseSheet>();

        internal bool Ready => comboSheets.Count == SkillCatalog.WeaponCount;

        internal static int EnemyFrame(Enemy e, int tick) =>
            e.Windup > 0 ? (e.Windup < e.Tell * .5f ? 5 : 4) :
            e.Strike > 0 ? (e.Strike > .18f ? 6 : 7) : e.Moving ? (tick / 9 + e.Id) % 4 : 0;

        internal MoonwellPoses()
        {
            var json = Resources.Load<TextAsset>("Moonwell/ComboFrames");
            foreach (var sheet in JsonUtility.FromJson<PoseLibrary>(json.text).clips)
            {
                var id = (Skill)Enum.Parse(typeof(Skill), sheet.name.Substring("Combo".Length));
                sheet.Validate(id);
                comboSheets.Add(id, sheet);
            }
        }

        PoseSheet Sheet(Skill id)
        {
            var sheet = comboSheets[id];
            if (!sheet.texture)
            {
                sheet.texture = Resources.Load<Texture2D>("Moonwell/" + sheet.name);
                if (!sheet.texture || sheet.texture.width != 2048 || sheet.texture.height != sheet.rows)
                    throw new InvalidOperationException("Missing or downsampled combo atlas " + sheet.name);
            }
            return sheet;
        }

        internal Texture2D ComboFrame(Fighter f, Vector2 foot, float heightAtFoot, out Rect rect, out Rect uv, out Vector2 grip, out Vector2 tip)
        {
            Skill id = f.Slots[0];
            PoseSheet sheet = Sheet(id);
            int index = 0;
            V facing = f.Aim;
            if (f.InBasic)
            {
                var timing = WeaponProfile.Of(id, f.ChainStep).Timing;
                index = sheet.start[f.ChainStep] + timing.Sample(f.ElapsedTicks, f.AttackTicks);
                facing = f.SwingAim;
            }
            else if (f.ChainWindow > 0 && f.ChainStep + 1 < sheet.start.Length)
            {
                // Keep the linking pose while waiting for a late tap.
                index = sheet.start[f.ChainStep + 1];
                facing = f.SwingAim;
            }
            bool left = facing.X < 0;
            int view = 2 + Mathf.RoundToInt(Mathf.Atan2(facing.Y, Mathf.Abs(facing.X)) * (4 / Mathf.PI));
            int frame = view * sheet.stride + index;
            int i = frame * 6;
            int[] b = sheet.boxes;
            int x = b[i], y = b[i + 1], width = b[i + 2], height = b[i + 3], dx = b[i + 4], dy = b[i + 5];
            float s = heightAtFoot / 84;
            int k = frame * 4;
            float sx = left ? -s : s;
            grip = foot + new Vector2(sheet.anchors[k] * sx, sheet.anchors[k + 1] * s);
            tip = foot + new Vector2(sheet.anchors[k + 2] * sx, sheet.anchors[k + 3] * s);
            rect = new Rect(foot.x + (left ? -dx - width : dx) * s, foot.y + dy * s, width * s, height * s);
            uv = new Rect((left ? x + width : x) / 2048f, 1 - (y + height) / (float)sheet.rows,
                (left ? -width : width) / 2048f, height / (float)sheet.rows);
            return sheet.texture;
        }

    }

    internal sealed partial class MoonwellView
    {
        internal Texture2D ComboFrame(Fighter f, Vector2 foot, out Rect rect, out Rect uv, out Vector2 grip, out Vector2 tip) =>
            animationLibrary.ComboFrame(f, foot, HeightAt(f.Pos, 39), out rect, out uv, out grip, out tip);

        void DrawCombo(Fighter f, Vector2 foot)
        {
            var texture = ComboFrame(f, foot, out var rect, out var uv, out var grip, out var tip);
            var old = GUI.color;
            if (f.HitFlash > 0)
                GUI.color = old * Color.Lerp(Color.white, new Color(3.5f, .08f, .08f), Mathf.Clamp01(f.HitFlash * 6));
            GUI.DrawTextureWithTexCoords(rect, texture, uv);
            GUI.color = old;
            Imbue(f, grip, tip);
        }
    }
}
