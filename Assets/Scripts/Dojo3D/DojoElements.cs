using System;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    [Flags]
    public enum DojoElement : byte
    {
        None = 0, Thunder = 1, Frost = 2, Fire = 4, Wind = 8
    }

    // Immutable snapshot. An arrow or bullet owns its payload from launch until
    // impact; neither the current slot nor the currently held weapon is queried.
    public readonly struct DojoInfusion
    {
        // Each byte holds a single element in its low nibble and its rank in the high nibble.
        // Order matters: [fire, wind, frost, thunder] and [fire, frost, wind, thunder]
        // share a mask for the trail but produce different pairs at the target.
        readonly uint rows;
        public readonly int Count;
        public readonly DojoElement Mask;
        public readonly int Expansion;
        public float Scale => 1 + .15f * Expansion;

        public DojoInfusion(int expansion)
        {
            rows = 0;
            Mask = DojoElement.None;
            Count = 0;
            Expansion = Mathf.Clamp(expansion, 0, DojoSlot.MaxRank);
        }

        DojoInfusion(DojoInfusion previous, DojoElement element, int rank)
        {
            rows = previous.rows | ((uint)(rank << 4 | (int)element) << (previous.Count * 8));
            Mask = previous.Mask | element;
            Count = previous.Count + 1;
            Expansion = previous.Expansion;
        }

        public DojoInfusion With(DojoElement element, int rank = 1)
        {
            if (element is not (DojoElement.Thunder or DojoElement.Frost or DojoElement.Fire or DojoElement.Wind)
                || (Mask & element) != 0)
                throw new ArgumentException("Each element must be a distinct single row.", nameof(element));
            if (rank < 1 || rank > DojoSlot.MaxRank) throw new ArgumentOutOfRangeException(nameof(rank));
            return new DojoInfusion(this, element, rank);
        }

        public DojoElement At(int i) => (uint)i < Count ? (DojoElement)(rows >> (8*i) & 15) : DojoElement.None;
        public int RankAt(int i) => (uint)i < Count ? (int)(rows >> (8*i + 4) & 15) : 0;
    }

    // The projectile renderer can use payload.Mask for its own trail. Only the
    // collision layer calls this interface, once for each actual target struck.
    public interface IDojoProjectileTarget
    {
        void ProjectileHit(int targetIndex, Vector3 direction, int damage, DojoInfusion payload);
    }

    internal static class DojoElements
    {
        public const DojoElement Shatter = DojoElement.Thunder | DojoElement.Frost;
        public const DojoElement Overload = DojoElement.Thunder | DojoElement.Fire;
        public const DojoElement Steam = DojoElement.Frost | DojoElement.Fire;
        public const DojoElement Storm = DojoElement.Thunder | DojoElement.Wind;
        public const DojoElement Blizzard = DojoElement.Frost | DojoElement.Wind;
        public const DojoElement Tornado = DojoElement.Fire | DojoElement.Wind;

        public static string Name(DojoElement e) => e switch
        {
            DojoElement.Thunder => "雷电", DojoElement.Frost => "寒霜",
            DojoElement.Fire => "火焰", DojoElement.Wind => "飓风",
            Shatter => "碎冰", Overload => "超载", Steam => "蒸爆",
            Storm => "雷暴", Blizzard => "冰刃风暴", Tornado => "火龙卷", _ => ""
        };
    }

    internal enum DojoWave { Arc, Thrust, Rise, Ground }

    internal struct DojoAffixes
    {
        public int wave, poise, pull, delay, sunder, multi;
        public DojoInfusion infusion;

        public static DojoAffixes Read(DojoSlot slot)
        {
            DojoAffixes result = default;
            int expand = 0;
            for (int i = 0; i < slot.RowCount; i++)
            {
                var row = slot.Row(i);
                if (row.id == "poise") result.poise = row.rank;
                if (row.id == "expand") expand = row.rank;
            }
            if (!slot.HasStrike) return result;
            result.infusion = new DojoInfusion(expand);
            for (int i = 0; i < slot.RowCount; i++)
            {
                var row = slot.Row(i);
                switch (row.id)
                {
                    case "wave": result.wave = row.rank; break;
                    case "pull": result.pull = row.rank; break;
                    case "delay": result.delay = row.rank; break;
                    case "sunder": result.sunder = row.rank; break;
                    case "multi": result.multi = row.rank; break;
                    default:
                        var e = DojoSlot.ElementOf(row.id);
                        if (e != DojoElement.None) result.infusion = result.infusion.With(e, row.rank);
                        break;
                }
            }
            return result;
        }
    }
}
