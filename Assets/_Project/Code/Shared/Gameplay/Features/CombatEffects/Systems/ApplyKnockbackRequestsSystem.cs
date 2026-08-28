using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems
{
    /// <summary>Складывает толчки тика в один отложенный импульс цели.</summary>
    /// <remarks>
    /// Скорость здесь не меняется напрямую: у предсказываемого игрока её каждый тик заново
    /// считает общий шаг по вводу, и записанный до него толчок был бы стёрт. Импульс копится
    /// в компоненте, а применяют его шаг владельца и система обычных сущностей.
    /// </remarks>
    public sealed class ApplyKnockbackRequestsSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ApplyKnockbackRequestsSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.KnockbackRequest)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            KnockbackRequestComponent request = entity.knockbackRequest;

            if (request.Force <= 0f || request.TargetNetworkId == 0u)
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.isDead)
                return;

            float3 impulse = request.Direction * request.Force;
            float3 pending = target.hasPendingImpulse ? target.pendingImpulse.Value : float3.zero;

            target.ReplacePendingImpulse(pending + impulse);
        }
    }
}
