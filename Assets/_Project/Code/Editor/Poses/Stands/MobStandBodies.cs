using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Editor.Poses.Stands
{
    public sealed class MobStandBodies
    {
        public readonly MobStandBody Goblin = new MobStandBody(
            GoblinContentBuilder.SPECIES_PATH,
            GoblinContentBuilder.BOW_VISUAL_PATH,
            new MovementBody { Radius = 0.28f, Height = 1.53f },
            0.7f
        );
        public readonly MobStandBody Troll = new MobStandBody(
            TrollContentBuilder.SPECIES_PATH,
            TrollContentBuilder.CLUB_VISUAL_PATH,
            new MovementBody { Radius = 1.45f, Height = 3.9375f },
            2f
        );
    }
}
