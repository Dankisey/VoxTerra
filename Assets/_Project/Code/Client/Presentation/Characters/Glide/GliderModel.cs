using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Glide
{
    /// <summary>Заменяемая модель планера: начало в середине крыла, хват задают дочерние точки префаба.</summary>
    public sealed class GliderModel : MonoBehaviour
    {
        [SerializeField] private Transform _leftGrip;
        [SerializeField] private Transform _rightGrip;

        public bool HasGrips => _leftGrip != null && _rightGrip != null;

        public Vector3 LeftGripPoint => transform.InverseTransformPoint(_leftGrip.position);

        public Vector3 RightGripPoint => transform.InverseTransformPoint(_rightGrip.position);
    }
}
