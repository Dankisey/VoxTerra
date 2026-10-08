using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Randomness;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Systems
{
    /// <summary>Обновляет прицел стрелка при натяжении, затем сохраняет точку выпущенной стрелы.</summary>
    /// <remarks>
    /// После движения, до инструкций: выпуск и поза лука используют одну реплицируемую точку.
    /// Снаряд вылетает прямо в неё, поэтому весь ум выстрела живёт здесь: точка на теле, упреждение
    /// (<see cref="ProjectileLeadAim"/>) и подъём на дугу (<see cref="ProjectileArcAim"/>).
    /// </remarks>
    public sealed class AimMobRangedAttacksSystem : IteratingSystem
    {
        private const float FRACTION_SPAN = 2f;
        private const float FRACTION_CENTER = 1f;
        private const int ZONE_ROLL = 0;
        private const int HORIZONTAL_ROLL = 1;
        private const int VERTICAL_ROLL = 2;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly WorldSeed _seed;

        public AimMobRangedAttacksSystem(Contexts contexts, IWorld world, CombatCatalog catalog, WorldSeed seed)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CombatActionState))
        {
            _game = contexts.game;
            _world = world;
            _catalog = catalog;
            _seed = seed;
        }

        protected override void Execute(GameEntity mob)
        {
            CombatActionState action = mob.combatActionState.Value;
            CombatActionDefinition definition = _catalog.Definitions.ActionById(action.DefinitionId);
            TrackedProjectileCombatTargetingData targeting = FindTargeting(definition);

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

            float3 bodyPoint = BodyPointOf(mob, target, targeting, action.ActionStartedAtTick);
            float3 lead = ProjectileLeadAim.PointFrom(_world, mob, target, targeting, bodyPoint);
            float height = mob.hasCapsuleShape ? mob.capsuleShape.Height : 0f;
            float3 aimPoint = ProjectileArcAim.PointFor(_world, targeting.Projectile, mob.position.Value, height, lead);
            mob.ReplaceMobAimPoint(aimPoint, mob.combatActionTarget.Value);
        }

        /// <remarks>
        /// Голова или торс и сдвиг в долях коробки выбираются один раз на выстрел: ключ — стрелок и начало действия,
        /// поэтому прицел не дрожит при натяжении, а точка едет вместе с телом цели.
        /// </remarks>
        private float3 BodyPointOf(GameEntity mob, GameEntity target, TrackedProjectileCombatTargetingData targeting, uint shotTick)
        {
            RandomKey key = RandomKey.Of(RandomStream.RangedAim, _seed.Value)
                .WithSubject(mob.networkId.Value).WithTick(shotTick);
            bool isHeadShot = DeterministicRandom.Fraction(key.WithRoll(ZONE_ROLL)) < targeting.HeadAimChance;
            byte zone = isHeadShot ? BodyHitbox.HEAD_ZONE : BodyHitbox.TORSO_ZONE;
            float across = SignedFraction(key.WithRoll(HORIZONTAL_ROLL)) * targeting.AimOffsetShare;
            float up = SignedFraction(key.WithRoll(VERTICAL_ROLL)) * targeting.AimOffsetShare;
            BodyHitbox hitbox = BodyHitboxFinder.Of(target);
            quaternion rotation = target.hasRotation ? target.rotation.Value : quaternion.identity;

            return hitbox.PointIn(zone, target.position.Value, rotation, new float2(across, up));
        }

        private static float SignedFraction(RandomKey key)
        {
            return DeterministicRandom.Fraction(key) * FRACTION_SPAN - FRACTION_CENTER;
        }

        private static TrackedProjectileCombatTargetingData FindTargeting(CombatActionDefinition definition)
        {
            if (definition == null)
                return null;

            foreach (ActionInstructionData instruction in definition.Instructions)
            {
                if (instruction?.Targeting is TrackedProjectileCombatTargetingData tracked)
                    return tracked;
            }

            return null;
        }

        private static void RemoveAim(GameEntity mob)
        {
            if (mob.hasMobAimPoint)
                mob.RemoveMobAimPoint();
        }
    }
}
