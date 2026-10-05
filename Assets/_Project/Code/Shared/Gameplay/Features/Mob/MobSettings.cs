using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Какие существа есть в сессии и как долго лежит мёртвое.</summary>
    /// <remarks>Читает сервер; клиенту из этих чисел нужен только номер вида, и он едет полем моста.</remarks>
    [CreateAssetMenu(fileName = "MobSettings", menuName = "CubePG/Mobs/Mob Settings")]
    public sealed class MobSettings : ScriptableObject
    {
        private const int DEFAULT_CORPSE_TICKS = 60;
        private const float DEFAULT_DEBUG_SPAWN_DISTANCE = 6f;
        private const float DEFAULT_REPATH_DISTANCE = 1.5f;
        private const int DEFAULT_REPATH_TICKS = 10;
        private const int DEFAULT_STUCK_TICKS = 30;
        private const float DEFAULT_STUCK_DISTANCE = 0.3f;

        [Tooltip("Every kind of creature that exists this session. A kind missing from the list does not exist for the game.")]
        [SerializeField] private List<MobSpeciesDefinition> _species = new List<MobSpeciesDefinition>();

        [Tooltip("How long a dead creature stays in the world before it disappears for everybody, in ticks. 30 ticks are one second.")]
        [Min(0)] [SerializeField] private int _corpseTicks = DEFAULT_CORPSE_TICKS;

        [Header("Following paths")]
        [Tooltip("How far the goal may move away from the end of the current path before the creature asks for a new one, in meters.")]
        [Min(0.1f)] [SerializeField] private float _repathDistance = DEFAULT_REPATH_DISTANCE;

        [Tooltip("Shortest time between two path requests of one creature, in ticks. 30 ticks are one second. A path search is the most expensive thing a creature does.")]
        [Min(1)] [SerializeField] private int _repathTicks = DEFAULT_REPATH_TICKS;

        [Tooltip("A creature that wants to move but got less than Stuck Distance farther in this many ticks counts as stuck and asks for a new path.")]
        [Min(1)] [SerializeField] private int _stuckTicks = DEFAULT_STUCK_TICKS;

        [Tooltip("How far a moving creature has to get within Stuck Ticks not to count as stuck, in meters.")]
        [Min(0f)] [SerializeField] private float _stuckDistance = DEFAULT_STUCK_DISTANCE;

        [Header("Debug")]
        [Tooltip("How far in front of the player the debug key puts a new creature, in meters.")]
        [Min(1f)] [SerializeField] private float _debugSpawnDistance = DEFAULT_DEBUG_SPAWN_DISTANCE;

        public IReadOnlyList<MobSpeciesDefinition> Species => _species;

        /// <summary>Сколько тиков мёртвое существо лежит, прежде чем сервер его уберёт.</summary>
        public int CorpseTicks => _corpseTicks;

        public float DebugSpawnDistance => _debugSpawnDistance;
        public float RepathDistance => _repathDistance;
        public int RepathTicks => _repathTicks;
        public int StuckTicks => _stuckTicks;
        public float StuckDistance => _stuckDistance;

        /// <summary>Вид под этим номером, или null, если такого нет.</summary>
        public MobSpeciesDefinition SpeciesById(ushort id)
        {
            foreach (MobSpeciesDefinition species in _species)
            {
                if (species != null && species.Id == id)
                    return species;
            }

            return null;
        }

        /// <summary>Добавляет вид в список, если его там ещё нет. Только для авторинга и тестов.</summary>
        public void AddSpeciesForAuthoring(MobSpeciesDefinition species)
        {
            if (species != null && _species.Contains(species) == false)
                _species.Add(species);
        }

        /// <summary>Задаёт срок, который лежит мёртвое существо. Только для тестов.</summary>
        public void SetCorpseTicksForAuthoring(int corpseTicks)
        {
            _corpseTicks = corpseTicks;
        }
    }
}
