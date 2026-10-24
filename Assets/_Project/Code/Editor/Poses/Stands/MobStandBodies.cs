using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Editor.Poses.Stands
{
    public sealed class MobStandBodies
    {
        public readonly MobStandBody Goblin = new MobStandBody(
            "Assets/_Project/Settings/Creatures/Goblin/Goblin.asset",
            "Assets/_Project/Settings/Creatures/Goblin/GoblinBowVisual.asset",
            new MovementBody { Radius = 0.28f, Height = 1.32f },
            0.7f
        );
        public readonly MobStandBody Troll = new MobStandBody(
            "Assets/_Project/Settings/Creatures/Troll/Troll.asset",
            "Assets/_Project/Settings/Creatures/Troll/TrollClubVisual.asset",
            new MovementBody { Radius = 1.45f, Height = 3.9375f },
            2f
        );
    }
}
