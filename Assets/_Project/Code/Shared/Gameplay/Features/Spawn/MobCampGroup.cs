using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    /// <summary>Строка состава лагеря: сколько мест и кем каждое из них может оказаться.</summary>
    [Serializable]
    public sealed class MobCampGroup
    {
        private const int DEFAULT_COUNT = 6;

        [Tooltip("Fewest creatures this line puts in the camp.")]
        [Min(0)] [SerializeField] private int _minCount = DEFAULT_COUNT;

        [Tooltip("Most creatures this line puts in the camp, inclusive.")]
        [Min(0)] [SerializeField] private int _maxCount = DEFAULT_COUNT;

        [Tooltip("Kinds each place of this line picks from, on its own. Two kinds of weight 1 give about half of each.")]
        [SerializeField] private List<MobSpeciesChance> _species = new List<MobSpeciesChance>();

        public int MinCount => _minCount;
        public int MaxCount => _maxCount;
        public IReadOnlyList<MobSpeciesChance> Species => _species;

        public static MobCampGroup Create(int minCount, int maxCount, params MobSpeciesChance[] species)
        {
            MobCampGroup group = new MobCampGroup();
            group._minCount = minCount;
            group._maxCount = maxCount;
            group._species = new List<MobSpeciesChance>(species);

            return group;
        }

        /// <remarks>Вид, который уже есть в строке, не добавляется второй раз: вес остаётся подобранным.</remarks>
        public void AddSpeciesIfMissingForAuthoring(MobSpeciesChance chance)
        {
            foreach (MobSpeciesChance existing in _species)
            {
                if (existing != null && existing.Species == chance.Species)
                    return;
            }

            _species.Add(chance);
        }
    }
}
