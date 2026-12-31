using System;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    public sealed partial class MoonDojo
    {
        int health;
        float grace, downTime, noticeTime;
        string notice;
        Action<string> duelSound;

        internal bool Fighting => targets.Fighting;
        internal int Health => health;
#if DEBUG || UNITY_EDITOR || MOONWELL_DOJO_STANDALONE
        internal SentinelBrain Opponent => targets.Foe(0);
        internal SentinelBrain OpponentAt(int index) => targets.Foe(index);
#endif

        void SwitchMode()
        {
            panel.CancelDrag();
            targets.ToggleMode();
            panel.Fighting = targets.Fighting;
            ResetCourt();
            waitForRelease = true;
        }

        void ResetDuel()
        {
            duelSound = Sound;
            health = SentinelRules.HeroMax;
            downTime = grace = noticeTime = 0;
            actor.SetHurt(0);
        }

        string DuelHint()
        {
            if (downTime > 0) return "倒下 · " + downTime.ToString("0.0") + " 秒复起";
            return noticeTime > 0 ? notice : targets.Hint();
        }

        void Notify(string message)
        {
            notice = message;
            noticeTime = .76f;
        }

        bool RecoverPlayer(float dt)
        {
            noticeTime -= dt;
            grace = Mathf.Max(0, grace-dt);
            actor.SetHurt(Mathf.Clamp01((grace-.21f)*6)*.85f);
            if (downTime <= 0) return false;

            downTime -= dt;
            if (downTime <= 0)
            {
                ResetCourt();
                waitForRelease = true;
                return true;
            }
            clock = Mathf.Min(clock+dt,move.duration*.42f);
            actor.Sample(move,clock,Mathf.Clamp01(clock/.08f));
            actor.Body.position = Vector3.MoveTowards(Position,ground,dt*12);
            targets.PoseFoes(fx);
            return true;
        }

        // Both the F practice timer and a real collision use this guard window.
        // A simulation never costs HP and cannot stun a live opponent.
        void TestGuard(bool holdingGuard, int attacker = -1)
        {
            bool real = attacker >= 0;
            if(panel.Mage && AstralDefend(real)) return;
            bool blocked = move.id=="guard" && clock>=.045f && (clock<=.43f || holdingGuard);
            bool perfect = blocked && clock<=.205f;
            if (blocked)
            {
                bonus=(actionRank==6?40:5+5*actionRank)*.01f;
                bonusLife=2.5f;
                if(perfect) Begin(actor["perfect"],.045f);
                else guardImpact=true;
                clock=move.contact;
                label=perfect?"完美格挡":"格挡成功";
                fx.Hit(perfect?"perfect":"guard",actionRank,origin,Position,facing);
                Sound(perfect?"parry":"guard");pause=perfect?.065f:.035f;
                if (real) Notify(perfect ? "完美格挡 · 破势" : "格挡 · 无伤");
                for (int i=0;i<Count;i++)
                {
                    if (targets.Fighting ? i!=attacker : (targets.Position(i)-ground).sqrMagnitude>=6.25f)
                        continue;
                    targets.Deflect(i,facing,.21f*Stagger[actionRank-1],perfect);
                    fx.Impact(targets.Position(i)+Vector3.up,perfect);
                }
                return;
            }

            if (!panel.Mage && move.Evading(move.MobileAttack ? fade : clock))
            {
                if (real) Notify("闪避 · 无伤");
                return;
            }

            if (real)
            {
                var skill = targets.Foe(attacker).Skill;
                int damage = SentinelRules.Power(skill);
                health = Mathf.Max(0,health-damage);
                Notify(SentinelRules.Name(skill)+"  −"+damage);
                grace = .36f;
                actor.SetHurt(.85f);
                fx.Impact(Position+Vector3.up,skill==SentinelSkill.Slam);
                pause = .043f;
                if (health==0) downTime = 1.8f;
            }
            if (armor>0 && health>0)
            {
                armor--;
                label="强韧 · 抵抗僵直";
                fx.ModMark("poise",ground,1);
                Sound("guard");
                return;
            }
            if(panel.Mage) BeginAstralHurt();
            else Begin(actor["miss"],.045f);
            label="受击僵直";Sound("hurt");
            ClearInputs();
        }
    }
}
