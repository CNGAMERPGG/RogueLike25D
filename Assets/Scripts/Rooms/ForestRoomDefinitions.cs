using System;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    public enum ForestRoomSize
    {
        Small,
        Large
    }

    public enum ForestRoomState
    {
        Inactive,
        WaveOne,
        Intermission,
        WaveTwo,
        Complete
    }

    [Serializable]
    public struct ForestRoomWaveDefinition
    {
        [Min(0)] public int meleeCount;
        [Min(0)] public int rangedCount;
        [Min(0.1f)] public float intermissionSeconds;

        public int Total => Mathf.Max(0, meleeCount) + Mathf.Max(0, rangedCount);

        public ForestRoomWaveDefinition(int melee, int ranged, float intermission = 1.25f)
        {
            meleeCount = Mathf.Max(0, melee);
            rangedCount = Mathf.Max(0, ranged);
            intermissionSeconds = Mathf.Max(0.1f, intermission);
        }
    }

    [CreateAssetMenu(menuName = "RogueLike25D/Rooms/Forest Room Definition", fileName = "ForestRoomDefinition")]
    public sealed class ForestRoomDefinition : ScriptableObject
    {
        public string roomId = "forest_room";
        public string displayName = "Forest Room";
        public ForestRoomSize size = ForestRoomSize.Small;
        [Min(4)] public int width = 12;
        [Min(4)] public int height = 8;
        [Min(0)] public int blockingPropCount = 3;
        [Min(0)] public int decorationCount = 8;
        public ForestRoomWaveDefinition waveOne = new ForestRoomWaveDefinition(4, 0);
        public ForestRoomWaveDefinition waveTwo = new ForestRoomWaveDefinition(3, 1);

        public Vector2Int Dimensions => new Vector2Int(Mathf.Max(4, width), Mathf.Max(4, height));
        public int WaveCount => 2;

        public void ApplySizeDefaults()
        {
            if (size == ForestRoomSize.Large)
            {
                width = Mathf.Max(width, 20);
                height = Mathf.Max(height, 12);
            }
            else
            {
                width = Mathf.Clamp(width, 8, 16);
                height = Mathf.Clamp(height, 6, 10);
            }
        }
    }

    [CreateAssetMenu(menuName = "RogueLike25D/Rooms/Forest Run Definition", fileName = "ForestRunDefinition")]
    public sealed class ForestRunDefinition : ScriptableObject
    {
        public int seed = 48109;
        public ForestRoomDefinition[] rooms = Array.Empty<ForestRoomDefinition>();
    }

    public interface IForestRoomCombatant
    {
        event Action<IForestRoomCombatant> Defeated;
        GameObject GameObject { get; }
    }
}
