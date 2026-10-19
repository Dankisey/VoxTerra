using System;
using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    /// <summary>Вид и его вес среди соседей по списку: вес 2 выпадает вдвое чаще веса 1.</summary>
    [Serializable]
    public sealed class MobSpeciesChance
    {
        private const int DEFAULT_WEIGHT = 1;
        private const int NO_WEIGHT = 0;

        [Tooltip("Kind of creature this line puts in the world.")]
        [SerializeField] private MobSpeciesDefinition _species;

        [Tooltip("How often this kind comes up compared to the other lines of the same list. Zero turns the line off.")]
        [Min(0)] [SerializeField] private int _weight = DEFAULT_WEIGHT;

        public MobSpeciesDefinition Species => _species;
        public int Weight => _weight;
        public bool CanComeUp => _species != null && _weight > NO_WEIGHT;

        public static MobSpeciesChance Create(MobSpeciesDefinition species)
        {
            MobSpeciesChance chance = new MobSpeciesChance();
            chance._species = species;

            return chance;
        }

        public MobSpeciesChance WithWeight(int weight)
        {
            _weight = weight;

            return this;
        }

        public static int TotalWeightOf(IReadOnlyList<MobSpeciesChance> chances)
        {
            int total = NO_WEIGHT;

            if (chances == null)
                return total;

            foreach (MobSpeciesChance chance in chances)
            {
                if (chance != null && chance.CanComeUp)
                    total += chance.Weight;
            }

            return total;
        }

        /// <param name="roll">Число от нуля до суммы весов, не включая её.</param>
        public static MobSpeciesDefinition PickBy(IReadOnlyList<MobSpeciesChance> chances, int roll)
        {
            int passed = NO_WEIGHT;

            foreach (MobSpeciesChance chance in chances)
            {
                if (chance == null || chance.CanComeUp == false)
                    continue;

                passed += chance.Weight;

                if (roll < passed)
                    return chance.Species;
            }

            return null;
        }
    }
}
