using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Gameplay.PlayerSimulation;

namespace _Project.Code.Client.Presentation.Combat.Death
{
    /// <summary>Мёртв ли боец глазами косметики.</summary>
    public static class CombatantDeathRules
    {
        /// <summary>Свой персонаж читает предсказанное состояние, чужой боец — зеркало сервера, хост — серверную сущность.</summary>
        public static bool IsDead(ICombatantView view, GameEntity combatant)
        {
            CharacterView character = view as CharacterView;
            PlayerSimulationState state = default(PlayerSimulationState);
            bool hasOwnState = character != null && character.IsOwner && character.TryGetSimulationState(out state);

            if (hasOwnState)
                return state.IsDead;

            return combatant != null && combatant.isEnabled && combatant.isDead;
        }
    }
}
