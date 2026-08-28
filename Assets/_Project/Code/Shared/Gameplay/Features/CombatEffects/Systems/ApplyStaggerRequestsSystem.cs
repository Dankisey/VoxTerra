using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems
{
    /// <summary>Прерывает действие цели: сам урон действие не отменяет, отменяет только этот эффект.</summary>
    public sealed class ApplyStaggerRequestsSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ApplyStaggerRequestsSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.StaggerRequest)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            StaggerRequestComponent request = entity.staggerRequest;

            if (request.DurationTicks <= 0 || request.TargetNetworkId == 0u)
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.isDead || target.hasCombatActionState == false)
                return;

            uint tick = (uint)_game.simulationTick.Value;
            uint endsAtTick = tick + (uint)request.DurationTicks;
            uint previousEndsAtTick = target.hasStaggerUntilTick ? target.staggerUntilTick.Value : 0u;

            target.ReplaceStaggerUntilTick(math.max(previousEndsAtTick, endsAtTick));
            target.ReplaceCombatActionState(
                (ushort)CombatActionId.None,
                (byte)CombatActionPhase.Stagger,
                tick,
                endsAtTick,
                target.combatActionState.ActionStartedAtTick,
                target.combatActionState.ActionInstanceId,
                0,
                target.combatActionState.LockedYaw,
                target.combatActionState.ClaimedTick,
                target.combatActionState.RequestId);

            if (target.hasDodgeIFramesUntilTick)
                target.ReplaceDodgeIFramesUntilTick(0u);
        }
    }
}
