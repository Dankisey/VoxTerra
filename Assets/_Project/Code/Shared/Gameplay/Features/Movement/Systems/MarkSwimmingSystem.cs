using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>Отмечает плывущих: вид умеет плавать, и воды над ступнями больше доли высоты тела.</summary>
    /// <remarks>
    /// Идёт после всех, кто двигает тело, как <see cref="MarkGroundedSystem"/>. Неплавающий вид
    /// флага не получает: в глубокой воде он идёт по дну. Игрока отмечает его шаг.
    /// </remarks>
    public sealed class MarkSwimmingSystem : IteratingSystem
    {
        private readonly IWorld _world;
        private readonly MovementSettings _settings;

        public MarkSwimmingSystem(Contexts contexts, IWorld world, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Swimmer, GameMatcher.Alive)
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
            _world = world;
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            float waterDepth = WaterDepth.Of(_world, entity.position.Value);
            bool isClimbing = entity.hasClimb && entity.climb.Value.Mode != ClimbMode.None;

            entity.isSwimming = isClimbing == false && SwimStep.IsSwimming(_settings.Swim, waterDepth, entity.capsuleShape.Height);
        }
    }
}
