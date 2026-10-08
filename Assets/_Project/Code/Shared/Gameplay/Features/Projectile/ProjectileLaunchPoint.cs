using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Откуда вылетает снаряд относительно тела того, кто его выпустил.</summary>
    /// <remarks>
    /// Одно правило на всех стрелков — игрока, существо, предсказание владельца и позу: грудь плюс
    /// смещение снаряда (<see cref="ProjectileDefinition.LaunchOffset"/>) в осях прицела. Чистая формула
    /// без состояния, общая для систем, шага владельца и косметики, поэтому статическая.
    /// </remarks>
    public static class ProjectileLaunchPoint
    {
        private const float CHEST_HEIGHT_SHARE = 0.65f;
        private const float MIN_OFFSET_LENGTH = 0.0001f;

        private static readonly float3 _forward = new float3(0f, 0f, 1f);
        private static readonly float3 _right = new float3(1f, 0f, 0f);

        public static float3 AtChestOf(float3 feet, float bodyHeight)
        {
            return feet + new float3(0f, bodyHeight * CHEST_HEIGHT_SHARE, 0f);
        }

        /// <summary>Грудь плюс смещение снаряда, повёрнутое за направлением <paramref name="aimForward"/>.</summary>
        /// <remarks>
        /// <b>Из-за угла не стреляют.</b> Если путь от груди к стороне лука перекрыт блоком — стрелок прижался
        /// к стене боком, — снаряд выходит из груди: иначе он родился бы по ту сторону стены.
        /// Смещение масштабируется ростом формы так же, как арматура (<see cref="CharacterRigConstants.ScaleFor"/>):
        /// у гоблина и лук, и кисти меньше.
        /// </remarks>
        public static float3 Of(IWorld world, ProjectileDefinition projectile, float3 feet, float bodyHeight, float3 aimForward)
        {
            float3 chest = AtChestOf(feet, bodyHeight);
            float3 offset = OffsetOf(projectile, bodyHeight, aimForward);
            float length = math.length(offset);
            bool hasNoOffset = length <= MIN_OFFSET_LENGTH;

            if (hasNoOffset)
                return chest;

            bool isBehindABlock = VoxelRaycast.TryFirstSolid(world, chest, offset, length, out _);

            return isBehindABlock ? chest : chest + offset;
        }

        /// <remarks>
        /// Оси: вперёд — направление прицела, вправо — горизонталь поперёк него, вверх — их общий перпендикуляр.
        /// Так смещение наклоняется вместе с луком, а не остаётся горизонтальным при выстреле вверх.
        /// </remarks>
        private static float3 OffsetOf(ProjectileDefinition projectile, float bodyHeight, float3 aimForward)
        {
            float3 local = projectile.LaunchOffset * CharacterRigConstants.ScaleFor(bodyHeight);
            float3 forward = math.normalizesafe(aimForward, _forward);
            float3 right = math.normalizesafe(math.cross(math.up(), forward), _right);
            float3 up = math.cross(forward, right);

            return right * local.x + up * local.y + forward * local.z;
        }
    }
}
