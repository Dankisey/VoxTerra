using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems
{
    public sealed class CheckMobShotLinesSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly MobSettings _settings;
        private readonly ClearShotFinder _shots;
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly MobAttackStarter _mobAttackStarter;
        private readonly PackAttackPermissionRules _packAttackPermissionRules;
        private readonly ProjectileArcAim _projectileArcAim;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;
        private readonly ProjectileLeadAim _projectileLeadAim;
        private readonly TeamRelation _teamRelation;
        private readonly VoxelRaycast _voxelRaycast;
        private readonly TrackedProjectileTargetingFinder _trackedProjectileTargetingFinder;

        public CheckMobShotLinesSystem(Contexts contexts, IWorld world, MobSettings settings, CombatCatalog catalog, WorldSeed seed,
            BodyHitboxFinder bodyHitboxFinderDependency,
            CombatHitQuery combatHitQueryDependency,
            CombatInvulnerability combatInvulnerabilityDependency,
            LivingEntityFinder livingEntityFinderDependency,
            MobAttackStarter mobAttackStarterDependency,
            PackAttackPermissionRules packAttackPermissionRulesDependency,
            ProjectileArcAim projectileArcAimDependency,
            ProjectileLaunchPoint projectileLaunchPointDependency,
            ProjectileLeadAim projectileLeadAimDependency,
            TeamRelation teamRelationDependency,
            VoxelRaycast voxelRaycastDependency,
            TrackedProjectileTargetingFinder trackedProjectileTargetingFinderDependency
        )
            : base(contexts.game, GameMatcher.AllOf(
                    GameMatcher.Mob,
                    GameMatcher.NetworkId,
                    GameMatcher.MobSpeciesId,
                    GameMatcher.MobBehaviourState,
                    GameMatcher.Position
                )
            )
        {
            _trackedProjectileTargetingFinder = trackedProjectileTargetingFinderDependency;
            _bodyHitboxFinder = bodyHitboxFinderDependency;
            _combatHitQuery = combatHitQueryDependency;
            _combatInvulnerability = combatInvulnerabilityDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _mobAttackStarter = mobAttackStarterDependency;
            _packAttackPermissionRules = packAttackPermissionRulesDependency;
            _projectileArcAim = projectileArcAimDependency;
            _projectileLaunchPoint = projectileLaunchPointDependency;
            _projectileLeadAim = projectileLeadAimDependency;
            _teamRelation = teamRelationDependency;
            _voxelRaycast = voxelRaycastDependency;
            _game = contexts.game;
            _settings = settings;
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
            uint tick = (uint)_game.simulationTick.Value;
            bool isDue = tick >= mob.mobBehaviourState.NextDecisionTick;

            if (isDue == false)
                return;

            MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);
            CombatActionDefinition shotAction = FirstShotOf(species);
            TrackedProjectileCombatTargetingData targeting = _trackedProjectileTargetingFinder.TargetingOf(shotAction);
            GameEntity seen = mob.hasMobSight ? _livingEntityFinder.Find(_game, mob.mobSight.NetworkId) : null;
            bool hasShot = mob.isDead == false && targeting?.Projectile != null && seen != null && seen.hasPosition;
            bool isReadyToShoot = hasShot && _mobAttackStarter.CanStart(mob, shotAction) && _packAttackPermissionRules.HasPermission(mob);

            if (isReadyToShoot == false || IsWithinReach(mob, seen, species) == false)
            {
                Unblock(mob);

                return;
            }

            MobShot shot = _shots.Find(mob, seen, targeting, tick);

            if (shot.IsBlockedByNonEnemy)
                mob.ReplaceMobShotBlockedByNonEnemy(shot.StepAside);
            else
                Unblock(mob);
        }

        private bool IsWithinReach(GameEntity mob, GameEntity target, MobSpeciesDefinition species)
        {
            float reach = species.AttackReach;
            float2 flatOffset = target.position.Value.xz - mob.position.Value.xz;

            return math.lengthsq(flatOffset) <= reach * reach;
        }

        private CombatActionDefinition FirstShotOf(MobSpeciesDefinition species)
        {
            if (species == null)
                return null;

            foreach (MobAttackOption option in species.Attacks)
            {
                if (option != null && _trackedProjectileTargetingFinder.TargetingOf(option.Action) != null)
                    return option.Action;
            }

            return null;
        }

        private void Unblock(GameEntity mob)
        {
            if (mob.hasMobShotBlockedByNonEnemy)
                mob.RemoveMobShotBlockedByNonEnemy();
        }
    }
}
