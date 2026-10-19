using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <remarks>Лагерный моб или бродячий — условие спавна, а не вида: тот же волк бывает и тем, и другим.</remarks>
    public readonly struct MobSpawn
    {
        public const uint NO_PACK = 0u;

        /// <summary>Ступни на поверхности появления; полёт добавляет высоту вида.</summary>
        public readonly float3 Feet;

        /// <summary>Курс корпуса в радианах.</summary>
        public readonly float Yaw;

        public readonly uint PackId;

        public readonly bool HasHome;

        /// <summary>Вожак группы лагеря: берёт место в очереди раньше остальных.</summary>
        public readonly bool IsLeader;

        private MobSpawn(float3 feet, float yaw, uint packId, bool hasHome, bool isLeader)
        {
            Feet = feet;
            Yaw = yaw;
            PackId = packId;
            HasHome = hasHome;
            IsLeader = isLeader;
        }

        /// <summary>Бродячее существо без стаи.</summary>
        public static MobSpawn At(float3 feet, float yaw)
        {
            return new MobSpawn(feet, yaw, NO_PACK, false, false);
        }

        public MobSpawn WithPack(uint packId)
        {
            return new MobSpawn(Feet, Yaw, packId, HasHome, IsLeader);
        }

        /// <summary>Дом — место появления, с высотой полёта у летающего.</summary>
        public MobSpawn WithHome()
        {
            return new MobSpawn(Feet, Yaw, PackId, true, IsLeader);
        }

        public MobSpawn WithLeader()
        {
            return new MobSpawn(Feet, Yaw, PackId, HasHome, true);
        }
    }
}
