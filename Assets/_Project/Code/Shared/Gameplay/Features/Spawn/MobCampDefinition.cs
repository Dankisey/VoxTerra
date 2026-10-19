using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    /// <summary>Кто живёт в лагере: строки мест, необязательный вожак и общий бюджет очереди атаки.</summary>
    /// <remarks>Мир выбирает состав по весу, а не вид: лагерь одного вида — состав из одной строки.</remarks>
    [CreateAssetMenu(fileName = "MobCamp", menuName = "CubePG/Mobs/Mob Camp")]
    public sealed class MobCampDefinition : ScriptableObject
    {
        private const int DEFAULT_WEIGHT = 1;
        private const int DEFAULT_ATTACK_BUDGET = 3;
        private const float DEFAULT_LEADER_CHANCE = 1f;

        [Tooltip("How often the world picks this camp compared to the other camps. Zero: never.")]
        [Min(0)] [SerializeField] private int _weight = DEFAULT_WEIGHT;

        [Tooltip("Places in the shared attack queue of the camp. Every member takes as many places as its kind costs (Pack Turn Cost) while it approaches and attacks.")]
        [Min(1)] [SerializeField] private int _attackBudget = DEFAULT_ATTACK_BUDGET;

        [Tooltip("Lines of the camp. Each line rolls its own count and every place in it picks its own kind.")]
        [SerializeField] private List<MobCampGroup> _groups = new List<MobCampGroup>();

        [Header("Leader")]
        [Tooltip("Optional leader of the camp. It takes attack turns before the others and takes over turns whose attack has not started yet. Empty: no leader.")]
        [SerializeField] private MobSpeciesDefinition _leader;

        [Tooltip("Chance that a camp of this kind has its leader, from 0 to 1.")]
        [Range(0f, 1f)] [SerializeField] private float _leaderChance = DEFAULT_LEADER_CHANCE;

        public int Weight => _weight;
        public int AttackBudget => _attackBudget;
        public IReadOnlyList<MobCampGroup> Groups => _groups;
        public MobSpeciesDefinition Leader => _leader;
        public float LeaderChance => _leaderChance;
        public bool CanHaveLeader => _leader != null && _leaderChance > 0f;

        public static MobCampDefinition Create(params MobCampGroup[] groups)
        {
            MobCampDefinition camp = CreateInstance<MobCampDefinition>();
            camp._groups = new List<MobCampGroup>(groups);

            return camp;
        }

        public MobCampDefinition WithWeight(int weight)
        {
            _weight = weight;

            return this;
        }

        public MobCampDefinition WithAttackBudget(int attackBudget)
        {
            _attackBudget = attackBudget;

            return this;
        }

        public MobCampDefinition WithLeader(MobSpeciesDefinition leader, float leaderChance)
        {
            _leader = leader;
            _leaderChance = leaderChance;

            return this;
        }
    }
}
