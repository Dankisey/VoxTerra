using System.Collections.Generic;
using _Project.Code.Shared.Navigation;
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

        [Tooltip("Every kind of creature that exists this session. A kind missing from the list does not exist for the game.")]
        [SerializeField] private List<MobSpeciesDefinition> _species = new List<MobSpeciesDefinition>();

        [Tooltip("How long a dead creature stays in the world before it disappears for everybody, in ticks. 30 ticks are one second.")]
        [Min(0)] [SerializeField] private int _corpseTicks = DEFAULT_CORPSE_TICKS;

        [Header("Debug")]
        [Tooltip("How far in front of the player the debug key puts a new creature, in meters.")]
        [Min(1f)] [SerializeField] private float _debugSpawnDistance = DEFAULT_DEBUG_SPAWN_DISTANCE;

        public IReadOnlyList<MobSpeciesDefinition> Species => _species;

        /// <summary>Сколько тиков мёртвое существо лежит, прежде чем сервер его уберёт.</summary>
        public int CorpseTicks => _corpseTicks;

        public float DebugSpawnDistance => _debugSpawnDistance;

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

        /// <summary>Правила пути всех видов, у которых они заданы: по ним граф заводит кэш телосложений.</summary>
        public List<PathAgent> PathAgents()
        {
            List<PathAgent> agents = new List<PathAgent>();

            foreach (MobSpeciesDefinition species in _species)
            {
                if (species != null && species.PathSettings != null)
                    agents.Add(species.ToPathAgent());
            }

            return agents;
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
