using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Stats.Systems
{
    /// <summary>Снимает модификаторы, чей абсолютный тик окончания уже наступил.</summary>
    public sealed class ExpireStatModifiersSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ExpireStatModifiersSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.CombatStatModifiers)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            CombatStatModifierBuffer modifiers = entity.combatStatModifiers.Value;

            if (modifiers.Count == 0)
                return;

            if (modifiers.RemoveExpired((uint)_game.simulationTick.Value) == false)
                return;

            entity.ReplaceCombatStatModifiers(modifiers);
            entity.isCombatStatsDirty = true;
        }
    }
}
