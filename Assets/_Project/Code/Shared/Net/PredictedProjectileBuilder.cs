using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.World;

namespace _Project.Code.Shared.Net
{
    /// <summary>Собирает владельцу стрелу, которую он видит до ответа сервера.</summary>
    /// <remarks>
    /// Переигрывание того же действия второй стрелы не даёт: ключ — номер запуска действия,
    /// и им же сервер потом подтверждает стрелу или отменяет её. Вылет считает тот же
    /// <see cref="ArrowLaunch"/>, что и у сервера, из той же команды, поэтому серверное
    /// сообщение не уводит стрелу на другую траекторию.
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
            ArrowLaunch launch = ArrowLaunch.Of(
                world,
                content.Aim,
                content.Bow,
                projectile,
                result.Movement.Position,
                body.Height,
                result.ActionClaimedTick,
                input
            );
            float lifetimeSeconds = projectile.LifetimeTicks * SimulationTime.TICK_DELTA;

            return new ProjectileVisualMessage(
                sourceNetworkId,
                predictionKey,
                projectile.Id,
                launch.Position,
                launch.Velocity,
                projectile.Gravity,
                lifetimeSeconds
            );
        }
    }
}
