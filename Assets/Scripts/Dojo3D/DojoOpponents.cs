using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoTargets
    {
        readonly Transform arena;
        readonly SentinelBrain[] foes = new SentinelBrain[SentinelRules.MaxFoes];
        readonly DojoSentinel[] rigs = new DojoSentinel[SentinelRules.MaxFoes];
        int dummyCount = 3, foeCount = 1, turn;
        internal bool Fighting { get; private set; }
        internal SentinelBrain Foe(int i) => foes[i];
        internal bool CanHit(int i) => (uint)i < Count && (!Fighting || foes[i].Targetable);

        internal void ToggleMode()
        {
            for (int i = 0; i < Count; i++) ShowTarget(i, false);
            Count = 0;
            Fighting = !Fighting;
            SetCount(Fighting ? foeCount : dummyCount);
        }

        void ShowTarget(int i, bool visible)
        {
            posts[i].model.gameObject.SetActive(visible && !Fighting);
            if (!Fighting) return;
            if (rigs[i] == null)
            {
                foes[i] = new SentinelBrain();
                rigs[i] = new DojoSentinel(root.transform);
            }
            rigs[i].Body.gameObject.SetActive(visible);
        }

        float Motion(int i, float dt)
        {
            if (!CanHit(i)) return dt;
            var state = posts[i].status;
            return state.locked > 0 ? 0 : state.chill > 0 ? dt * .45f : dt;
        }

        Vector3 Separation(int i)
        {
            Vector3 push = Vector3.zero;
            for (int j = 0; j < Count; j++)
            {
                if (i == j || !CanHit(j)) continue;
                Vector3 away = Position(i) - Position(j);
                float gap = away.magnitude;
                if (gap < 1.85f)
                    push += (gap < .01f ? (i > j ? Vector3.right : Vector3.left) : away/gap) * (1.85f-gap)*3;
            }
            return push;
        }

        // A locked or staggered opponent yields its turn. Keep the locked
        // footprint of any attack that has already started, even on a miss.
        internal int AdvanceFoes(float dt, Vector3 hero, System.Action<string> sound)
        {
            int active = -1, impact = -1;
            for (int i = 0; i < Count; i++)
                if (foes[i].Attacking) active = i;
            int firstTurn = turn;
            for (int k = 0; k < Count; k++)
            {
                int i = (firstTurn+k)%Count;
                var b = foes[i];
                var p = posts[i];
                float motion = Motion(i, dt);
                var previous = b.Phase;
                var start = b.Position;
                if (p.goal.sqrMagnitude > .00001f && b.Targetable && motion > 0)
                {
                    // Impulses interrupt a tell if they physically remove the
                    // enemy from its mark. Don't let a lunge snap it back.
                    if (b.Attacking && p.goal.sqrMagnitude > .09f)
                        b.Disrupt();
                    if (!b.Attacking)
                    {
                        Vector3 step = p.goal * (1 - Exp(-17*motion));
                        b.Position += step;
                        p.goal -= step;
                    }
                }
                if (Boundary != null && b.Position != start)
                    b.Position = Boundary.Move(start,b.Position,FossilRim.BodyRadius);
                start = b.Position;
                bool hit = b.Tick(motion, hero, active < 0, p.height > 0 || p.velocity > 0, Separation(i), Boundary);
                if (Boundary != null) b.Position = Boundary.Move(start,b.Position,FossilRim.BodyRadius);
                else if (arena) b.Position = MoonCourt.ClampToFloor(arena, b.Position, .35f);
                if (hit && Clear(b.Origin,hero)) impact = i;
                if (b.Phase == SentinelPhase.Down && b.Progress >= 1)
                {
                    Restore(i, true);
                    continue;
                }
                if (b.Phase == previous) continue;
                if (b.Phase == SentinelPhase.Windup)
                {
                    active = i;
                    turn = (i+1)%Count;
                    sound("warn");
                }
                else if (b.Phase == SentinelPhase.Strike)
                    sound(b.Skill == SentinelSkill.Sweep ? "slash" : b.Skill == SentinelSkill.Thrust ? "stab" : "spin");
            }
            return impact;
        }

        internal void PoseFoes(DojoFX fx)
        {
            for (int i = 0; i < Count; i++) PoseFoe(i, fx);
        }

        void PoseFoe(int i, DojoFX fx)
        {
            var b = foes[i];
            var rig = rigs[i];
            var p = posts[i];
            Vector3 pos = b.Position + Vector3.up*p.height;
            rig.Body.SetPositionAndRotation(pos, Quaternion.LookRotation(b.Facing));
            float cold = !b.Targetable ? 0 : p.status.locked > 0 ? 1 : p.status.chill > 0 ? .55f : 0;
            rig.Pose(b.Phase, b.Skill, b.Progress, b.AnimationTime, Clamp01(1-p.age*8), cold);
            fx?.Enemy(b.Phase, b.Skill, b.Origin, b.Facing, pos, rig.Tip, b.Progress);
        }

        internal string Hint()
        {
            for (int i = 0; i < Count; i++)
                if (foes[i].Attacking) return posts[i].status.locked > 0 ? "月卫 · 定身" :
                    "月卫 · " + SentinelRules.Name(foes[i].Skill);
            for (int i = 0; i < Count; i++)
            {
                if (foes[i].Vulnerable && foes[i].Targetable) return "破势 · 伤害 +35%";
                if (!foes[i].Targetable && Count == 1) return "击破 · 月卫即将复起";
            }
            return "月卫 · 金条满时破势";
        }

        void DrawBars(int i, Camera cam, float scale)
        {
            var b = foes[i];
            var uv = cam.WorldToViewportPoint(Position(i) + Vector3.up*(2.85f + posts[i].height));
            if (uv.z <= 0) return;
            float x = Round(uv.x*Screen.width - 34*scale);
            float y = Round((1-uv.y)*Screen.height);
            GUI.color = new Color32(5,12,25,240);
            GUI.DrawTexture(new Rect(x-2,y-2,68*scale+4,8*scale+4),Texture2D.whiteTexture);
            GUI.color = new Color32(236,82,66,255);
            GUI.DrawTexture(new Rect(x,y,Ceil(68*scale*b.HP/SentinelRules.Health),4*scale),Texture2D.whiteTexture);
            GUI.color = b.Vulnerable ? new Color32(104,240,239,255) : new Color32(255,195,73,255);
            float amount = b.Vulnerable ? 1 : b.Strain/100;
            GUI.DrawTexture(new Rect(x,y+5*scale,Ceil(68*scale*amount),3*scale),Texture2D.whiteTexture);
        }
    }
}
