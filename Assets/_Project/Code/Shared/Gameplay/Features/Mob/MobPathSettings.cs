using _Project.Code.Shared.Navigation;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Как вид существа выбирает дорогу: куда он может пройти и чего избегает.</summary>
    /// <remarks>
    /// Отдельный ассет, а не поля вида: одни и те же правила годятся многим видам — все наземные звери
    /// обходят воду одинаково. Габариты и ступень берутся из вида: путь обязан совпадать с движением.
    /// </remarks>
    [CreateAssetMenu(fileName = "MobPathSettings", menuName = "CubePG/Mobs/Mob Path Settings")]
    public sealed class MobPathSettings : ScriptableObject
    {
        public const float DEFAULT_STEP_UP_COST = 0.5f;
        public const float DEFAULT_FALL_COST_PER_BLOCK = 0.5f;

        private const int DEFAULT_FALL_BLOCKS = 3;
        private const float DEFAULT_JUMP_COST = 2f;
        private const float DEFAULT_CLIMB_COST_PER_BLOCK = 2f;
        private const float DEFAULT_WATER_COST = 6f;
        private const float DEFAULT_WATER_EDGE_COST = 1f;

        [Header("What the creature can do")]
        [Tooltip("Deepest drop the creature walks off on purpose, in blocks. There is no fall damage, but a deep drop looks like a fall, not a step.")]
        [Min(0)] [SerializeField] private int _fallBlocks = DEFAULT_FALL_BLOCKS;

        [Tooltip("Longest jump across a gap, from the block it takes off from to the block it lands on, in blocks. Below 2 the creature does not jump. Keep it shorter than the real jump: the path does not work out the flight, and a jump that falls short reads naturally.")]
        [Min(0)] [SerializeField] private int _jumpBlocks;

        [Tooltip("Tallest wall the creature climbs, in blocks. Not above its step height means it does not climb.")]
        [Min(0)] [SerializeField] private int _climbBlocks;

        [Tooltip("Highest ledge the creature jumps onto from a standstill, in blocks. Not above its step height means it does not. Its jump speed must lift the feet above this with a margin.")]
        [Min(0)] [SerializeField] private int _jumpUpBlocks;

        [Header("What the creature prefers to avoid")]
        [Tooltip("Extra cost of walking up a ledge, in meters of flat walking.")]
        [Min(0f)] [SerializeField] private float _stepUpCost = DEFAULT_STEP_UP_COST;

        [Tooltip("Extra cost per block of a drop, in meters of flat walking.")]
        [Min(0f)] [SerializeField] private float _fallCostPerBlock = DEFAULT_FALL_COST_PER_BLOCK;

        [Tooltip("Extra cost of a jump, in meters of flat walking.")]
        [Min(0f)] [SerializeField] private float _jumpCost = DEFAULT_JUMP_COST;

        [Tooltip("Extra cost per block of climbing, in meters of flat walking.")]
        [Min(0f)] [SerializeField] private float _climbCostPerBlock = DEFAULT_CLIMB_COST_PER_BLOCK;

        [Tooltip("Extra cost of every block walked with the feet in water, in meters of flat walking. A negative value means the creature never enters water.")]
        [SerializeField] private float _waterCost = DEFAULT_WATER_COST;

        [Tooltip("Extra cost of every dry block right next to water, in meters of flat walking. A negative value means the creature keeps away from the shore.")]
        [SerializeField] private float _waterEdgeCost = DEFAULT_WATER_EDGE_COST;

        /// <summary>Задаёт сход, прыжок и вскарабкивание в блоках. Только для авторинга и тестов.</summary>
        public void ApplyMovesForAuthoring(int fallBlocks, int jumpBlocks, int climbBlocks)
        {
            _fallBlocks = fallBlocks;
            _jumpBlocks = jumpBlocks;
            _climbBlocks = climbBlocks;
        }

        /// <summary>Задаёт высоту прыжка на уступ в блоках. Только для авторинга и тестов.</summary>
        public void ApplyJumpUpBlocksForAuthoring(int jumpUpBlocks)
        {
            _jumpUpBlocks = jumpUpBlocks;
        }

        /// <summary>Задаёт все надбавки. Только для авторинга и тестов.</summary>
        public void ApplyCostsForAuthoring(PathCosts costs)
        {
            _stepUpCost = costs.StepUp;
            _fallCostPerBlock = costs.FallPerBlock;
            _jumpCost = costs.Jump;
            _climbCostPerBlock = costs.ClimbPerBlock;
            _waterCost = costs.Water;
            _waterEdgeCost = costs.WaterEdge;
        }

        /// <summary>Правила пути для тела с этими габаритами и ступенью.</summary>
        public PathAgent ToAgent(float radius, float height, float stepHeight)
        {
            return new PathAgent
            {
                Radius = radius,
                Height = height,
                StepBlocks = PathAgent.BlocksOf(stepHeight),
                FallBlocks = _fallBlocks,
                JumpBlocks = _jumpBlocks,
                ClimbBlocks = _climbBlocks,
                JumpUpBlocks = _jumpUpBlocks,
                Costs = new PathCosts
                {
                    StepUp = _stepUpCost,
                    FallPerBlock = _fallCostPerBlock,
                    Jump = _jumpCost,
                    ClimbPerBlock = _climbCostPerBlock,
                    Water = _waterCost,
                    WaterEdge = _waterEdgeCost
                }
            };
        }
    }
}
