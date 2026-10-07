using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Randomness;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    /// <summary>По сиду и колонке чанка повторяет наличие, состав и горизонтальные точки появления.</summary>
    /// <remarks>Чистая формула без состояния: повторная загрузка мира не меняет результат. Опору проверяет отдельный поиск места.</remarks>
    public static class MobSpawnLayout
    {
        private const ushort FIRST_SLOT = 0;
        private const ushort NO_SPECIES = 0;
        private const uint LAYOUT_TICK = 0u;
        private const int PRESENCE_ROLL = 0;
        private const int SIZE_ROLL = 1;
        private const int CENTER_X_ROLL = 2;
        private const int CENTER_Z_ROLL = 3;
        private const int SPECIES_ROLL = 4;
        private const int CAMP_MARGIN = WorldConstants.CHUNK_SIZE / 4;
        private const float BLOCK_CENTER = 0.5f;

        public static bool HasCamp(int seed, int2 column, MobSpawnSettings settings)
        {
            MobSpawnKey key = new MobSpawnKey(seed, column, MobSpawnKind.Camp, FIRST_SLOT);
            bool isChosen = DeterministicRandom.Chance(RandomKeyOf(key, PRESENCE_ROLL), settings.CampChance);

            return settings.IsEnabled && isChosen;
        }

        public static bool HasWanderer(int seed, int2 column, MobSpawnSettings settings)
        {
            MobSpawnKey key = new MobSpawnKey(seed, column, MobSpawnKind.Wanderer, FIRST_SLOT);
            bool isChosen = DeterministicRandom.Chance(RandomKeyOf(key, PRESENCE_ROLL), settings.WandererChance);

            return settings.IsEnabled && isChosen;
        }

        public static int CampSize(int seed, int2 column, MobSpawnSettings settings)
        {
            MobSpawnKey key = new MobSpawnKey(seed, column, MobSpawnKind.Camp, FIRST_SLOT);

            return DeterministicRandom.Range(RandomKeyOf(key, SIZE_ROLL), settings.MinCampMobs, settings.MaxCampMobs + 1);
        }

        public static float2 ColumnOf(MobSpawnKey key, MobSpawnSettings settings)
        {
            float2 chunkOrigin = new float2(key.Column.x, key.Column.y) * WorldConstants.CHUNK_SIZE;

            if (key.Kind == MobSpawnKind.Wanderer)
                return chunkOrigin + CenterOf(key, 0, WorldConstants.CHUNK_SIZE);

            MobSpawnKey firstSlot = new MobSpawnKey(key.Seed, key.Column, key.Kind, FIRST_SLOT);
            float2 center = CenterOf(firstSlot, CAMP_MARGIN, WorldConstants.CHUNK_SIZE - CAMP_MARGIN);
            int count = CampSize(key.Seed, key.Column, settings);
            int width = GridWidthOf(count);
            int height = (count + width - 1) / width;
            float gridX = key.Slot % width - (width - 1) * BLOCK_CENTER;
            float gridZ = key.Slot / width - (height - 1) * BLOCK_CENTER;
            float2 gridOffset = new float2(gridX, gridZ) * settings.MobSpacing;

            return chunkOrigin + center + gridOffset;
        }

        public static ushort SpeciesIdOf(MobSpawnKey key, IReadOnlyList<MobSpeciesDefinition> species)
        {
            if (species == null)
                return NO_SPECIES;

            int count = CountSpecies(species);

            if (count == 0)
                return NO_SPECIES;

            MobSpawnKey speciesKey = key.Kind == MobSpawnKind.Camp
                ? new MobSpawnKey(key.Seed, key.Column, key.Kind, FIRST_SLOT)
                : key;
            int rank = DeterministicRandom.Range(RandomKeyOf(speciesKey, SPECIES_ROLL), 0, count);

            return SpeciesIdAtRank(species, rank);
        }

        private static int CountSpecies(IReadOnlyList<MobSpeciesDefinition> species)
        {
            int count = 0;

            for (int index = 0; index < species.Count; index++)
            {
                MobSpeciesDefinition definition = species[index];
                bool hasSpecies = definition != null && definition.Id != NO_SPECIES;

                if (hasSpecies)
                    count++;
            }

            return count;
        }

        private static ushort SpeciesIdAtRank(IReadOnlyList<MobSpeciesDefinition> species, int rank)
        {
            for (int index = 0; index < species.Count; index++)
            {
                MobSpeciesDefinition candidate = species[index];
                bool hasSpecies = candidate != null && candidate.Id != NO_SPECIES;

                if (hasSpecies == false)
                    continue;

                int smallerIds = 0;

                for (int otherIndex = 0; otherIndex < species.Count; otherIndex++)
                {
                    MobSpeciesDefinition other = species[otherIndex];
                    bool isBefore = other != null && other.Id != NO_SPECIES && other.Id < candidate.Id;

                    if (isBefore)
                        smallerIds++;
                }

                if (smallerIds == rank)
                    return candidate.Id;
            }

            return NO_SPECIES;
        }

        private static float2 CenterOf(MobSpawnKey key, int minBlock, int maxBlock)
        {
            int x = DeterministicRandom.Range(RandomKeyOf(key, CENTER_X_ROLL), minBlock, maxBlock);
            int z = DeterministicRandom.Range(RandomKeyOf(key, CENTER_Z_ROLL), minBlock, maxBlock);

            return new float2(x + BLOCK_CENTER, z + BLOCK_CENTER);
        }

        private static int GridWidthOf(int count)
        {
            int width = 1;

            while (width * width < count)
                width++;

            return width;
        }

        private static RandomKey RandomKeyOf(MobSpawnKey key, int roll)
        {
            return RandomKey.Of(RandomStream.Spawn, key.Seed)
                .WithSubject((uint)key.GetHashCode())
                .WithTick(LAYOUT_TICK)
                .WithRoll(roll);
        }
    }
}
