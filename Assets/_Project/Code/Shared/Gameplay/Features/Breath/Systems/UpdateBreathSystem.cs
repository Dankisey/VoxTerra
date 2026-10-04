using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Breath.Systems
{
    /// <summary>Тратит дыхание, пока глаза под водой, восстанавливает над ней и топит того, у кого оно кончилось.</summary>
    /// <remarks>
    /// Утопление бьёт порциями, а не каждый тик, — раз в период, начиная через период после того, как запас
    /// кончился. Урон непрямой: невидимость и защиты, снимаемые атакой, он не трогает. Запас — стат: без стата
    /// тело под водой не задыхается. Компонент переписывается только при изменении — на суше с полным запасом
    /// зрителям ничего не едет.
    /// </remarks>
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

        public UpdateBreathSystem(Contexts contexts, IWorld world, MovementSettings movement, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Breath, GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CombatStats, GameMatcher.Alive))
        {
            _game = contexts.game;
            _world = world;
            _movement = movement;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            SwimSettings swim = _movement.Swim;
            int maxTicks = (int)math.round(entity.combatStats.Value.ValueOf(CombatStatKind.MaxBreath));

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

        /// <remarks>Под водой — глаза, а не ступни: плывущий у поверхности дышит.</remarks>
        private bool IsUnderWater(GameEntity entity)
        {
            float yaw = entity.hasBodyYaw ? entity.bodyYaw.Value : 0f;
            float3 eye = CombatAimOrigin.EyeOf(entity.position.Value, yaw, _catalog.Aim);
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
                CombatEffectEmitter.NextBatchId(_game),
                IS_INDIRECT
            );
        }
    }
}
