using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Где и как появляется существо: место, курс, стая и есть ли у него дом.</summary>
    /// <remarks>
    /// Лагерный моб или бродячий — условие спавна, а не вида (пользователь 2026-10-05): тот же волк
    /// бывает и тем, и другим. Поэтому дом задаёт тот, кто ставит существо, а не его вид.
    /// </remarks>
    public readonly struct MobSpawn
    {
        public const uint NO_PACK = 0u;

        /// <summary>Ступни на поверхности появления; полёт добавляет высоту вида.</summary>
        public readonly float3 Feet;

        /// <summary>Курс корпуса в радианах.</summary>
        public readonly float Yaw;

        /// <summary>Номер стаи; <see cref="NO_PACK"/> — существо само по себе.</summary>
        public readonly uint PackId;

        /// <summary>Привязано ли к месту появления: лагерное возвращается туда, бродячее — нет.</summary>
        public readonly bool HasHome;

        private MobSpawn(float3 feet, float yaw, uint packId, bool hasHome)
        {
            Feet = feet;
            Yaw = yaw;
            PackId = packId;
            HasHome = hasHome;
        }

        /// <summary>Бродячее существо без стаи.</summary>
        public static MobSpawn At(float3 feet, float yaw)
        {
            return new MobSpawn(feet, yaw, NO_PACK, false);
        }

        public MobSpawn WithPack(uint packId)
        {
            return new MobSpawn(Feet, Yaw, packId, HasHome);
        }

        /// <summary>Дом — место появления, с высотой полёта у летающего.</summary>
        public MobSpawn WithHome()
        {
            return new MobSpawn(Feet, Yaw, PackId, true);
        }
    }
}
