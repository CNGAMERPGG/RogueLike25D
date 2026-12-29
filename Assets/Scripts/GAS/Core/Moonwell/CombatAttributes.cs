using System;
using RogueLike25D.GAS.Core;

namespace RogueLike25D.Moonwell
{
    // Stable indices in Fighter.Stats and allocation commands. Do not reorder existing values.
    public enum Stat
    {
        Attack = 0, Haste = 1, Armor = 2, Health = 3, Regen = 4, Power = 5, Speed = 6, Crit = 7, Multiplier = 8
    }

    public static class CombatAttributes
    {
        public static readonly string[] Labels = { "攻击力", "攻击速度", "防御积累", "生命上限", "回复积累", "法术强度", "移动速度", "暴击几率", "暴击伤害" };
        public static readonly string[] Keys = { "Attack", "Haste", "Armor", "Health", "Regen", "Power", "Speed", "Crit", "Multiplier" };
        public static readonly int[] Balanced = { 8, 6, 5, 0, 3, 4, 4, 0, 0 };
        public static float Value(Stat stat, int points)
        {
            switch (stat)
            {
                case Stat.Attack: return 18 + 2 * points;
                case Stat.Haste: return 100 + 7 * points;
                case Stat.Armor: return 8 + 2 * points;
                case Stat.Health: return 5 + .5f * Math.Min(points, 10);
                case Stat.Regen: return 2 + .5f * points;
                case Stat.Power: return 6 * points;
                case Stat.Speed: return 112 + 2 * Math.Min(12, points);
                case Stat.Crit: return 5 + 5 * Math.Min(4, points);
                case Stat.Multiplier: return 150 + 12 * Math.Min(4, points);
                default: throw new ArgumentOutOfRangeException(nameof(stat));
            }
        }

        public static float StatValue(this Fighter f, Stat stat) => f.Stats[(int)stat];
        public static float MagicDamage(this Fighter f) => f.StatValue(Stat.Attack) * .6f + f.StatValue(Stat.Power) * .85f;

        public static void Initialize(Fighter f)
        {
            var attributes = new GameplayAttributeSet();
            for (int i = 0; i < Keys.Length; i++)
            {
                attributes.Define(Keys[i], Value((Stat)i, f.Points[i]));
                f.Stats[i] = attributes.Get(Keys[i]);
            }
            f.Hp = f.HpMax = f.StatValue(Stat.Health);
        }

        // Purchase eligibility and price stay in rewards. Only attribute changes live here.
        internal static void ApplyBlessing(Fighter f, Blessing b, int level)
        {
            switch (b)
            {
                case Blessing.Haste: f.Stats[(int)Stat.Haste] += 9; break;
                case Blessing.Sorcery: f.Stats[(int)Stat.Power] += 14; break;
                case Blessing.Plate: f.Stats[(int)Stat.Armor] += 7; break;
                case Blessing.Remedy: f.Stats[(int)Stat.Regen] += 1.5f; break;
                case Blessing.Edge: f.Stats[(int)Stat.Attack] += 4; break;
                case Blessing.Heart:
                    f.HpMax += .5f; f.Stats[(int)Stat.Health] = f.HpMax;
                    if (f.Hp > 0) f.Hp += .5f;
                    break;
                case Blessing.Precision: f.Stats[(int)Stat.Crit] = Value(Stat.Crit, level); break;
                case Blessing.Eclipse: f.Stats[(int)Stat.Multiplier] = Value(Stat.Multiplier, level); break;
            }
        }
    }
}
