using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Якорь от владельца позы: точка кадра и поверхность, по которой ограничивается досягаемость.</summary>
    public readonly struct PoseAnchorPoint
    {
        public PoseAnchorPoint(Vector3 position, Vector3 toSurface, bool hasContact = true)
        {
            Position = position;
            ToSurface = toSurface.normalized;
            HasContact = hasContact;
            IsDefined = true;
        }

        public Vector3 Position { get; }
        public Vector3 ToSurface { get; }
        public bool HasContact { get; }
        public bool IsDefined { get; }
    }

    public enum PoseTrackKey { From = 0, To = 1, Arc = 2 }
}
