using System;
using System.Collections.Generic;
namespace RogueLike25D.GAS.Core
{
    public enum SpecialCard{BladeEvolution,ArcEvolution,DashEvolution,BackToBasics,JeweledGauntlet,Goliath,Echo,Siegebreaker,BloodBarrier,ThreeForms,LastStand,GunMG,GunSG,GunBarrel,LastRound,HotBarrel,EmptySprint,BorrowShot,PowderRecycle,DelayedFuse,DangerDistance,ArtilleryCalibration}
    public static class SpecialCards
    {
        public static readonly SpecialCard[] All={SpecialCard.BladeEvolution,SpecialCard.ArcEvolution,SpecialCard.DashEvolution,SpecialCard.BackToBasics,SpecialCard.JeweledGauntlet,SpecialCard.Goliath,SpecialCard.Echo,SpecialCard.Siegebreaker,SpecialCard.BloodBarrier,SpecialCard.ThreeForms,SpecialCard.LastStand};
        public static void Validate(SpecialCard id){if(!Enum.IsDefined(typeof(SpecialCard),id))throw new ArgumentOutOfRangeException(nameof(id));}
        public static bool Evolution(SpecialCard id){Validate(id);return (int)id<3||(id>=SpecialCard.GunMG&&id<=SpecialCard.GunBarrel);}
        public static string Name(SpecialCard id){Validate(id);if((int)id>=11)return GunnerRules.SpecialNames[(int)id-11];return new[]{"十二风劫","赤月远征","踏空终式","回归基本功","珠光护手","歌利亚巨人","回响释放","破阵者","血刃壁垒","三式轮转","绝境反击"}[(int)id];}
        public static string Description(SpecialCard id)
        {
            if((int)id>=11)return GunnerRules.SpecialDescriptions[(int)id-11];switch(id){case SpecialCard.BladeEvolution:return "每刀产生飓风\n斩击方向 8 → 12";case SpecialCard.ArcEvolution:return "普通弧斩扩大、加速并流血\n满蓄弧光向前持续飞行";case SpecialCard.DashEvolution:return "击飞范围扩大\n命中后可衔接无敌空中连斩";case SpecialCard.BackToBasics:return "大招禁用\n攻击+60%，移速+20%\n吸血+15个百分点";case SpecialCard.JeweledGauntlet:return "主动技能可以暴击\n暴击伤害+45个百分点";case SpecialCard.Goliath:return "生命+200%，攻击+50%\n体型增大50%";case SpecialCard.Echo:return "幻影前移后延迟攻击\n复刻此次攻击的50%伤害";case SpecialCard.Siegebreaker:return "对精英与Boss\n伤害提高35%";case SpecialCard.BloodBarrier:return "溢出吸血转护盾\n上限为最大生命的30%";case SpecialCard.ThreeForms:return "切换技能后首次攻击+40%\n每2秒最多触发一次";case SpecialCard.LastStand:return "生命低于35%时\n伤害+25%，承伤-25%";default:throw new ArgumentOutOfRangeException(nameof(id));}
        }
        public static int Icon(SpecialCard id)=>(int)id>=11?4:new[]{9,12,16,4,7,2,18,3,5,15,1}[(int)id];
        public static GameplayModifier[] Modifiers(SpecialCard id)
        {
            if(id==SpecialCard.BackToBasics)return new[]{new GameplayModifier("Attack",ModifierOperation.Multiply,1.6f),new GameplayModifier("MoveSpeed",ModifierOperation.Multiply,1.2f),new GameplayModifier("Lifesteal",ModifierOperation.Add,.15f)};
            if(id==SpecialCard.JeweledGauntlet)return new[]{new GameplayModifier("CritDamage",ModifierOperation.Add,.45f)};
            if(id==SpecialCard.Goliath)return new[]{new GameplayModifier("MaxHealth",ModifierOperation.Multiply,3),new GameplayModifier("Attack",ModifierOperation.Multiply,1.5f)};
            return Array.Empty<GameplayModifier>();
        }
    }
    public sealed partial class WarriorLoadout
    {
        private readonly HashSet<SpecialCard> specials=new HashSet<SpecialCard>();public IReadOnlyCollection<SpecialCard> Specials=>specials;
        public bool Has(SpecialCard id){SpecialCards.Validate(id);return specials.Contains(id);}
        public bool CanTakeSpecial(SpecialCard id){SpecialCards.Validate(id);return Array.IndexOf(IsGunner?GunnerRules.Specials:SpecialCards.All,id)>=0&&!Has(id)&&(!SpecialCards.Evolution(id)||Mastered((int)id>=11?(int)id-10:(int)id+1));}
        public bool TakeSpecial(SpecialCard id){if(!CanTakeSpecial(id))return false;return specials.Add(id);}
        public SpecialCard[] OfferSpecial(int seed)
        {
            var result=new List<SpecialCard>();var general=new List<SpecialCard>();foreach(var id in (IsGunner?GunnerRules.Specials:SpecialCards.All))if(CanTakeSpecial(id)){if(SpecialCards.Evolution(id))result.Add(id);else general.Add(id);}var random=new Random(seed);while(result.Count<3&&general.Count>0){int i=random.Next(general.Count);result.Add(general[i]);general.RemoveAt(i);}return result.ToArray();
        }
    }
}