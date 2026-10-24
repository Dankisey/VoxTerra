using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    public readonly struct MobCampSlot
    {
        public readonly MobSpeciesDefinition Species;
        public readonly bool IsLeader;

        public MobCampSlot(MobSpeciesDefinition species, bool isLeader)
        {
            Species = species;
            IsLeader = isLeader;
        }
    }
    }
