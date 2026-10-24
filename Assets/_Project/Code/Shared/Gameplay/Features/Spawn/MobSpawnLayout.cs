using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Randomness;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    public sealed class MobSpawnLayout
    {
        private const ushort FIRST_SLOT = 0;
        private const int NO_WEIGHT = 0;
        private const int LEADER_PLACES = 1;
        private const int SINGLE_PLACE = 1;
        private const uint LAYOUT_TICK = 0u;
        private const int PRESENCE_ROLL = 0;
        private const int CAMP_ROLL = 1;
        private const int CENTER_X_ROLL = 2;
        private const int CENTER_Z_ROLL = 3;
        private const int SPECIES_ROLL = 4;
        private const int LEADER_ROLL = 5;
        private const int FIRST_GROUP_COUNT_ROLL = 16;
        private const int CAMP_MARGIN = WorldConstants.CHUNK_SIZE / 4;
        private const float BLOCK_CENTER = 0.5f;
        private readonly MobSpeciesPicker _mobSpeciesPicker;

        public MobSpawnLayout(MobSpeciesPicker mobSpeciesPickerDependency)
        {
            _mobSpeciesPicker = mobSpeciesPickerDependency;
        }

        public bool HasCamp(int seed, int2 column, MobSpawnSettings settings)
        {
            MobSpawnKey key = new MobSpawnKey(seed, column, MobSpawnKind.Camp, FIRST_SLOT);
            bool isChosen = default(DeterministicRandom).Chance(RandomKeyOf(key, PRESENCE_ROLL), settings.CampChance);

            return settings.IsEnabled && isChosen;
        }

        public bool HasWanderer(int seed, int2 column, MobSpawnSettings settings)
        {
            MobSpawnKey key = new MobSpawnKey(seed, column, MobSpawnKind.Wanderer, FIRST_SLOT);
            bool isChosen = default(DeterministicRandom).Chance(RandomKeyOf(key, PRESENCE_ROLL), settings.WandererChance);

            return settings.IsEnabled && isChosen;
        }

        public MobCampDefinition CampOf(int seed, int2 column, MobSpawnSettings settings)
        {
            int totalWeight = TotalWeightOf(settings.Camps);

            if (totalWeight == NO_WEIGHT)
                return null;

            MobSpawnKey key = new MobSpawnKey(seed, column, MobSpawnKind.Camp, FIRST_SLOT);
            int roll = default(DeterministicRandom).Range(RandomKeyOf(key, CAMP_ROLL), 0, totalWeight);
            int passed = NO_WEIGHT;

            foreach (MobCampDefinition camp in settings.Camps)
            {
                if (camp == null || camp.Weight <= NO_WEIGHT)
                    continue;

                passed += camp.Weight;

                if (roll < passed)
                    return camp;
            }

            return null;
        }

        public int CampSize(int seed, int2 column, MobCampDefinition camp)
        {
            int count = HasLeader(seed, column, camp) ? LEADER_PLACES : 0;

            for (int index = 0; index < camp.Groups.Count; index++)
                count += GroupCountOf(seed, column, camp, index);

            return count;
        }

        public MobCampSlot SlotOf(MobSpawnKey key, MobCampDefinition camp)
        {
            int place = key.Slot;

            if (HasLeader(key.Seed, key.Column, camp))
            {
                if (place == FIRST_SLOT)
                    return new MobCampSlot(camp.Leader, true);

                place -= LEADER_PLACES;
            }

            for (int index = 0; index < camp.Groups.Count; index++)
            {
                int count = GroupCountOf(key.Seed, key.Column, camp, index);

                if (place < count)
                    return new MobCampSlot(SpeciesOf(key, camp.Groups[index].Species), false);

                place -= count;
            }

            return new MobCampSlot(null, false);
        }

        public MobSpeciesDefinition WandererOf(MobSpawnKey key, MobSpawnSettings settings)
        {
            return SpeciesOf(key, settings.Wanderers);
        }

        public float2 ColumnOf(MobSpawnKey key, MobSpawnSettings settings)
        {
            float2 chunkOrigin = new float2(key.Column.x, key.Column.y) * WorldConstants.CHUNK_SIZE;

            if (key.Kind == MobSpawnKind.Wanderer)
                return chunkOrigin + CenterOf(key, 0, WorldConstants.CHUNK_SIZE);

            MobSpawnKey firstSlot = new MobSpawnKey(key.Seed, key.Column, key.Kind, FIRST_SLOT);
            float2 center = CenterOf(firstSlot, CAMP_MARGIN, WorldConstants.CHUNK_SIZE - CAMP_MARGIN);
            MobCampDefinition camp = CampOf(key.Seed, key.Column, settings);
            int count = camp == null ? SINGLE_PLACE : CampSize(key.Seed, key.Column, camp);

            return chunkOrigin + center + GridOffsetOf(key.Slot, count, settings.MobSpacing);
        }

        public float2 GridOffsetOf(int slot, int count, float spacing)
        {
            int width = GridWidthOf(count);
            int height = (count + width - 1) / width;
            float gridX = slot % width - (width - 1) * BLOCK_CENTER;
            float gridZ = slot / width - (height - 1) * BLOCK_CENTER;

            return new float2(gridX, gridZ) * spacing;
        }

        private bool HasLeader(int seed, int2 column, MobCampDefinition camp)
        {
            if (camp.CanHaveLeader == false)
                return false;

            MobSpawnKey key = new MobSpawnKey(seed, column, MobSpawnKind.Camp, FIRST_SLOT);

            return default(DeterministicRandom).Chance(RandomKeyOf(key, LEADER_ROLL), camp.LeaderChance);
        }

        private int GroupCountOf(int seed, int2 column, MobCampDefinition camp, int index)
        {
            MobCampGroup group = camp.Groups[index];

            if (group == null)
                return 0;

            MobSpawnKey key = new MobSpawnKey(seed, column, MobSpawnKind.Camp, FIRST_SLOT);
            int maxCount = math.max(group.MinCount, group.MaxCount);

            return default(DeterministicRandom).Range(RandomKeyOf(key, FIRST_GROUP_COUNT_ROLL + index), group.MinCount, maxCount + 1);
        }

        private MobSpeciesDefinition SpeciesOf(MobSpawnKey key, IReadOnlyList<MobSpeciesChance> chances)
        {
            int totalWeight = _mobSpeciesPicker.TotalWeightOf(chances);

            if (totalWeight == NO_WEIGHT)
                return null;

            int roll = default(DeterministicRandom).Range(RandomKeyOf(key, SPECIES_ROLL), 0, totalWeight);

            return _mobSpeciesPicker.PickBy(chances, roll);
        }

        private int TotalWeightOf(IReadOnlyList<MobCampDefinition> camps)
        {
            int total = NO_WEIGHT;

            foreach (MobCampDefinition camp in camps)
            {
                if (camp != null && camp.Weight > NO_WEIGHT)
                    total += camp.Weight;
            }

            return total;
        }

        private float2 CenterOf(MobSpawnKey key, int minBlock, int maxBlock)
        {
            int x = default(DeterministicRandom).Range(RandomKeyOf(key, CENTER_X_ROLL), minBlock, maxBlock);
            int z = default(DeterministicRandom).Range(RandomKeyOf(key, CENTER_Z_ROLL), minBlock, maxBlock);

            return new float2(x + BLOCK_CENTER, z + BLOCK_CENTER);
        }

        private int GridWidthOf(int count)
        {
            int width = 1;

            while (width * width < count)
                width++;

            return width;
        }

        private RandomKey RandomKeyOf(MobSpawnKey key, int roll)
        {
            return new RandomKey(RandomStream.Spawn, key.Seed)
                .WithSubject((uint)key.GetHashCode())
                .WithTick(LAYOUT_TICK)
                .WithRoll(roll);
        }
    }
}
