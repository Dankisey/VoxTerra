using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.World;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Systems
{
    public sealed class AimMobRangedAttacksSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly ClearShotFinder _shots;
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly ProjectileArcAim _projectileArcAim;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;
        private readonly ProjectileLeadAim _projectileLeadAim;
        private readonly TeamRelation _teamRelation;
        private readonly VoxelRaycast _voxelRaycast;
        private readonly TrackedProjectileTargetingFinder _trackedProjectileTargetingFinder;

        public AimMobRangedAttacksSystem(Contexts contexts, IWorld world, CombatCatalog catalog, WorldSeed seed,
            BodyHitboxFinder bodyHitboxFinderDependency,
            CombatHitQuery combatHitQueryDependency,
            CombatInvulnerability combatInvulnerabilityDependency,
            LivingEntityFinder livingEntityFinderDependency,
            ProjectileArcAim projectileArcAimDependency,
            ProjectileLaunchPoint projectileLaunchPointDependency,
            ProjectileLeadAim projectileLeadAimDependency,
            TeamRelation teamRelationDependency,
            VoxelRaycast voxelRaycastDependency,
            TrackedProjectileTargetingFinder trackedProjectileTargetingFinderDependency
        )
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CombatActionState))
        {
            _trackedProjectileTargetingFinder = trackedProjectileTargetingFinderDependency;
            _bodyHitboxFinder = bodyHitboxFinderDependency;
            _combatHitQuery = combatHitQueryDependency;
            _combatInvulnerability = combatInvulnerabilityDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _projectileArcAim = projectileArcAimDependency;
            _projectileLaunchPoint = projectileLaunchPointDependency;
            _projectileLeadAim = projectileLeadAimDependency;
            _teamRelation = teamRelationDependency;
            _voxelRaycast = voxelRaycastDependency;
            _game = contexts.game;
            _catalog = catalog;
            _shots = new ClearShotFinder(contexts, world, catalog, seed,
                bodyHitboxFinderDependency: _bodyHitboxFinder,
                combatHitQueryDependency: _combatHitQuery,
                combatInvulnerabilityDependency: _combatInvulnerability,
                projectileArcAimDependency: _projectileArcAim,
                projectileLaunchPointDependency: _projectileLaunchPoint,
                projectileLeadAimDependency: _projectileLeadAim,
                teamRelationDependency: _teamRelation,
                voxelRaycastDependency: _voxelRaycast
            );
        }

        protected override void Execute(GameEntity mob)
        {
            CombatActionState action = mob.combatActionState.Value;
            CombatActionDefinition definition = _catalog.Definitions.ActionById(action.DefinitionId);
            TrackedProjectileCombatTargetingData targeting = _trackedProjectileTargetingFinder.TargetingOf(definition);

            if (targeting == null || mob.isDead)
            {
                RemoveAim(mob);

                return;
            }

            uint tick = (uint)_game.simulationTick.Value;
            bool isDrawing = action.PhaseIndex == (byte)CombatActionPhase.Windup;
            bool isReleaseTick = action.PhaseIndex == (byte)CombatActionPhase.Active && action.PhaseStartedAtTick == tick;

            GameEntity target = mob.hasCombatActionTarget ? _livingEntityFinder.Find(_game, mob.combatActionTarget.Value) : null;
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

            if (shot.IsBlockedByNonEnemy)
            {
                RemoveAim(mob);

                return;
            }

            mob.ReplaceMobAimPoint(shot.AimPoint, mob.combatActionTarget.Value);
        }

        private void RemoveAim(GameEntity mob)
        {
            if (mob.hasMobAimPoint)
                mob.RemoveMobAimPoint();
        }
    }
}
