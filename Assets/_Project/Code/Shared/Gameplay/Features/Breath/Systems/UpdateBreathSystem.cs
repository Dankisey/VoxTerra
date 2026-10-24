using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Breath;

namespace _Project.Code.Shared.Gameplay.Features.Breath.Systems
{
    public sealed class UpdateBreathSystem : IteratingSystem
    {
        private const uint NO_SOURCE = 0u;
        private const ushort NO_DEFINITION = 0;
        private const ushort NO_EFFECT = 0;
        private const ushort NO_DAMAGE_TYPE = 0;
        private const bool IS_INDIRECT = true;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly MovementSettings _movement;
        private readonly CombatCatalog _catalog;
        private readonly BreathRules _breathRules;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatEffectEmitter _combatEffectEmitter;

        public UpdateBreathSystem(Contexts contexts, IWorld world, MovementSettings movement, CombatCatalog catalog,
            BreathRules breathRulesDependency,
            CombatAimOrigin combatAimOriginDependency,
            CombatEffectEmitter combatEffectEmitterDependency
        )
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Breath, GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CombatStats, GameMatcher.Alive))
        {
            _breathRules = breathRulesDependency;
            _combatAimOrigin = combatAimOriginDependency;
            _combatEffectEmitter = combatEffectEmitterDependency;
            _game = contexts.game;
            _world = world;
            _movement = movement;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            SwimSettings swim = _movement.Swim;
            int maxTicks = _breathRules.MaxTicksOf(entity.combatStats.Value);

            if (swim == null || maxTicks <= 0)
                return;

            uint tick = (uint)_game.simulationTick.Value;
            BreathComponent breath = entity.breath;
            int ticksLeft = breath.TicksLeft;
            uint nextDrowningTick = breath.NextDrowningTick;

            if (IsUnderWater(entity))
            {
                bool isOutOfBreath = ticksLeft <= 0;

                if (isOutOfBreath && tick >= nextDrowningTick)
                {
                    Drown(entity, swim, tick);
                    nextDrowningTick = tick + (uint)swim.DrowningPeriodTicks;
                }

                if (isOutOfBreath == false)
                {
                    ticksLeft--;
                    nextDrowningTick = tick + (uint)swim.DrowningPeriodTicks;
                }
            }
            else
            {
                ticksLeft = math.min(ticksLeft + swim.BreathRecoveryPerTick, maxTicks);
            }

            ticksLeft = math.min(ticksLeft, maxTicks);
            bool hasChanged = ticksLeft != breath.TicksLeft || nextDrowningTick != breath.NextDrowningTick;

            if (hasChanged)
                entity.ReplaceBreath(ticksLeft, nextDrowningTick);
        }

        private bool IsUnderWater(GameEntity entity)
        {
            float yaw = entity.hasBodyYaw ? entity.bodyYaw.Value : 0f;
            float3 eye = _combatAimOrigin.EyeOf(entity.position.Value, yaw, _catalog.Aim);
            int3 eyeBlock = (int3)math.floor(eye);

            return _world.GetBlock(eyeBlock) == BlockType.Water;
        }

        private void Drown(GameEntity entity, SwimSettings swim, uint tick)
        {
            GameEntity request = _game.CreateEntity();

            request.AddDamageRequest(
                entity.networkId.Value,
                NO_SOURCE,
                swim.DrowningDamage,
                CombatSourceKind.Environment,
                NO_DEFINITION,
                NO_EFFECT,
                NO_DAMAGE_TYPE,
                tick,
                _combatEffectEmitter.NextBatchId(_game),
                IS_INDIRECT
            );
        }
    }
}
