using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    public readonly struct LeapLanding
    {
        public LeapLanding(uint actionInstanceId, Vector3 point)
        {
            ActionInstanceId = actionInstanceId;
            Point = point;
        }

        public uint ActionInstanceId { get; }

        public Vector3 Point { get; }
    }
}
