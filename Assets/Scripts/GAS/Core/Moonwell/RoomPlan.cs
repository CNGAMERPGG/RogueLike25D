using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    // One-based floors and waves. Planning never advances the combat RNG or allocates entity IDs.
    public readonly struct RoomPlan
    {
        public const int LastRoom = 24;
        public const int ArrivalTicks = 78;
        readonly int room;
        public int Number => room;
        public bool Boss => room == LastRoom;
        public bool SkillReward => IsSkillRoom(room);
        public bool Shop => room % 3 == 0 && !Boss;
        public int Stage => Math.Min(6, 1 + (room - 1) / 4);
        public int WaveCount => CountWaves(room);

        public RoomPlan(int number)
        {
            if (number < 1 || number > LastRoom) throw new ArgumentOutOfRangeException(nameof(number));
            room = number;
        }

        public static bool IsSkillRoom(int number) =>
            number > 0 && number < LastRoom && (number % 5 == 0 || number == LastRoom - 1);

        public static int CountWaves(int floor) => floor <= 3 || floor == LastRoom ? 1 : floor < 15 ? 2 : 3;

        public int WaveSize(int wave)
        {
            if (room < 1 || wave < 1 || wave > WaveCount) throw new ArgumentOutOfRangeException(nameof(wave));
            if (Boss) return 1;
            // Early encounters teach one group at a time. On adding a wave, reduce its size first.
            if (room <= 3) return room == 3 ? 4 : 3;
            if (room <= 6) return wave == 1 ? 2 : 3;
            if (room <= 9) return 3;
            if (room <= 12) return wave == 1 ? 3 : 4;
            if (room <= 14) return 4;
            if (room <= 19) return room >= 17 && wave == 3 ? 4 : 3;
            return room >= 22 && wave == 3 ? 5 : 4;
        }

        // Six equally populated regions. Rotate through authored anchors within each region.
        static readonly V[][] Regions = {
            new[]{ Court.Map(202,351), Court.Map(293,414), Court.Map(305,343) },
            new[]{ Court.Map(517,213), Court.Map(802,239), Court.Map(684,380) },
            new[]{ Court.Map(1140,244), Court.Map(1430,340), Court.Map(1390,193) },
            new[]{ Court.Map(260,585), Court.Map(478,727), Court.Map(160,735) },
            new[]{ Court.Map(600,578), Court.Map(985,522), Court.Map(690,500) },
            new[]{ Court.Map(1373,473), Court.Map(1440,577), Court.Map(1156,753) }
        };
        static readonly int[] sectorOrder = { 0, 2, 4, 3, 1, 5 };
        int Sector(int wave, int slot) => (room + sectorOrder[slot] + wave - 2) % Regions.Length;

        public V[] PlanSpawns(int wave, int seed, IReadOnlyList<Fighter> players)
        {
            var points = new V[WaveSize(wave)];
            if (Boss) { points[0] = Court.Map(836, 302); return points; }
            for (int i = 0; i < points.Length; i++)
            {
                int region = Sector(wave, i);
                var anchors = Regions[region];
                int first = (int)(((uint)seed + (uint)(room / 3 + 2 * region + room + (wave == 3 ? 1 : 0))) % (uint)anchors.Length);
                float best = -1;
                for (int j = 0; j < anchors.Length; j++)
                {
                    var p = anchors[(first + j) % anchors.Length];
                    float safe = 185;
                    foreach (var f in players) if (f.Hp > 0) safe = Math.Min(safe, (p - f.Pos).Length);
                    if (safe > best) { best = safe; points[i] = p; }
                }
            }
            return points;
        }

        public Enemy CreateEnemy(int wave, int i, int id, V pos, int partySize)
        {
            if (i < 0 || i >= WaveSize(wave)) throw new ArgumentOutOfRangeException(nameof(i));
            if (partySize < 1) throw new ArgumentOutOfRangeException(nameof(partySize));
            bool boss = Boss;
            int stage = Stage;
            float progress = Math.Min(1, (room - 1) / (LastRoom - 2f));
            int region = boss ? 0 : Sector(wave, i);
            bool ranged = !boss && (i == (room + wave) % Math.Min(3, WaveSize(wave)) ||
                i == 3 && room >= 10 && wave == WaveCount);
            float healthFactor = room < 7 ? .58f + .07f * (room - 1) : 1 + .6f * (room - 7) / (LastRoom - 8);
            float hp = (boss ? 7100 : (ranged ? 165 : 205) * healthFactor) * (1 + .65f * (partySize - 1));
            return new Enemy
            {
                Id = id,
                Pos = pos,
                Sector = region,
                Cycle = boss ? 0 : room + region,
                Alert = true,
                ContactLock = wave > 1 ? .55f : 0,
                Stage = stage,
                Ranged = ranged,
                Boss = boss,
                Hp = hp,
                HpMax = hp,
                Speed = boss ? 115 : (ranged ? 86 : 97) * (1 + .15f * progress),
                Damage = boss ? 1.5f : 1,
                Cooldown = boss ? .46f : (wave > 1 ? .42f : 0) + .5f - .064f * (stage - 1) + .05f * (region % 5)
            };
        }
    }
}
