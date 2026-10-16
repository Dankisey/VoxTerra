using System.Collections.Generic;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting
{
    /// <summary>Инфраструктура выбора целей одной системы; буферы поиска переиспользуются между вызовами.</summary>
    public sealed class CombatTargetingContext
    {
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;
        private readonly CombatTargetPicker _picker;
        private readonly AbilityAimPointFinder _aimPoints;
        private readonly AimedTargetFinder _aimedTargets;

        public CombatTargetingContext(GameContext game, IWorld world, CombatCatalog catalog, ICombatHistory history)
        {
            _game = game;
            _catalog = catalog;
            _history = history;
            _picker = new CombatTargetPicker(world);
            _aimPoints = new AbilityAimPointFinder(world, catalog);
            _aimedTargets = new AimedTargetFinder(game, world, catalog, history);
        }

        public GameContext Game => _game;

        public void FindAimPoint(in ActionFiring firing, float reach, ref AbilityTargetBuffer targets)
        {
            _aimPoints.Find(firing.Command, firing.SourceFeet, reach, ref targets);
        }

        public void FindAimedTarget(in ActionFiring firing, AimedTargetCombatTargetingData targeting, ref AbilityTargetBuffer targets)
        {
            _aimedTargets.Find(firing, targeting, ref targets);
        }

        /// <remarks>Источник остаётся в нынешнем месте, цели читаются в тике, который видел исполнитель.</remarks>
        public void Pick(CombatTargetQuery query, in ActionFiring firing, List<GameEntity> candidates, ref AbilityTargetBuffer targets)
        {
            float3 eye = CombatAimOrigin.EyeOf(firing.SourceFeet, firing.Action.LockedYaw, _catalog.Aim);
            CombatTargetQuery seen = query.SeenFrom(eye);
            uint serverTick = (uint)_game.simulationTick.Value;
            CombatTargetQuery historical = seen.WithPosesAt(_history, serverTick, firing.Tick);
            _picker.Pick(historical, candidates, ref targets);
        }
    }
}
