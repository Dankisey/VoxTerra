using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Точка, куда упадёт тело прыгнувшего действия, запомненная на отрыве.</summary>
    public readonly struct LeapLanding
    {
        public LeapLanding(uint actionInstanceId, Vector3 point)
        {
            ActionInstanceId = actionInstanceId;
            Point = point;
        }

        public uint ActionInstanceId { get; }

        /// <remarks>Высота — земля, с которой тело оторвалось.</remarks>
        public Vector3 Point { get; }
    }
}
