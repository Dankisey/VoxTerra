using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.World;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Systems
{
    /// <remarks>
    /// Линию огня проверяет только тик выпуска: при натяжении точка нужна позе, а поиск по точкам тела дорог.
    /// Если на выпуске своим закрыты все точки, точка снимается, и снаряд без неё не рождается.
    /// </remarks>
    public sealed class AimMobRangedAttacksSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly ClearShotFinder _shots;

        public AimMobRangedAttacksSystem(Contexts contexts, IWorld world, CombatCatalog catalog, WorldSeed seed)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CombatActionState))
        {
            _game = contexts.game;
            _catalog = catalog;
            _shots = new ClearShotFinder(contexts, world, catalog, seed);
        }

        protected override void Execute(GameEntity mob)
        {
            CombatActionState action = mob.combatActionState.Value;
            CombatActionDefinition definition = _catalog.Definitions.ActionById(action.DefinitionId);
            TrackedProjectileCombatTargetingData targeting = ClearShotFinder.TargetingOf(definition);

            if (targeting == null || mob.isDead)
            {
                RemoveAim(mob);

                return;
            }

            uint tick = (uint)_game.simulationTick.Value;
            bool isDrawing = action.PhaseIndex == (byte)CombatActionPhase.Windup;
            bool isReleaseTick = action.PhaseIndex == (byte)CombatActionPhase.Active && action.PhaseStartedAtTick == tick;

            GameEntity target = mob.hasCombatActionTarget ? LivingEntityFinder.Find(_game, mob.combatActionTarget.Value) : null;
            bool canAim = target != null && target.hasPosition && targeting.Projectile != null;

            if (canAim == false)
            {
                RemoveAim(mob);

                return;
            }

            if (isDrawing == false && isReleaseTick == false)
                return;

            uint shotTick = action.ActionStartedAtTick;

            if (isDrawing)
            {
                mob.ReplaceMobAimPoint(_shots.RandomAimOf(mob, target, targeting, shotTick), mob.combatActionTarget.Value);

                return;
            }

            MobShot shot = _shots.Find(mob, target, targeting, shotTick);

            if (shot.IsBlockedByFriend)
            {
                RemoveAim(mob);

                return;
            }

            mob.ReplaceMobAimPoint(shot.AimPoint, mob.combatActionTarget.Value);
        }

        private static void RemoveAim(GameEntity mob)
        {
            if (mob.hasMobAimPoint)
                mob.RemoveMobAimPoint();
        }
    }
}
