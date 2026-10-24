using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    public sealed class MobSpeciesPicker
    {
        private const int NO_WEIGHT = 0;
        public int TotalWeightOf(IReadOnlyList<MobSpeciesChance> chances)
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

        public MobSpeciesDefinition PickBy(IReadOnlyList<MobSpeciesChance> chances, int roll)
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
