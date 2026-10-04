using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Точка сглаженного пути: где встанут ступни и как тело туда попадает из предыдущей точки.</summary>
    public struct PathWaypoint
    {
        public float3 Feet;

        public PathMove Move;
    }
}
