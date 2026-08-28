using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems
{
    /// <summary>Добавляет накопленный импульс к скорости обычных сущностей.</summary>
    /// <remarks>
    /// Предсказываемых игроков система намеренно пропускает: их импульс применяет тот же
    /// чистый шаг, который считает движение, иначе сервер и клиент разошлись бы на один тик.
    /// </remarks>
    public sealed class ApplyPendingImpulsesSystem : IteratingSystem
    {
        public ApplyPendingImpulsesSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.PendingImpulse, GameMatcher.Velocity)
                .NoneOf(GameMatcher.PredictedMovement))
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
