using System;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        internal bool journey = true, preBattle, choosingWeapon;
        internal int starterStyle;
        int windowWidth = 1280, windowHeight = 720;
        static readonly int[] Assault = { 10, 10, 3, 2, 1, 0, 4, 0, 0 };
        static readonly int[] Steady = { 6, 3, 6, 8, 4, 0, 3, 0, 0 };
        static readonly Skill[] StarterPoses = { Skill.Magic, Skill.Twins, Skill.Greatsword, Skill.Hammer, Skill.Spear };
        static readonly string[] Handling = { "攻守均衡", "贴身快攻", "大幅横扫", "近身重击", "远距突刺" };

        internal int FreePoints
        {
            get
            {
                int remaining = Blades.Budget;
                foreach (int point in points) remaining -= point;
                return remaining;
            }
        }

        internal void ApplyPreset(int index)
        {
            if (index == 3) Array.Clear(points, 0, points.Length);
            else points = (int[])(index == 0 ? Blades.Balanced : index == 1 ? Assault : Steady).Clone();
        }

        internal void AdvanceSetup()
        {
            if (FreePoints != 0) return;
            if (!choosingWeapon) choosingWeapon = true;
            else menu.StartTrial();
            buttons.Clear();
        }

        // One preference for the menu, gamepad and F11. Never resize the editor,
        // a batch player or a player launched with explicit display overrides at startup.
        const string FullscreenKey = "Moonwell.Display.Fullscreen";
        const string WindowWidthKey = "Moonwell.Display.Width";
        const string WindowHeightKey = "Moonwell.Display.Height";

        internal static Vector2Int DisplaySize(bool full, int width, int height, int desktopW, int desktopH)
        {
            if (full) return new Vector2Int(desktopW, desktopH);
            // Leave space for borders, taskbar and the title bar on smaller screens.
            float fit = Mathf.Min(1f, Mathf.Min(desktopW * .94f / width, desktopH * .88f / height));
            return new Vector2Int(Mathf.RoundToInt(width * fit), Mathf.RoundToInt(height * fit));
        }

        internal void RestoreDisplay()
        {
            if (Application.isEditor || Application.isBatchMode) return;
            windowWidth = Mathf.Clamp(PlayerPrefs.GetInt(WindowWidthKey, windowWidth), 640, 16384);
            windowHeight = Mathf.Clamp(PlayerPrefs.GetInt(WindowHeightKey, windowHeight), 360, 16384);
            foreach (string arg in Environment.GetCommandLineArgs())
                if (arg == "-screen-fullscreen" || arg == "-screen-width" || arg == "-screen-height" ||
                    arg == "-window-mode" || arg == "-popupwindow") return;
            ApplyDisplay(PlayerPrefs.GetInt(FullscreenKey, 1) != 0);
        }

        void ApplyDisplay(bool full)
        {
            var desktop = Screen.currentResolution;
            if (desktop.width <= 0 || desktop.height <= 0) return;
            var size = DisplaySize(full, windowWidth, windowHeight, desktop.width, desktop.height);
            var mode = full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (Screen.fullScreenMode != mode || Screen.width != size.x || Screen.height != size.y)
                Screen.SetResolution(size.x, size.y, mode);
        }

        internal void ToggleDisplay()
        {
            if (Application.isEditor || Application.isBatchMode) return;
            CancelWeaveDrag();
            buttons.Clear();
            ResetPadMenu();
            bool full = !Screen.fullScreen;
            if (full && Screen.width > 0 && Screen.height > 0)
            {
                windowWidth = Screen.width;
                windowHeight = Screen.height;
                PlayerPrefs.SetInt(WindowWidthKey, windowWidth);
                PlayerPrefs.SetInt(WindowHeightKey, windowHeight);
            }
            ApplyDisplay(full);
            PlayerPrefs.SetInt(FullscreenKey, full ? 1 : 0);
            PlayerPrefs.Save();
        }

        void DisplayButton(float x, float y)
        {
            if (Application.isEditor) return;
            bool full = Screen.fullScreen;
            Button("", x, y, 196, 44, ToggleDisplay);
            for (int i = 0; i < 4; i++)
            {
                bool left = (i & 1) == 0, top = i < 2;
                float xx = x + (left ? 13 : 28), yy = y + (top ? 11 : 26);
                Box(xx, yy + (top != full ? 0 : 5), 8, 3, mint);
                Box(xx + (left != full ? 0 : 5), yy, 3, 8, mint);
            }
            Text((full ? "切到窗口" : "切到全屏") + (padMode ? "    A" : "    F11"),
                x + 43, y, 147, 44, 18, ivory);
        }

        void JourneySetup()
        {
            if (!layoutOnly) GUI.DrawTexture(new Rect(0, 0, w, h), room, ScaleMode.ScaleAndCrop);
            Box(0, 0, w, h, Fade(ink, .74f));
            float x = (w - 1110) * .5f, y = (h - 690) * .5f;
            Text("月 泉 神 殿", x, y, 300, 56, 34, ivory, true);
            int step = choosingWeapon ? 1 : 0;
            for (int i = 0; i < 3; i++)
            {
                float xx = x + 301 + i * 176;
                Text(i == 0 ? "01   属性加点" : i == 1 ? "02   选择武器" : "03   武技编织",
                    xx, y, 170, 54, 20, step == i ? mint : step > i ? ivory : muted);
                Box(xx, y + 54, 170, 3, i <= step ? mint : teal);
            }
            DisplayButton(x + 914, y + 5);
            if (choosingWeapon) StarterWeapons(x, y);
            else AllocatePoints(x, y);
        }

        void AllocatePoints(float x, float y)
        {
            int free = FreePoints;
            Panel(x, y + 89, 702, 584, teal);
            Text("分配属性", x + 32, y + 108, 268, 58, 28, ivory, true);
            Text("剩余   " + free + " / " + Blades.Budget, x + 457, y + 111, 208, 50, 24, free == 0 ? mint : gold);
            Box(x + 32, y + 174, 636, 2, teal);
            for (int i = 0; i < 7; i++)
            {
                int stat = i;
                float top = y + 195 + 58 * i;
                Text(Blades.Stats[i], x + 33, top, 126, 43, 20, ivory, true);
                Text(Blades.Value(i, points[i]).ToString("0.##") + StatSuffix(i), x + 150, top, 118, 43, 19, mint);
                Button("−", x + 282, top, 43, 43, points[i] == 0 ? null : (Action)(() => points[stat]--), false, 24);
                for (int n = 0; n < 10; n++)
                    Box(x + 342 + 19 * n, top + 11, 15, 21, points[i] > n ? mint : teal);
                Text(points[i].ToString(), x + 539, top, 54, 43, 22, ivory);
                Button("+", x + 617, top, 43, 43, free == 0 || points[i] >= 10 ? null : (Action)(() => points[stat]++), false, 24);
            }
            Button("均衡", x + 32, y + 604, 144, 46, () => ApplyPreset(0));
            Button("强攻", x + 195, y + 604, 144, 46, () => ApplyPreset(1));
            Button("坚守", x + 358, y + 604, 144, 46, () => ApplyPreset(2));
            Button("清空", x + 521, y + 604, 144, 46, () => ApplyPreset(3));
            float card = x + 726;
            Panel(card, y + 89, 384, 584, teal);
            Text("兵 刃 大 师", card + 16, y + 114, 352, 50, 27, gold);
            Box(card + 39, y + 366, 306, 3, teal);
            if (!layoutOnly) SpriteAt(0, 3, new Vector2(card + 192, y + 366), 186);
            Text("生命   " + Blades.Value(3, points[3]).ToString("0.#") + " 颗心", card + 20, y + 391, 344, 44, 23, ivory);
            Text(padMode ? (free > 0 ? "方向键选择    A 调整加点" : "Menu 选择武器") :
                free > 0 ? "每项最多 10 点，也可选择预设" : "加点完成，选择武器或自由试招", card + 12, y + 434, 360, 42, 18, muted);
            Button(padMode ? "原版试招" : "原版试招    T", card + 26, y + 490, 155, 62, openDojo, false, 20);
            Button("3D 演武场", card + 189, y + 490, 169, 62,
                () => UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("MoonwellDojo3D"), true, 20);
            Box(card + 26, y + 490, 5, 62, gold);
            Button(free > 0 ? "还需分配 " + free + " 点" : "选择武器    →", card + 26, y + 576, 332, 70,
                free > 0 ? null : (Action)AdvanceSetup, free == 0, 23);
        }

        void StarterWeapons(float x, float y)
        {
            Text("选择起始武器", x, y + 83, 565, 58, 29, ivory, true);
            Text(padMode ? "左右选择    A 进入编织" : "数字键 1 至 5 切换武器", x + 754, y + 89, 356, 45, 18, muted);
            for (int i = 0; i < StarterPoses.Length; i++)
            {
                int style = i;
                var item = ForgeCatalog.Starter(i);
                var area = new Rect(x + i * 224, y + 157, 214, 290);
                bool picked = i == starterStyle;
                var edge = picked ? mint : area.Contains(pointer) ? gold : teal;
                Panel(area.x, area.y, area.width, area.height, edge);
                if (picked) Box(area.x + 2, area.y + 2, 210, 286, Fade(mint, .07f));
                Text("0" + (i + 1), area.x + 13, area.y + 9, 49, 30, 18, picked ? mint : muted, true);
                var origin = new Vector2(area.center.x - 42, area.y + 145);
                Vector2 direction = new Vector2(.88f, -.8f);
                if (!layoutOnly && i == 1) Hold(StarterPoses[i], origin + new Vector2(14, 18), direction, 109, true);
                if (!layoutOnly) Hold(StarterPoses[i], origin, direction, i == 1 ? 109 : 124);
                Text(item.Name, area.x, area.y + 177, area.width, 50, 26, ivory);
                Text(Handling[i] + "  ·  " + WeaveTraits.Get(3, WeaveLoom.WeaponTrait(i)).Name, area.x, area.y + 229, area.width, 35, 19, picked ? mint : muted);
                buttons.Add((area, () => { starterStyle = style; if (padMode) AdvanceSetup(); }));
            }
            var current = ForgeCatalog.Starter(starterStyle);
            Panel(x, y + 464, 1110, 118, teal);
            Text(current.Text, x + 26, y + 476, 664, 47, 21, ivory, true);
            var gift = WeaveTraits.Get(3, WeaveLoom.WeaponTrait(starterStyle));
            Text(gift.Name + "   " + gift.Text, x + 26, y + 518, 654, 56, 18, muted, true);
            Text("单击威力   " + current.Power.ToString("0%") + " 攻击力", x + 700, y + 479, 380, 41, 21, mint);
            Text("基础攻速   " + current.Rate.ToString("0.##") + " 击 / 秒", x + 700, y + 526, 380, 41, 20, ivory);
            Button(padMode ? "返回加点    B" : "返回加点    Esc", x, y + 607, 211, 64, menu.CancelSetup);
            Button("进入编织    →", x + 785, y + 607, 325, 64, AdvanceSetup, true, 23);
        }
    }
}
