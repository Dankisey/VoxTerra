using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Разгоняет вниз тело персонажа, если оно не стоит на земле.
    /// </summary>
    /// <remarks>
    /// Арифметика падения лежит в <see cref="MovementStep"/>: те же строки выполняет
    /// предсказание на клиенте.
    ///
    /// <b>Группа требует <c>CapsuleShape</c>, то есть тело персонажа, а не просто скорость.</b>
    /// Без этого условия система ловила всё подряд, у чего есть скорость, — и первой в эту
    /// сеть попала стрела. Гравитацию ей задаёт своя <c>ProjectileDefinition</c>, и движение
    /// добавляло вторую поверх: стрела падала с ускорением 50 вместо 25 и втыкалась в землю
    /// вдвое раньше, чем показывал предсказанный визуал у стрелка. Соседние системы движения
    /// того же тела — опора и столкновение с вокселями — <c>CapsuleShape</c> требовали всегда;
    /// исключением была одна эта.
    /// </remarks>
    public sealed class ApplyGravitySystem : IteratingSystem
    {
        private readonly MovementSettings _settings;

        public ApplyGravitySystem(Contexts contexts, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Velocity, GameMatcher.CapsuleShape)
                .NoneOf(GameMatcher.Grounded, GameMatcher.PredictedMovement))
        {
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            entity.ReplaceVelocity(MovementStep.Fall(entity.velocity.Value, _settings));
        }
    }
}
