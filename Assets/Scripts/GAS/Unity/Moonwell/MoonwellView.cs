using System;
using System.Collections.Generic;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal interface IMoonwellMenu
    {
        void CancelSetup();
        void StartTrial();
        void ResetBuild();
        void Pick(int index, int slot = -1);
        void Skip();
        bool PurchaseTrait(int bar, int id);
    }

    // Render a detached frame. Buttons dispatch intentions through the menu, never to the authority.
    internal sealed partial class MoonwellView : IDisposable
    {
        readonly IMoonwellMenu menu;
        readonly MoonwellImpact impact;
        readonly MoonwellPoses animationLibrary = new MoonwellPoses();
        readonly IReadOnlyList<Cue> visuals;
        readonly Font font;
        readonly Texture2D room;
        readonly Texture2D[] sheets;
        internal readonly List<(Rect area, Action click)> buttons = new List<(Rect, Action)>();
        internal Vector2 pointer;
        internal int[] points = (int[])Blades.Balanced.Clone();
        internal Skill weapon = Skill.Greatsword, active = Skill.Waves, passive = Skill.Bleed;
        internal bool waitingForFirstMove, paused, wide, remote;
        internal int replacing = -1;
        Snapshot State;
        Fighter Self;
        int Local => Self.Id;
        Phase Mode => State == null ? Phase.Setup : State.Phase;
        bool InRoom => Mode == Phase.Battle || Mode == Phase.Cleared;
        internal bool Ready => animationLibrary.Ready && room && Array.TrueForAll(sheets, t => t);

        internal MoonwellView(IMoonwellMenu menu, MoonwellImpact impact, IReadOnlyList<Cue> visuals)
        {
            this.menu = menu;
            this.impact = impact;
            this.visuals = visuals;
            font = InkUI.Font();
            room = Resources.Load<Texture2D>("Moonwell/room");
            sheets = Array.ConvertAll(new[] { "run", "slash", "spin", "melee", "ranged" },
                name => Resources.Load<Texture2D>("Moonwell/" + name));
            Resize();
        }

        internal void SetFrame(Snapshot state, Fighter self)
        {
            State = state;
            Self = self;
        }

        public void Dispose()
        {
            if (font) UnityEngine.Object.Destroy(font);
            DisposeEffects();
            DisposeStatus();
        }

        internal bool Click(Vector2 position, Action beforeClick)
        {
            for (int i = buttons.Count - 1; i >= 0; i--)
            {
                if (!buttons[i].area.Contains(position)) continue;
                var action = buttons[i].click;
                buttons.Clear();
                beforeClick();
                action();
                return true;
            }
            return false;
        }

        internal void DrawView()
        {
            var matrix = GUI.matrix; var color = GUI.color;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1)); GUI.color = Color.white;
            buttons.Clear();
            if (shopOpen) DrawTraitShop();
            else if (Mode == Phase.Setup)
            {
                if (journey && forgeMode) JourneySetup();
                else Setup();
            }
            else
            {
                var stable = GUI.matrix;
                if (!paused && Mode == Phase.Battle) GUI.matrix = stable * Matrix4x4.Translate(impact.Offset());
                World();
                GUI.matrix = stable;
                if (InRoom)
                {
                    if (rulesOpen) WeaveBoard();
                    else { Hud(); if (paused) PauseScreen(); }
                }
                else if (Mode == Phase.Reward) Rewards();
                else End();
            }
            GUI.color = color; GUI.matrix = matrix;
        }
    }
}
