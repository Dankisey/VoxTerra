using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems
{
    /// <summary>Проверяет у стрелков, которым пора решать, не закрывает ли свой линию огня к видимому врагу.</summary>
    /// <remarks>
    /// После зрения, до решения: мозг читает готовый факт и шагает вбок вместо выстрела. Проверяет тот же
    /// <see cref="ClearShotFinder"/>, что и прицел при натяжении, с тиком решения: если атака начнётся в этом тике,
    /// её случайная точка на теле та же. Единственный владелец <c>MobShotBlocked</c>.
    /// Стрелка, который сейчас всё равно не выстрелит — занят, без разрешения стаи, цель дальше атаки, —
    /// не проверяет: поиск по нескольким точкам тела — самое дорогое в решении стрелка.
    /// </remarks>
    public sealed class CheckMobShotLinesSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly MobSettings _settings;
        private readonly ClearShotFinder _shots;

        public CheckMobShotLinesSystem(Contexts contexts, IWorld world, MobSettings settings, CombatCatalog catalog, WorldSeed seed)
            : base(contexts.game, GameMatcher.AllOf(
                    GameMatcher.Mob,
                    GameMatcher.NetworkId,
                    GameMatcher.MobSpeciesId,
                    GameMatcher.MobBehaviourState,
                    GameMatcher.Position
                )
            )
        {
            _game = contexts.game;
            _settings = settings;
            _shots = new ClearShotFinder(contexts, world, catalog, seed);
        }

        protected override void Execute(GameEntity mob)
        {
            uint tick = (uint)_game.simulationTick.Value;
            bool isDue = tick >= mob.mobBehaviourState.NextDecisionTick;

            if (isDue == false)
                return;

            MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);
            TrackedProjectileCombatTargetingData targeting = ClearShotFinder.TargetingOf(species?.Attack);
            GameEntity seen = mob.hasMobSight ? LivingEntityFinder.Find(_game, mob.mobSight.NetworkId) : null;
            bool hasShot = mob.isDead == false && targeting?.Projectile != null && seen != null && seen.hasPosition;
            bool isReadyToShoot = hasShot && MobAttackStarter.CanStart(mob, species.Attack) && PackAttackPermissionRules.HasPermission(mob);

            if (isReadyToShoot == false || IsWithinReach(mob, seen, species) == false)
            {
                Unblock(mob);

                return;
            }

            MobShot shot = _shots.Find(mob, seen, targeting, tick);

            if (shot.IsBlockedByFriend)
                mob.ReplaceMobShotBlocked(shot.StepAside);
            else
                Unblock(mob);
        }

        private static bool IsWithinReach(GameEntity mob, GameEntity target, MobSpeciesDefinition species)
        {
            float reach = species.Behaviour != null ? species.Behaviour.AttackReach : 0f;
            float2 flatOffset = target.position.Value.xz - mob.position.Value.xz;

            return math.lengthsq(flatOffset) <= reach * reach;
        }

        private static void Unblock(GameEntity mob)
        {
            if (mob.hasMobShotBlocked)
                mob.RemoveMobShotBlocked();
        }
    }
}
