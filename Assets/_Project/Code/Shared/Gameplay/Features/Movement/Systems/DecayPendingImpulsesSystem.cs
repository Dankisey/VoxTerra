using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>Гасит толчок после движения тика: на земле и в воде горизонталь убывает, вертикаль отрабатывает один раз.</summary>
    /// <remarks>
    /// То же правило, что в шаге игрока (<see cref="MovementStep.ImpulseKeptAfterTick"/>), для тех, кого двигают системы, —
    /// мобов. Стоит после отметки опоры и воды: убывание зависит от того, на чём тело стоит после шага.
    /// Предсказываемых игроков пропускает: их толчок ведёт шаг владельца.
    /// </remarks>
    public sealed class DecayPendingImpulsesSystem : IteratingSystem
    {
        private readonly MovementSettings _settings;

        public DecayPendingImpulsesSystem(Contexts contexts, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.PendingImpulse).NoneOf(GameMatcher.PredictedMovement))
        {
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            bool isHeld = entity.isGrounded || entity.isSwimming;

            entity.ReplacePendingImpulse(MovementStep.ImpulseKeptAfterTick(entity.pendingImpulse.Value, isHeld, _settings));
        }
    }
}
