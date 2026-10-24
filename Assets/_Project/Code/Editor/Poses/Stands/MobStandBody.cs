using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Editor.Poses.Stands
{
    public sealed class MobStandBody
    {
        public MobStandBody(string speciesPath, string weaponPath, MovementBody shape, float previewFocusHeight)
        {
            SpeciesPath = speciesPath;
            WeaponPath = weaponPath;
            Shape = shape;
            PreviewFocusHeight = previewFocusHeight;
        }

        public string SpeciesPath { get; }

        public string WeaponPath { get; }

        public MovementBody Shape { get; }

        public float PreviewFocusHeight { get; }
    }
}
