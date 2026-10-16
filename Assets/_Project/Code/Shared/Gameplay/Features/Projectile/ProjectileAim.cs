using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Куда целится стрелок: точка под перекрестием команды.</summary>
    public static class ProjectileAim
    {
        /// <summary>Точка под перекрестием этой команды: присланная клиентом или первый блок.</summary>
        /// <remarks>Одна на стрелу владельца, серверную и позу лука: все зовут её с одной и той же командой.</remarks>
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
