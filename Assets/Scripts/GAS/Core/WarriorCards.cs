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
        UltimateDamage,UltimateBuff,MGMagazine,MGMechanism,SGPellets,SGRecoil,BarrelPowder,BarrelStock,ArtilleryPower,ArtilleryDuration
    }
    public static class WarriorCards
    {
        public const int BasicCount=9;
        public static readonly WarriorCard[] All={WarriorCard.MoveSpeed,WarriorCard.Regeneration,WarriorCard.MaxHealth,WarriorCard.Armor,WarriorCard.Attack,WarriorCard.Lifesteal,WarriorCard.CritChance,WarriorCard.CritDamage,WarriorCard.CooldownReduction,WarriorCard.BladeDirections,WarriorCard.Rage,WarriorCard.ArcDamage,WarriorCard.Charge,WarriorCard.DashCooldown,WarriorCard.Invulnerability,WarriorCard.UltimateDamage,WarriorCard.UltimateBuff};
        public static WarriorCard Normalize(WarriorCard id){Skill(id);return id==WarriorCard.BladeReach?WarriorCard.BladeDirections:id==WarriorCard.Bleed?WarriorCard.ArcDamage:id==WarriorCard.DashBlast?WarriorCard.DashCooldown:id;}
        public static int MaxRank(WarriorCard id){int skill=Skill(id);return (int)id>=20?3:skill==4?5:3;}
        public static bool IsBasic(WarriorCard id)=>Skill(id)==0;
        public static int Skill(WarriorCard id)
        {
            int n=(int)id;
            if(n<0||n>(int)WarriorCard.ArtilleryDuration)throw new ArgumentOutOfRangeException(nameof(id));
            return n>=20?1+(n-20)/2:n<BasicCount?0:n<12?1:n<15?2:n<18?3:4;
        }
        public static string Name(WarriorCard id)
        {
            if((int)id>=20)return GunnerRules.Names[(int)id-20];return new[]{"移速","生命回复","生命上限","防御力","攻击力","吸血","暴击率","暴击伤害","冷却缩减",
                "八方长刃","八方长刃","血怒狂战","裂伤弧光","蓄势破空","裂伤弧光","疾风回旋","疾风回旋","不灭之躯","环月毁灭","终斩战意"}[(int)Normalize(id)];
        }
        public static string Description(WarriorCard id,int rank)
        {
            if((int)id>=20)return GunnerRules.Description(id,rank);switch(Normalize(id))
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
                case WarriorCard.BladeDirections:return "增加斩击方向与距离；方向3/5/8，最高3级";
                case WarriorCard.BladeReach:return "每级直线拔刀距离 +0.45 米";
                case WarriorCard.Rage:return "增加血怒持续时间、移速、吸血和攻速";
                case WarriorCard.ArcDamage:return "增加弧光伤害、流血强度与时长\nLv.3：弧光范围额外 +20%";
                case WarriorCard.Charge:return "加快蓄力，增强满蓄力的范围与伤害";
                case WarriorCard.Bleed:return "每级流血伤害 +40%，持续时间 +1 秒";
                case WarriorCard.DashCooldown:return "缩短位移冷却，增大落点范围与伤害\nLv.3：命中获得减伤，最多40%，持续3秒";
                case WarriorCard.DashBlast:return "每级落点范围 +20%，伤害 +25%";
                case WarriorCard.Invulnerability:return "每级无敌时间 +0.5 秒";
                case WarriorCard.UltimateDamage:return "每级大招伤害 +30%\nLv.5：连续释放两次环形斩";
                default:return "大招附加暂时的全属性强化，等级越高效果越强";
            }
        }
    }
    public sealed partial class WarriorLoadout
    {
        public bool IsGunner{get;} public WarriorLoadout(bool gunner=false){IsGunner=gunner;} public WarriorCard[] Cards=>IsGunner?GunnerRules.Cards:WarriorCards.All; private readonly int[] ranks=new int[(int)WarriorCard.ArtilleryDuration+1];
        public int Rank(WarriorCard id){return ranks[(int)WarriorCards.Normalize(id)];}
        public bool Mastered(int skill)=>IsGunner?skill>=1&&skill<=3&&Rank((WarriorCard)(20+(skill-1)*2))==3&&Rank((WarriorCard)(21+(skill-1)*2))==3:skill==1?Rank(WarriorCard.BladeDirections)==3&&Rank(WarriorCard.Rage)==3:skill==2?Rank(WarriorCard.ArcDamage)==3&&Rank(WarriorCard.Charge)==3:skill==3&&Rank(WarriorCard.DashCooldown)==3&&Rank(WarriorCard.Invulnerability)==3;
        public int BasicSlots=>Slots(true);
        public int SkillSlots=>Slots(false);
        private int Slots(bool basic){int count=0;foreach(var id in Cards)if(WarriorCards.IsBasic(id)==basic&&Rank(id)>0)count++;return count;}
        public bool CanUpgrade(WarriorCard id)
        {if(Array.IndexOf(Cards,WarriorCards.Normalize(id))<0)return false;int rank=Rank(id);return rank<WarriorCards.MaxRank(id)&&(rank>0||(WarriorCards.IsBasic(id)?BasicSlots:SkillSlots)<5);}
        public bool Upgrade(WarriorCard id){if(!CanUpgrade(id))return false;ranks[(int)WarriorCards.Normalize(id)]++;return true;}
        public List<WarriorCard> Eligible(){var list=new List<WarriorCard>();foreach(var id in Cards)if(CanUpgrade(id)&&!(Has(SpecialCard.BackToBasics)&&WarriorCards.Skill(id)==4))list.Add(id);return list;}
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
        public const float BladeBaseReach=3.2f,DashInterval=1.1f,InvulnerabilityInterval=10f;public const float BladeInterval=0.75f,ArcInterval=1.5f,MinimumBladeInterval=0.14f,DashBlastRadius=3f,UltimateRadius=7.5f;
        public static string Id(WarriorAction action)=>"Warrior."+action;
        public static float Cooldown(WarriorAction action,WarriorLoadout book,float reduction,float speed=1)
        {
            reduction=Math.Max(0,Math.Min(0.65f,reduction));speed=Math.Max(0.1f,speed);
            float basic=action==WarriorAction.Blade?BladeInterval:action==WarriorAction.Rage?12:action==WarriorAction.Arc?ArcInterval:action==WarriorAction.ChargedArc?8:action==WarriorAction.Dash?DashInterval:action==WarriorAction.Invulnerability?InvulnerabilityInterval:20;
            if(action==WarriorAction.Blade||action==WarriorAction.Arc||action==WarriorAction.Dash)basic/=speed;
            if(action==WarriorAction.Dash)basic*=1-0.05f*UpgradePower(book,WarriorCard.DashCooldown);
            return Math.Max(action==WarriorAction.Blade?MinimumBladeInterval:action==WarriorAction.Dash?.24f:action==WarriorAction.Arc?.36f:.5f,basic*(1-reduction));
        }
        public static int DirectionsAtRank(int rank)=>rank<=0?1:rank==1?3:rank==2?5:8;
        public static float UpgradePower(WarriorLoadout book,WarriorCard id)=>book.Rank(id)*(WarriorCards.MaxRank(id)==3?5f/3:1);
        public static float BladeReach(WarriorLoadout book)=>BladeBaseReach+.75f*book.Rank(WarriorCard.BladeDirections);
        public const float WindGuardDuration=3;public static float WindGuardReduction(int hits)=>.08f*Math.Max(0,Math.Min(5,hits));public static float DashDamage(WarriorLoadout book,float attack)=>(54+1.8f*attack)*(1+.25f*UpgradePower(book,WarriorCard.DashCooldown));public static float ArcReach(WarriorLoadout book)=>4.1f*(book.Rank(WarriorCard.ArcDamage)==3?1.2f:1);
        public static float BladeDamage(float attack)=>18+attack;public static float ArcDamage(WarriorLoadout book,float attack)=>(110+2.5f*attack)*(1+.2f*UpgradePower(book,WarriorCard.ArcDamage));public static float ChargeTime(WarriorLoadout book,float attackSpeed=1)=>Math.Max(.14f,1.4f/(1+.22f*UpgradePower(book,WarriorCard.Charge))/Math.Max(.1f,attackSpeed));
        public static float ChargeDamage(WarriorLoadout book)=>2+0.25f*UpgradePower(book,WarriorCard.Charge);
        public static float ChargeRange(WarriorLoadout book)=>1.6f+0.12f*UpgradePower(book,WarriorCard.Charge);
        public static float RageDuration(WarriorLoadout book)=>new float[]{6,7,9,11}[Math.Max(0,Math.Min(3,book.Rank(WarriorCard.Rage)))];
        public static float InvulnerableDuration(WarriorLoadout book)=>2+0.5f*UpgradePower(book,WarriorCard.Invulnerability);
        public static float Refund(float cooldown,int targets)=>Math.Min(cooldown*0.75f,Math.Max(0,targets)*0.45f);
    }
}
