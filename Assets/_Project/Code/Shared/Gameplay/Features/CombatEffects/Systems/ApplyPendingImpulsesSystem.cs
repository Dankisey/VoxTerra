using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems
{
    /// <remarks>Предсказываемых игроков пропускает: их импульс применяет шаг владельца.</remarks>
    public sealed class ApplyPendingImpulsesSystem : IteratingSystem
    {
        public ApplyPendingImpulsesSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.PendingImpulse, GameMatcher.Velocity)
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
        }

        protected override void Execute(GameEntity entity)
        {
            float3 impulse = entity.pendingImpulse.Value;

            if (math.lengthsq(impulse) > math.EPSILON)
                entity.ReplaceVelocity(entity.velocity.Value + impulse);

            entity.ReplacePendingImpulse(float3.zero);
        }
    }
}
