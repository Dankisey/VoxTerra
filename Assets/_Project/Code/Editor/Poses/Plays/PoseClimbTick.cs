using _Project.Code.Shared.Gameplay.Features.Movement;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Plays
{
    /// <summary>Наблюдённый результат настоящего тика: предпросмотр передаёт его штатному владельцу позы.</summary>
    public readonly struct PoseClimbTick
    {
        public PoseClimbTick(Vector3 position, Quaternion rotation, bool isGrounded, ClimbState climb)
        {
            Position = position;
            Rotation = rotation;
            IsGrounded = isGrounded;
            Climb = climb;
        }

        public Vector3 Position { get; }
        public Quaternion Rotation { get; }
        public bool IsGrounded { get; }
        public ClimbState Climb { get; }
    }
}
