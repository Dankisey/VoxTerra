using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net
{
    /// <summary>Собирает владельцу стрелу, которую он видит до ответа сервера.</summary>
    /// <remarks>
    /// Переигрывание того же действия второй стрелы не даёт: ключ — номер запуска действия,
    /// и им же сервер потом подтверждает стрелу или отменяет её.
    /// </remarks>
    internal sealed class PredictedProjectileBuilder
    {

        private uint _lastPredictionKey;
        private bool _hasBuiltAny;

        public bool TryBuild(
            PlayerSimulationState result,
            InputCommand input,
            IWorld world,
            BridgeCombatContent content,
            MovementBody body,
            uint sourceNetworkId,
            out ProjectileVisualMessage message
        )
        {
            message = default(ProjectileVisualMessage);

            bool isBowRelease = result.ActionId == (ushort)CombatActionId.Bow
                && result.ActionPhaseIndex == (byte)CombatActionPhase.Release;
            bool hasBowContent = content.Projectile != null && content.Bow != null;

            if (isBowRelease == false || hasBowContent == false)
                return false;

            uint predictionKey = result.ActionInstanceId;
            bool isAlreadyBuilt = _hasBuiltAny && _lastPredictionKey == predictionKey;

            if (isAlreadyBuilt)
                return false;

            message = Build(result, input, world, content, body, sourceNetworkId, predictionKey);
            _lastPredictionKey = predictionKey;
            _hasBuiltAny = true;

            return true;
        }

        private static ProjectileVisualMessage Build(
            PlayerSimulationState result,
            InputCommand input,
            IWorld world,
            BridgeCombatContent content,
            MovementBody body,
            uint sourceNetworkId,
            uint predictionKey
        )
        {
            ProjectileDefinition projectile = content.Projectile;

            float speed = BowMath.Speed(content.Bow, result.ActionClaimedTick, input.ClaimedTick);
            float3 position = ProjectileLaunchPoint.AtChestOf(result.Movement.Position, body.Height);
            float lifetimeSeconds = projectile.LifetimeTicks * SimulationTime.TICK_DELTA;
            float maximumDistance = speed * lifetimeSeconds;
            float sightDistance = ProjectileAim.SightDistance(speed, projectile.Gravity, maximumDistance);
            float3 aimPoint = ProjectileAim.PointOf(world, content.Aim, result.Movement.Position, input, sightDistance);
            float3 velocity = ProjectileAim.VelocityToward(position, aimPoint, speed, projectile.Gravity);

            return new ProjectileVisualMessage(
                sourceNetworkId,
                predictionKey,
                projectile.Id,
                position,
                velocity,
                projectile.Gravity,
                lifetimeSeconds
            );
        }
    }
}
