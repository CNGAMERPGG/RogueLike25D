using UnityEngine;
using RogueLike25D.Moonwell;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        // Pixel masks share a silhouette. The third variant omits the unowned half of a slot.
        static readonly string[] HeartRows ={
            "..###...###..",".#+++#.#+++#.","#++oo+++++++#","#++o++++++++#",
            "#+++++++++++#","#+++++++++++#",".#+++++++++#.","..#+++++++#..",
            "...#+++++#...","....#+++#....",".....#+#.....","......#......"
        };
        readonly Texture2D[] hearts = new Texture2D[10];
        Texture2D HeartIcon(int fill, bool halfSlot, bool shield)
        {
            int index = (shield ? 5 : 0) + (halfSlot ? 3 : 0) + fill;
            if (hearts[index]) return hearts[index];
            var icon = new Texture2D(13, 12, TextureFormat.RGBA32, false);
            var pixels = new Color32[156];
            Color32 border = new Color32(17, 23, 47, 255), empty = new Color32(52, 72, 92, 255);
            Color32 light = shield ? new Color32(101, 251, 255, 255) : new Color32(255, 70, 89, 255);
            Color32 shade = shield ? new Color32(44, 144, 210, 255) : new Color32(182, 27, 65, 255);
            for (int y = 0; y < 12; y++)
                for (int x = 0; x < 13; x++)
                {
                    char ch = HeartRows[y][x];
                    if (ch == '.' || halfSlot && x > 6) continue;
                    bool on = fill == 2 || fill == 1 && x <= 6;
                    pixels[(11 - y) * 13 + x] = ch == '#' || halfSlot && x == 6 ? border : !on ? empty :
                        ch == 'o' ? new Color32(255, 245, 219, 255) : y >= 6 || x > 10 ? shade : light;
                }
            icon.SetPixels32(pixels); icon.wrapMode = TextureWrapMode.Clamp; icon.filterMode = FilterMode.Point;
            icon.Apply(false, true); return hearts[index] = icon;
        }
        void HeartRow(float x, float y, float amount, float capacity, float size, bool shield = false)
        {
            for (int i = 0; i < capacity; i++)
            {
                int fill = Mathf.Clamp(Mathf.RoundToInt((amount - i) * 2), 0, 2);
                GUI.DrawTexture(new Rect(x + i * (size + 3), y, size, size * 12 / 13), HeartIcon(fill, i + .5f == capacity, shield));
            }
        }
        void Hearts(Fighter f)
        {
            Panel(22, 19, 350, 119, f.Hp <= 1 ? red : teal);
            Text("兵刃大师", 38, 25, 125, 28, 19, gold, true);
            if (f.Shield > 0) HeartRow(167, 27, f.Shield, f.Shield, 23, true);
            if (f.Debt > 0) Text("迟伤 " + f.Debt.ToString("0.#"), 268, 25, 90, 29, 17, red);
            else if (f.Immunity > 0) Text("无敌", 277, 25, 78, 28, 16, mint);
            HeartRow(37, 56, f.Hp, f.HpMax, Mathf.Min(34, 315 / Mathf.Ceil(f.HpMax) - 3));
            Bar(37, 94, 317, 10, f.Fury / 100, gold);
            Text("防御", 37, 108, 38, 21, 15, ivory, true);
            Bar(76, 114, 102, 8, f.ArmorCharge / 100, f.ArmorCharge >= 100 ? gold : muted);
            Text("恢复", 198, 108, 38, 21, 15, ivory, true);
            Bar(238, 114, 116, 8, f.RegenCharge / 100, mint);
            if (f.DrainCharge > 0) Bar(238, 123, 116, 6, f.DrainCharge / 100, red);
        }
        Texture2D lantern;
        // One mirrored tile, with the same blue stone and gold lotus as the pond railings.
        static Texture2D Lantern()
        {
            string[] rows ={
                "............go","...........gow","....g.....gwww","....og....owww",
                "....owog.owwww","....owwwgowwww","..gggowwwggwww","..gowwogwwwgow",
                "...gowwwowwwow","....ggooowwwww","......ngggoooo","......nssggggg",
                ".....nnbbbbbbb","...nnbbshhhhhh",".nnbbhhggggggg","nbbhhsssssssss",
                "nshggggggggggg","nsbbbbbbbbbbbb",".nnbhhssssssss","..nbhsbbbbbbbb",
                "..nbhsbnnnnnnn","..nbhsbnhsssss","..nbhsbnhsbbbb","..nbhsbnhsbbbg",
                "..nbhsbnhsbbgo","..nbhsbnhsbgwb","..nbhsbnhsbbgo","..nbhsbnhsbbbg",
                "..nbhsbnhsbbbb","..nbhsbnhsssss","..nbhsbnnnnnnn","..nbhsbbbbbbbb",
                ".nshhhssssssss",".ngggggggggggg","nbbsssssssssss","nshhbbbbbbbbbb",
                ".nnbbbnnnnnnnn","...nnnnnnnnnnn"
            };
            Color32[] colors ={new Color32(13,29,47,255),new Color32(32,53,77,255),
                new Color32(60,83,101,255),new Color32(125,148,158,255),new Color32(179,106,41,255),
                new Color32(255,186,72,255),new Color32(255,251,210,255)};
            var pixels = new Color32[28 * rows.Length];
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < 28; x++)
                {
                    int key = "nbshgow".IndexOf(rows[y][Mathf.Min(x, 27 - x)]);
                    if (key < 0) continue;
                    if (x > 15 && key > 0 && key <= 3 && y > 18) key--;
                    pixels[(rows.Length - 1 - y) * 28 + x] = colors[key];
                }
            var t = new Texture2D(28, rows.Length, TextureFormat.RGBA32, false);
            t.SetPixels32(pixels); t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Point; t.Apply(false, true);
            return t;
        }
        void Pillars()
        {
            if (!lantern) lantern = Lantern();
            for (int i = Court.FirstPillar; i < Court.Walls.Length; i++)
            {
                var wall = Court.Walls[i];
                var p = ScreenPoint((wall[0] + wall[4]) * .5f);
                float r = 28 * Court.Scale * zoom;
                Ring(p, r * .7f, r, Fade(ink, .42f), .59f);
                GUI.DrawTexture(new Rect(p.x - r, p.y - 2.13f * r, 2 * r, 2.714f * r), lantern);
            }
        }
    }
}
