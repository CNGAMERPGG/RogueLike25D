using System;
namespace RogueLike25D.GAS.Core
{
    public static class GunnerRules
    {
        public const float MachineDamage=2,ShotgunDamage=2.6f,BarrelDamage=10,ShellDamage=6.5f,BarrelRadius=3.2f;
        public const float ShotgunReach=7,ShotgunRepeatHit=.85f,BarrelHeight=1.6f,BarrelBodyRadius=.6f,BarrelBodyHeight=1.35f;
        public static readonly WarriorCard[] Cards={WarriorCard.MoveSpeed,WarriorCard.Regeneration,WarriorCard.MaxHealth,WarriorCard.Armor,WarriorCard.Attack,WarriorCard.Lifesteal,WarriorCard.CritChance,WarriorCard.CritDamage,WarriorCard.CooldownReduction,WarriorCard.MGMagazine,WarriorCard.MGMechanism,WarriorCard.SGPellets,WarriorCard.SGRecoil,WarriorCard.BarrelPowder,WarriorCard.BarrelStock,WarriorCard.ArtilleryPower,WarriorCard.ArtilleryDuration};
        public static readonly string[] Names={"铅雨弹链","开路火力","破阵枪管","轰退装填","高爆火药","快速装药","重炮弹头","持续封锁"};
        public static readonly SpecialCard[] Specials={SpecialCard.GunMG,SpecialCard.GunSG,SpecialCard.GunBarrel,SpecialCard.LastRound,SpecialCard.HotBarrel,SpecialCard.EmptySprint,SpecialCard.BorrowShot,SpecialCard.PowderRecycle,SpecialCard.DelayedFuse,SpecialCard.DangerDistance,SpecialCard.ArtilleryCalibration,SpecialCard.JeweledGauntlet,SpecialCard.Goliath,SpecialCard.Siegebreaker,SpecialCard.BloodBarrier,SpecialCard.LastStand};
        public static readonly string[] SpecialNames={"不许停火","满堂喝彩","盛大开幕","最后一发","热枪管","空仓急行","借你一颗","火药回收","预热火药","危险距离","炮兵校准"};
        public static readonly string[] SpecialDescriptions={"弹匣翻倍，破片变环形\n破片命中返还3发\n每次破片只返还一次","紧束弹芯增至3颗\n突围冲击扩大至180°\n击杀返还1发／次射击","放置或快投生成双桶\n副桶50%伤害、75%范围\n连锁间隔缩短至0.06秒","真正最后一发伤害×2.5\n并必定暴击","持续开火射速最高+25%\n满热时破片伤害+50%","开始装填时移速+35%\n持续1.5秒，间隔4秒","命中加速另一把枪装填\n机枪0.04秒，霰弹0.3秒\n每秒至多加速0.4秒","爆炸命中积累火药点\n普通1点，精英／Boss3点\n8点返充能，每链最多4点","普通桶每秒增伤15%\n最高45%，不延迟起爆\n快投固定增伤20%","近处伤害+30%\n远处额外吸血8%\n按本次出手位置计算","每3次有效基础炮击\n追加一次半伤炮击\n追加炮击不再计数"};
        public static int Magazine(WarriorLoadout b,int mode)=>(mode==1?40+10*b.Rank(WarriorCard.MGMagazine):4)*(mode==1&&b.Has(SpecialCard.GunMG)?2:1);
        public static float Reload(WarriorLoadout b,int mode)=>(mode==1?1.8f:1.5f)*(1-.1f*b.Rank(mode==1?WarriorCard.MGMagazine:WarriorCard.SGRecoil));
        public static float Cooldown(float value,float cdr)=>value*(1-Math.Max(0,Math.Min(.65f,cdr)));
        public static float Interval(WarriorLoadout b,int mode)=>mode==1?.1f/(1+.1f*b.Rank(WarriorCard.MGMechanism)):.9f;
        public static int FragmentThreshold(WarriorLoadout b)=>new[]{5,5,4,3}[b.Rank(WarriorCard.MGMechanism)];
        public static float SpecialCooldown(WarriorLoadout b,float cdr)=>Cooldown(5-.5f*b.Rank(WarriorCard.SGRecoil),cdr);
        public static int BarrelCapacity(WarriorLoadout b)=>new[]{3,4,4,5}[b.Rank(WarriorCard.BarrelStock)];
        public static int BarrelLimit(WarriorLoadout b)=>new[]{6,7,8,10}[b.Rank(WarriorCard.BarrelStock)];
        public static float BarrelRecharge(WarriorLoadout b,float cdr)=>Cooldown(4.5f*(1-.1f*b.Rank(WarriorCard.BarrelStock)),cdr);
        public static string Description(WarriorCard id,int rank)
        {
            int n=rank+1;switch(id)
            {
                case WarriorCard.MGMagazine:return "弹匣 "+(40+10*rank)+" → "+(40+10*n)+"发\n装填缩短 "+10*n+"%";
                case WarriorCard.MGMechanism:return "射速／破片距离 +"+10*n+"%\n每 "+new[]{5,5,4,3}[n]+" 次命中触发破片";
                case WarriorCard.SGPellets:return "外围弹丸 +"+n+"颗\n满级：穿透4敌（末敌70%）";
                case WarriorCard.SGRecoil:return "装填缩短 "+10*n+"%\n突围冷却 "+(5-.5f*n).ToString("0.0")+"秒";
                case WarriorCard.BarrelPowder:return "桶伤害 +"+20*n+"%\n爆炸范围 +"+10*n+"%";
                case WarriorCard.BarrelStock:return "充能上限 "+new[]{3,4,4,5}[n]+"，在场桶 "+new[]{6,7,8,10}[n]+"\n充能缩短 "+10*n+"%";
                case WarriorCard.ArtilleryPower:return "开场及炮弹伤害 +"+20*n+"%\n爆炸范围 +"+10*n+"%";
                default:return "持续 "+(5+n)+"秒（"+(5+n)*3+"发）\n减速 "+(30+5*n)+"%";
            }
        }
    }
    public sealed class GunMagazine
    {
        public int Ammo{get;private set;}public int Capacity{get;private set;}public float Remaining{get;private set;}public float Duration{get;private set;}public float Elapsed{get;private set;}public bool Reloading=>Remaining>0;
        public GunMagazine(int capacity){Capacity=Ammo=capacity;}
        public void Resize(int capacity){if(capacity<1)throw new ArgumentOutOfRangeException(nameof(capacity));Ammo=Math.Min(capacity,Ammo+Math.Max(0,capacity-Capacity));Capacity=capacity;}
        public bool BeginReload(float seconds){if(Reloading||Ammo>=Capacity)return false;Elapsed=0;Duration=Remaining=Math.Max(.1f,seconds);return true;}
        public bool CancelReload(){if(!Reloading||Ammo==0)return false;Remaining=0;return true;}
        public bool Consume(int count){if(count<1||Reloading||Ammo<count)return false;Ammo-=count;return true;}
        public void Refund(int count=1){Ammo=Math.Min(Capacity,Ammo+Math.Max(0,count));}
        public float Accelerate(float seconds,float minimumElapsed=.65f){if(!Reloading)return 0;float before=Remaining;Remaining=Math.Max(.0001f,Math.Max(Remaining-Math.Max(0,seconds),minimumElapsed-Elapsed));return Math.Max(0,before-Remaining);}
        public void Tick(float seconds){GameplayAttributeSet.RequireFinite(seconds,nameof(seconds));if(seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));if(!Reloading)return;Elapsed+=seconds;Remaining=Math.Max(0,Remaining-seconds);if(Remaining==0)Ammo=Capacity;}
    }
}
