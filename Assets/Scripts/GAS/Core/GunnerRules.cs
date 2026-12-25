using System;
namespace RogueLike25D.GAS.Core
{
    public static class GunnerRules
    {
        public const float MachineDamage=1.35f,ShotgunDamage=1.8f,BarrelDamage=7f,ShellDamage=4.5f,BarrelRadius=3.2f;
        public const float ShotgunReach=7f,ShotgunRepeatHit=.85f,BarrelHeight=1.6f,BarrelBodyRadius=.6f,BarrelBodyHeight=1.35f;
        public static readonly WarriorCard[] Cards={WarriorCard.MoveSpeed,WarriorCard.Regeneration,WarriorCard.MaxHealth,WarriorCard.Armor,WarriorCard.Attack,WarriorCard.Lifesteal,WarriorCard.CritChance,WarriorCard.CritDamage,WarriorCard.CooldownReduction,WarriorCard.MGMagazine,WarriorCard.MGMechanism,WarriorCard.SGPellets,WarriorCard.SGRecoil,WarriorCard.BarrelPowder,WarriorCard.BarrelStock,WarriorCard.ArtilleryPower,WarriorCard.ArtilleryDuration};
        public static readonly string[] Names={"加长弹链","高速枪机","碎骨弹群","后坐掌控","火药加量","移动火药库","重炮覆盖","延长轰炸"};
        public static readonly SpecialCard[] Specials={SpecialCard.GunMG,SpecialCard.GunSG,SpecialCard.GunBarrel,SpecialCard.LastRound,SpecialCard.HotBarrel,SpecialCard.EmptySprint,SpecialCard.BorrowShot,SpecialCard.PowderRecycle,SpecialCard.DelayedFuse,SpecialCard.DangerDistance,SpecialCard.ArtilleryCalibration,SpecialCard.JeweledGauntlet,SpecialCard.Goliath,SpecialCard.Siegebreaker,SpecialCard.BloodBarrier,SpecialCard.LastStand};
        public static readonly string[] SpecialNames={"不许停火","满堂喝彩","盛大开幕","最后一发","热枪管","空仓急行","借你一颗","火药回收","延时引信","危险距离","炮兵校准"};
        public static readonly string[] SpecialDescriptions={"机枪弹匣翻倍\n每10发射出高伤大口径弹\n仍不能穿透敌人","霰弹双层扇面\n击杀返还弹药\n每次射击最多返还1发","连锁间隔缩至0.06秒\n后续桶逐级增伤，最高60%\n末端追加终结爆炸","最后一发伤害+150%\n并必定暴击","持续开火逐步加射速\n最高25%，停火后衰减","装填时移速+35%\n持续1.5秒","机枪击杀强化下次霰弹\n霰弹击杀强化下一段扫射\n奖励不叠加","桶累计击杀8敌返还充能\n每次爆炸最多计入4敌","点火后延迟0.6秒爆炸\n爆炸伤害提高80%","近距离伤害提高\n远距离吸血提高\n按实际命中距离计算","炮击优先追踪高血量敌\n后续炮弹逐步增伤\n最高提高30%"};
        public static int Magazine(WarriorLoadout b,int mode)=>(mode==1?40+10*b.Rank(WarriorCard.MGMagazine):4)*(mode==1&&b.Has(SpecialCard.GunMG)?2:1);
        public static float Reload(WarriorLoadout b,int mode)=>(mode==1?2.4f:2)*(1-.1f*b.Rank(mode==1?WarriorCard.MGMagazine:WarriorCard.SGRecoil));
        public static float Interval(WarriorLoadout b,int mode)=>mode==1?.1f/(1+.1f*b.Rank(WarriorCard.MGMechanism)):.9f;
        public static int BarrelCapacity(WarriorLoadout b)=>3+(b.Rank(WarriorCard.BarrelStock)==0?0:b.Rank(WarriorCard.BarrelStock)==3?2:1);
        public static float BarrelRecharge(WarriorLoadout b,float cdr)=>6*(1-.1f*b.Rank(WarriorCard.BarrelStock))*(1-Math.Max(0,Math.Min(.65f,cdr)));
        public static string Description(WarriorCard id,int rank)
        {
            int n=rank+1;switch(id){case WarriorCard.MGMagazine:return "弹匣 "+(40+10*rank)+" → "+(40+10*n)+"发\n装填缩短 "+(10*n)+"%";case WarriorCard.MGMechanism:return "射速 +"+(10*n)+"%\n伤害 +"+(8*n)+"%";case WarriorCard.SGPellets:return "弹道 "+(6+rank)+" → "+(6+n)+"\n满级：额外穿透1敌";case WarriorCard.SGRecoil:return "伤害 +"+(15*n)+"%\n装填缩短 "+(10*n)+"%";case WarriorCard.BarrelPowder:return "桶伤害 +"+(20*n)+"%\n半径 +"+(10*n)+"%";case WarriorCard.BarrelStock:return "储备、在场桶数提高\n充能时间缩短 "+(10*n)+"%";case WarriorCard.ArtilleryPower:return "炮弹伤害 +"+(20*n)+"%\n满级：爆炸半径 +25%";default:return "轰炸持续 "+(5+n)+"秒\n减速 "+(25+5*n)+"%";}
        }
    }
    public sealed class GunMagazine
    {
        public int Ammo{get;private set;}public int Capacity{get;private set;}public float Remaining{get;private set;}public float Duration{get;private set;}public bool Reloading=>Remaining>0;
        public GunMagazine(int capacity){Capacity=Ammo=capacity;}
        public void Resize(int capacity){if(capacity<1)throw new ArgumentOutOfRangeException(nameof(capacity));Ammo=Math.Min(capacity,Ammo+Math.Max(0,capacity-Capacity));Capacity=capacity;}
        public bool BeginReload(float seconds){if(Reloading||Ammo>=Capacity)return false;Duration=Remaining=Math.Max(.1f,seconds);return true;}
        public bool Consume(int count){if(count<1||Reloading||Ammo<count)return false;Ammo-=count;return true;}
        public void Refund(){Ammo=Math.Min(Capacity,Ammo+1);}
        public void Tick(float seconds){GameplayAttributeSet.RequireFinite(seconds,nameof(seconds));if(seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));if(!Reloading)return;Remaining=Math.Max(0,Remaining-seconds);if(Remaining==0)Ammo=Capacity;}
    }
}
