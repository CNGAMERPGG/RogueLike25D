using System;
using System.Collections.Generic;
namespace RogueLike25D.GAS.Core
{
    public enum WarriorCard
    {
        MoveSpeed,Regeneration,MaxHealth,Armor,Attack,Lifesteal,CritChance,CritDamage,CooldownReduction,
        BladeDirections,BladeReach,Rage,
        ArcDamage,Charge,Bleed,
        DashCooldown,DashBlast,Invulnerability,
        UltimateDamage,UltimateBuff
    }
    public static class WarriorCards
    {
        public const int BasicCount=9;
        public static readonly WarriorCard[] All=(WarriorCard[])Enum.GetValues(typeof(WarriorCard));
        public static bool IsBasic(WarriorCard id)=>Skill(id)==0;
        public static int Skill(WarriorCard id)
        {
            int n=(int)id;
            if(n<0||n>=All.Length)throw new ArgumentOutOfRangeException(nameof(id));
            return n<BasicCount?0:n<12?1:n<15?2:n<18?3:4;
        }
        public static string Name(WarriorCard id)
        {
            return new[]{"移速","生命回复","生命上限","防御力","攻击力","吸血","暴击率","暴击伤害","冷却缩减",
                "多向斩击","拔刀距离","血怒狂战","弧光增幅","疾速蓄力","深度流血","疾风步法","落点爆发","不灭之躯","环月毁灭","终斩战意"}[(int)id];
        }
        public static string Description(WarriorCard id,int rank)
        {
            switch(id)
            {
                case WarriorCard.MoveSpeed:return "每级增加 8% 基础移速";
                case WarriorCard.Regeneration:return "每级每秒额外恢复 1.5 生命";
                case WarriorCard.MaxHealth:return "每级生命上限 +25，并恢复相同生命";
                case WarriorCard.Armor:return "每级防御力 +6";
                case WarriorCard.Attack:return "每级攻击力 +8";
                case WarriorCard.Lifesteal:return "每级吸血 +3%，实际造成伤害时回血";
                case WarriorCard.CritChance:return "每级暴击率 +7%";
                case WarriorCard.CritDamage:return "每级暴击伤害 +25%";
                case WarriorCard.CooldownReduction:return "每级所有技能冷却缩减 +6%";
                case WarriorCard.BladeDirections:return "拔刀方向 "+(rank+1)+" → "+(rank+2)+"，同一刀每个目标只结算一次";
                case WarriorCard.BladeReach:return "每级直线拔刀距离 +0.45 米";
                case WarriorCard.Rage:return "增加血怒持续时间、移速、吸血和攻速";
                case WarriorCard.ArcDamage:return "每级弧光斩伤害 +20%\nLv.5：弧光斩范围额外 +20%";
                case WarriorCard.Charge:return "加快蓄力，增强满蓄力的范围与伤害";
                case WarriorCard.Bleed:return "每级流血伤害 +40%，持续时间 +1 秒";
                case WarriorCard.DashCooldown:return "每级位移冷却 -10%\nLv.5：落点每命中一名敌人获得护盾";
                case WarriorCard.DashBlast:return "每级落点范围 +20%，伤害 +25%";
                case WarriorCard.Invulnerability:return "每级无敌时间 +0.5 秒";
                case WarriorCard.UltimateDamage:return "每级大招伤害 +30%\nLv.5：连续释放两次环形斩";
                default:return "大招附加暂时的全属性强化，等级越高效果越强";
            }
        }
    }
    public sealed class WarriorLoadout
    {
        private readonly int[] ranks=new int[WarriorCards.All.Length];
        public int Rank(WarriorCard id){WarriorCards.Skill(id);return ranks[(int)id];}
        public int BasicSlots=>Slots(true);
        public int SkillSlots=>Slots(false);
        private int Slots(bool basic){int count=0;foreach(var id in WarriorCards.All)if(WarriorCards.IsBasic(id)==basic&&Rank(id)>0)count++;return count;}
        public bool CanUpgrade(WarriorCard id)
        {int rank=Rank(id);return rank<5&&(rank>0||(WarriorCards.IsBasic(id)?BasicSlots:SkillSlots)<5);}
        public bool Upgrade(WarriorCard id){if(!CanUpgrade(id))return false;ranks[(int)id]++;return true;}
        public List<WarriorCard> Eligible(){var list=new List<WarriorCard>();foreach(var id in WarriorCards.All)if(CanUpgrade(id))list.Add(id);return list;}
        public WarriorCard[] Offer(int seed)
        {
            var all=Eligible();var result=new List<WarriorCard>();var random=new Random(seed);
            var basic=all.FindAll(WarriorCards.IsBasic);var special=all.FindAll(id=>!WarriorCards.IsBasic(id));
            if(basic.Count>0){var id=basic[random.Next(basic.Count)];result.Add(id);all.Remove(id);}
            if(special.Count>0){var id=special[random.Next(special.Count)];result.Add(id);all.Remove(id);}
            while(result.Count<3&&all.Count>0){int n=random.Next(all.Count);result.Add(all[n]);all.RemoveAt(n);}
            return result.ToArray();
        }
    }
    public enum WarriorAction {Blade,Rage,Arc,ChargedArc,Dash,Invulnerability,Ultimate}
    public static class WarriorRules
    {
        public const float BladeBaseReach=3.2f,DashInterval=2.5f,InvulnerabilityInterval=10f;public const float BladeInterval=0.75f,ArcInterval=1.5f,MinimumBladeInterval=0.14f,DashBlastRadius=2.5f,UltimateRadius=7.5f;
        public static string Id(WarriorAction action)=>"Warrior."+action;
        public static float Cooldown(WarriorAction action,WarriorLoadout book,float reduction,float speed=1)
        {
            reduction=Math.Max(0,Math.Min(0.65f,reduction));speed=Math.Max(0.1f,speed);
            float basic=action==WarriorAction.Blade?BladeInterval:action==WarriorAction.Rage?12:action==WarriorAction.Arc?ArcInterval:action==WarriorAction.ChargedArc?8:action==WarriorAction.Dash?DashInterval:action==WarriorAction.Invulnerability?InvulnerabilityInterval:20;
            if(action==WarriorAction.Blade)basic/=speed;
            if(action==WarriorAction.Dash)basic*=1-0.1f*book.Rank(WarriorCard.DashCooldown);
            return Math.Max(action==WarriorAction.Blade?MinimumBladeInterval:0.5f,basic*(1-reduction));
        }
        public static float BladeReach(WarriorLoadout book)=>BladeBaseReach+0.45f*book.Rank(WarriorCard.BladeReach);
        public static float DashDamage(WarriorLoadout book,float attack)=>(75+1.8f*attack)*(1+.25f*book.Rank(WarriorCard.DashBlast));public static float ArcReach(WarriorLoadout book)=>3.2f*(book.Rank(WarriorCard.ArcDamage)==5?1.2f:1);
        public static float ChargeTime(WarriorLoadout book)=>1.4f/(1+0.22f*book.Rank(WarriorCard.Charge));
        public static float ChargeDamage(WarriorLoadout book)=>2+0.25f*book.Rank(WarriorCard.Charge);
        public static float ChargeRange(WarriorLoadout book)=>1.6f+0.12f*book.Rank(WarriorCard.Charge);
        public static float RageDuration(WarriorLoadout book)=>6+book.Rank(WarriorCard.Rage);
        public static float InvulnerableDuration(WarriorLoadout book)=>2+0.5f*book.Rank(WarriorCard.Invulnerability);
        public static float Refund(float cooldown,int targets)=>Math.Min(cooldown*0.75f,Math.Max(0,targets)*0.45f);
    }
}
