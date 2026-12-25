using System;
namespace RogueLike25D.GAS.Core
{
    public enum EliteAppearance{AshAntlerPriest,HollowBellWarden,LanternMothMatron}
    public static class EliteVisualRules
    {
        public static EliteAppearance ForOrdinal(int ordinal){if(ordinal<1)throw new ArgumentOutOfRangeException(nameof(ordinal));return (EliteAppearance)((ordinal-1)%3);}
        public static string Resource(EliteAppearance appearance){if(!Enum.IsDefined(typeof(EliteAppearance),appearance))throw new ArgumentOutOfRangeException(nameof(appearance));return appearance==EliteAppearance.AshAntlerPriest?"Enemies/Elites/AshAntler/ArtLibrary":appearance==EliteAppearance.HollowBellWarden?"Enemies/Elites/HollowBell/ArtLibrary":"Enemies/Elites/LanternMoth/ArtLibrary";}
        public static string Name(EliteAppearance appearance){Resource(appearance);return appearance==EliteAppearance.AshAntlerPriest?"灰烬鹿祭司":appearance==EliteAppearance.HollowBellWarden?"荒钟行者":"缚灯蛾后";}
    }
}