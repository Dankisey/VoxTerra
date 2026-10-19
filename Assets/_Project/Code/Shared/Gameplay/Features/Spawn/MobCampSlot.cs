using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    /// <summary>Кто стоит на месте лагеря; пустой вид — битая строка состава.</summary>
    public readonly struct MobCampSlot
    {
        public readonly MobSpeciesDefinition Species;
        public readonly bool IsLeader;

        private MobCampSlot(MobSpeciesDefinition species, bool isLeader)
        {
            Species = species;
            IsLeader = isLeader;
        }

        public static MobCampSlot LeaderOf(MobSpeciesDefinition species)
        {
            return new MobCampSlot(species, true);
        }

        public static MobCampSlot MemberOf(MobSpeciesDefinition species)
        {
            return new MobCampSlot(species, false);
        }
    }
}
