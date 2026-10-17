using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Editor.Poses.Stands
{
    /// <summary>Какого гуманоидного моба собрать на стенде: тело, оружие в руке и форма движения вида.</summary>
    public sealed class MobStandBody
    {
        public static readonly MobStandBody Goblin = new MobStandBody(
            "Assets/_Project/Settings/Creatures/Goblin/Goblin.asset",
            "Assets/_Project/Settings/Creatures/Goblin/GoblinBowVisual.asset",
            new MovementBody { Radius = 0.28f, Height = 1.32f },
            0.7f
        );

        public static readonly MobStandBody Troll = new MobStandBody(
            "Assets/_Project/Settings/Creatures/Troll/Troll.asset",
            "Assets/_Project/Settings/Creatures/Troll/TrollClubVisual.asset",
            new MovementBody { Radius = 1.45f, Height = 3.9375f },
            2f
        );

        private MobStandBody(string speciesPath, string weaponPath, MovementBody shape, float previewFocusHeight)
        {
            SpeciesPath = speciesPath;
            WeaponPath = weaponPath;
            Shape = shape;
            PreviewFocusHeight = previewFocusHeight;
        }

        public string SpeciesPath { get; }

        public string WeaponPath { get; }

        public MovementBody Shape { get; }

        /// <summary>Высота, на которую смотрит камера предпросмотра, м.</summary>
        public float PreviewFocusHeight { get; }
    }
}
