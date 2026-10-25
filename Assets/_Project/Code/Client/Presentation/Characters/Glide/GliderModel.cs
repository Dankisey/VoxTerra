using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Glide
{
    public sealed class GliderModel : MonoBehaviour
    {
        internal const string LEFT_GRIP_FIELD = nameof(_leftGrip);
        internal const string RIGHT_GRIP_FIELD = nameof(_rightGrip);

        [SerializeField] private Transform _leftGrip;
        [SerializeField] private Transform _rightGrip;

        public bool HasGrips => _leftGrip != null && _rightGrip != null;

        public Vector3 LeftGripPoint => transform.InverseTransformPoint(_leftGrip.position);

        public Vector3 RightGripPoint => transform.InverseTransformPoint(_rightGrip.position);
    }
}
