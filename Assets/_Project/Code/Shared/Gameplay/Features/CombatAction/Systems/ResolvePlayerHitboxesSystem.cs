using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Systems
{
    /// <summary>Пишет игроку форму попадания по позе: в воде и на планере он лежит, иначе стоит.</summary>
    /// <remarks>
    /// Единственный владелец <c>BodyHitbox</c> игрока (существу его ставит фабрика из вида). Стоит после движения
    /// и до записи истории: история хранит форму того тика, в котором игрок так лежал. Лежачая форма — во весь
    /// рост тела вдоль курса, с его радиусом; высота оси — из настроек позы. Отзыв КП3 2026-10-05: капсула
    /// стояла, а тело в воде и на планере лежало.
    /// </remarks>
    public sealed class ResolvePlayerHitboxesSystem : IteratingSystem
    {
        private readonly MovementSettings _settings;

        public ResolvePlayerHitboxesSystem(Contexts contexts, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Player, GameMatcher.CapsuleShape))
        {
            _settings = settings;
        }

        protected override void Execute(GameEntity player)
        {
            BodyHitbox hitbox = HitboxOf(player);
            bool isSame = player.hasBodyHitbox && player.bodyHitbox.Value.Equals(hitbox);

            if (isSame == false)
                player.ReplaceBodyHitbox(hitbox);
        }

        private BodyHitbox HitboxOf(GameEntity player)
        {
            float radius = player.capsuleShape.Radius;
            float height = player.capsuleShape.Height;
            bool isGliding = player.hasGlide && player.glide.Value.IsOpen && _settings.Glide != null;
            bool isSwimming = player.isSwimming && _settings.Swim != null;

            if (isGliding == false && isSwimming == false)
                return BodyHitbox.Standing(radius, height);

            float length = math.max(0f, height - 2f * radius);
            float centerHeight = isGliding ? _settings.Glide.LyingHitboxCenterHeight : _settings.Swim.LyingHitboxCenterHeight;

            return BodyHitbox.Lying(radius, length, centerHeight);
        }
    }
}
