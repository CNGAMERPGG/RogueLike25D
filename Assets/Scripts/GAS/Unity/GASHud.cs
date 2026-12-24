using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class GASHud:MonoBehaviour
    {
        public static bool ShowDebug;private AbilitySystemComponent actor;private WarriorCombatController combat;private PlayerProgression progression;
        private GUIStyle title,text,small;private Font font;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void ResetDebug(){ShowDebug=false;}
        public static bool PointerOverHud()
        {
            if(PlayerProgression.ChoiceOpen)return true;if(Mouse.current==null)return false;var p=Mouse.current.position.ReadValue();
            return p.y<160||(p.x<315&&p.y<300)||(p.x<345&&p.y>Screen.height-220)||(p.x>Screen.width-330&&p.y>Screen.height-120)||(ShowDebug&&p.x>Screen.width-375);
        }
        private void Styles()
        {
            if(title!=null)return;font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","Arial"},18);
            title=new GUIStyle(GUI.skin.label){font=font,fontSize=18,fontStyle=FontStyle.Bold};text=new GUIStyle(GUI.skin.label){font=font,fontSize=14};small=new GUIStyle(GUI.skin.label){font=font,fontSize=12,wordWrap=true};
        }
        private void OnGUI()
        {
            if(PlayerProgression.ChoiceOpen)return;
            if(!actor)actor=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);if(!actor||actor.Model==null)return;
            if(!combat)combat=actor.GetComponent<WarriorCombatController>();if(!progression)progression=actor.GetComponent<PlayerProgression>();if(!combat||!progression||progression.State==null)return;
            Styles();GUI.skin.font=font;var a=actor.Model.Attributes;
            Panel(new Rect(16,16,310,198));GUI.Label(new Rect(30,24,290,30),"煤球战士  Lv."+progression.State.Level,title);
            Bar(new Rect(30,59,282,22),a.Get("Health"),a.Get("MaxHealth"),new Color(0.8f,0.23f,0.22f),"生命");
            GUI.Label(new Rect(30,84,282,22),"护盾 "+a.Get("Shield").ToString("0")+"  ·  吸血 "+(a.Get("Lifesteal")*100).ToString("0")+"%",small);
            Bar(new Rect(30,110,282,17),progression.State.Experience,progression.State.ExperienceNeeded,new Color(0.25f,0.8f,0.5f),progression.State.ExperienceNeeded==0?"满级":"XP");
            GUI.Label(new Rect(30,135,282,26),"1 / 2 / 3 切换  ·  左键普通 / 右键特殊",small);
            GUI.Label(new Rect(30,164,282,36),Buffs(),small);
            var waves=FindAnyObjectByType<EnemyWaveDirector>();
            if(waves&&!ShowDebug){Panel(new Rect(Screen.width-296,16,280,85));int sec=Mathf.FloorToInt(waves.Elapsed);GUI.Label(new Rect(Screen.width-282,24,260,25),"生存 "+(sec/60).ToString("00")+":"+(sec%60).ToString("00")+"  难度 "+waves.Difficulty.Tier,title);GUI.Label(new Rect(Screen.width-282,57,260,24),"敌人 "+waves.AliveCount+" / "+waves.maximumAlive+" · 波次 "+waves.WavesSpawned,text);}
            Slots();
            string[] names={"踏风斩","弧光斩","疾风突袭"};float left=(Screen.width-3*174-174)*0.5f;
            for(int i=0;i<3;i++)
            {
                var rect=new Rect(left+i*174,Screen.height-104,166,86);Panel(rect);
                if(combat.SelectedSkill==i+1)Fill(new Rect(rect.x,rect.y,rect.width,3),new Color(1,0.78f,0.32f));
                var l=(WarriorAction)(i*2);var r=(WarriorAction)(i*2+1);
                string label=(i+1)+"  "+names[i]+"\n左 "+Ready(combat.Remaining(l))+"  右 "+Ready(combat.Remaining(r));
                if(GUI.Button(new Rect(rect.x+5,rect.y+6,156,74),label,new GUIStyle(GUI.skin.button){font=font,fontSize=13}))combat.SelectSkill(i+1);
            }
            var ult=new Rect(left+3*174,Screen.height-104,166,86);Panel(ult);GUI.enabled=!actor.Model.Tags.Has("State.Dead")&&combat.Remaining(WarriorAction.Ultimate)<=0;
            if(GUI.Button(new Rect(ult.x+5,ult.y+6,156,74),"R 环月终斩\n"+Ready(combat.Remaining(WarriorAction.Ultimate)),new GUIStyle(GUI.skin.button){font=font,fontSize=13}))combat.TryUltimate();GUI.enabled=true;
            GUI.Label(new Rect(left,Screen.height-134,700,25),"当前技能 "+combat.SelectedSkill+"  ·  三斩旋风 "+combat.BladeCombo+"/3  ·  T 测试复活  F1 属性",small);
            if(combat.IsCharging){Bar(new Rect(Screen.width/2f-210,Screen.height-177,420,20),combat.ChargeFraction,1,new Color(1,0.7f,0.22f),"蓄力");GUI.Label(new Rect(Screen.width/2f-210,Screen.height-202,420,24),combat.ChargeFraction>=0.999f?"已蓄满 · 松开右键释放强化斩":"长按右键蓄力，松开释放",text);}
            foreach(var enemy in AbilitySystemComponent.Actors)
            {
                if(!enemy||enemy.isPlayer||enemy.Model==null||enemy.Model.Tags.Has("State.Dead")||!Camera.main)continue;var paper=enemy.GetComponent<EnemyPaperAnimator>();var p=Camera.main.WorldToScreenPoint(paper?paper.OverheadPoint:enemy.transform.position+Vector3.up*1.4f);if(p.z<=0||p.x<0||p.x>Screen.width||p.y<0||p.y>Screen.height)continue;
                float y=Screen.height-p.y;Bar(new Rect(p.x-33,y,66,7),enemy.Model.Attributes.Get("Health"),enemy.Model.Attributes.Get("MaxHealth"),new Color(0.8f,0.3f,0.2f),null);
                if(enemy.GetComponent<EnemyRangedCombat>()&&!enemy.Model.Tags.Has("Debuff.Bleeding"))GUI.Label(new Rect(p.x-30,y-23,90,22),"远程",small);
                if(enemy.Model.Tags.Has("Debuff.Bleeding"))GUI.Label(new Rect(p.x-30,y-23,90,22),"流血",small);
                if(enemy.Model.Tags.Has("State.Airborne"))GUI.Label(new Rect(p.x-30,y+10,90,22),"击飞",small);
            }
            if(actor.Model.Tags.Has("State.Dead")){Panel(new Rect(Screen.width/2f-180,Screen.height/2f-45,360,90));GUI.Label(new Rect(Screen.width/2f-160,Screen.height/2f-26,320,70),"煤球已倒下\n按 T 测试恢复，保留本局强化",title);}
            if(ShowDebug)DebugPanel();
        }
        private string Buffs()
        {
            var s=new StringBuilder();foreach(var effect in actor.Model.ActiveEffects)foreach(var tag in effect.GrantedTags)
            {if(tag=="Buff.Warrior.Rage")s.Append("血怒 ").Append(effect.Remaining(actor.Model.Time).ToString("0.0")).Append("s  ");if(tag=="Buff.Warrior.Invulnerability")s.Append("无敌 ").Append(effect.Remaining(actor.Model.Time).ToString("0.0")).Append("s  ");if(tag=="Buff.Warrior.Ultimate")s.Append("战意 ").Append(effect.Remaining(actor.Model.Time).ToString("0.0")).Append("s");}
            return s.ToString();
        }
        private void Slots()
        {
            Panel(new Rect(16,Screen.height-290,278,174));
            GUI.Label(new Rect(28,Screen.height-284,255,25),"基础 "+progression.Book.BasicSlots+"/5 · 技能 "+progression.Book.SkillSlots+"/5",text);
            var basic=new StringBuilder("基础属性\n");var skill=new StringBuilder("技能强化\n");
            foreach(var id in WarriorCards.All)if(progression.Book.Rank(id)>0)(WarriorCards.IsBasic(id)?basic:skill).Append(WarriorCards.Name(id)).Append(" ").Append(progression.Book.Rank(id)).Append("/5  ");
            GUI.Label(new Rect(28,Screen.height-256,250,60),basic.ToString(),small);GUI.Label(new Rect(28,Screen.height-194,250,74),skill.ToString(),small);
        }
        private void DebugPanel()
        {
            Panel(new Rect(Screen.width-362,112,346,Screen.height-240));
            float x=Screen.width-348;
            if(GUI.Button(new Rect(x,123,94,28),"XP +100"))progression.AddExperience(100);
            if(GUI.Button(new Rect(x+100,123,108,28),"XP +1000"))progression.AddExperience(1000);
            if(GUI.Button(new Rect(x+214,123,102,28),"技能就绪"))foreach(WarriorAction action in System.Enum.GetValues(typeof(WarriorAction)))actor.Model.SetCooldownRemaining(WarriorRules.Id(action),0);
            var s=new StringBuilder();foreach(var name in new[]{"MoveSpeed","HealthRegen","MaxHealth","Armor","Attack","Lifesteal","CritChance","CritDamage","CooldownReduction","AttackSpeed"})s.Append(name).Append(": ").Append(actor.Model.Attributes.Get(name).ToString("0.##")).Append('\n');
            s.Append("\n左 / 右冷却独立\n切换不清除强化、流血或无敌\n全槽位满级后不再出现无效卡牌");
            GUI.Label(new Rect(x,166,316,Screen.height-320),s.ToString(),small);
        }
        private static string Ready(double seconds)=>seconds<=0?"就绪":seconds.ToString("0.0")+"s";
        private void Bar(Rect rect,float value,float max,Color color,string caption){Fill(rect,new Color(0.035f,0.05f,0.06f));Fill(new Rect(rect.x+1,rect.y+1,(rect.width-2)*(max<=0?1:Mathf.Clamp01(value/Mathf.Max(1,max))),rect.height-2),color);if(caption!=null)GUI.Label(rect,caption+(max>0?"  "+value.ToString("0")+"/"+max.ToString("0"):""),small);}
        private static void Panel(Rect rect)=>Fill(rect,new Color(0.025f,0.04f,0.05f,0.91f));
        private static void Fill(Rect rect,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;}
        private void OnDestroy(){if(font)Destroy(font);}
    }
}
