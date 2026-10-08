using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Куда целится стрелок: точка под перекрестием команды.</summary>
    /// <remarks>
    /// <b>Точка прицела игрока — луч из середины камеры</b> (пользователь, 2026-09-24): камера стоит у плеча
    /// и выше руки, и «лететь туда, куда смотрит камера» означало бы промах на её смещение.
    ///
    /// Любой снаряд вылетает прямо в точку прицела (<see cref="ProjectileLaunch"/>) и первые метры летит прямо
    /// (<see cref="ProjectileFall"/>). Навес и упреждение нужны тому, кто сам выбирает точку, — прицелу существа
    /// (<see cref="ProjectileArcAim"/>, <see cref="ProjectileLeadAim"/>).
    /// </remarks>
    public static class ProjectileAim
    {
        /// <summary>Точка под перекрестием этой команды: присланная клиентом или первый блок.</summary>
        /// <remarks>
        /// Одна на стрелу владельца, серверную и позу лука: все зовут её с одной и той же командой, поэтому
        /// и точка у них одна. Как её проверяют — <see cref="ClaimedAimPoint"/>.
        /// </remarks>
        public static float3 PointOf(
            IWorld world,
            CombatAimParams aim,
            float3 feet,
            InputCommand input,
            float maximumDistance
        )
        {
            float3 rayOrigin = CombatAimOrigin.Of(feet, aim, input);
            float3 rayDirection = LookDirection.Of(input.Yaw, input.Pitch);
            CombatAimRay ray = new CombatAimRay(rayOrigin, rayDirection);

            return ClaimedAimPoint.Resolve(world, ray, maximumDistance, input.AimPoint);
        }
    }
}
