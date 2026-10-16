using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    /// <summary>Общее крепление цельного гуманоидного торса между тазом и верхом груди.</summary>
    /// <remarks>Торс живёт под вью; масштаб вложенной арматуры учитывается один раз до растяжения по длине.</remarks>
    public sealed class HumanoidTorsoBinding
    {
        private const float HALF = 0.5f;

        private readonly CreatureRigView _view;
        private readonly Transform _torso;
        private readonly Transform _hips;
        private readonly Transform _upperChest;
        private readonly float _restLength;
        private readonly Vector3 _restScale;

        public HumanoidTorsoBinding(CreatureRigView view, Transform torso)
        {
            _view = view;
            _torso = torso;
            _hips = view.BoneOf(CreatureBone.Hips);
            _upperChest = view.BoneOf(CreatureBone.UpperChest);
            _restLength = HumanRestSizes.Of(view).TorsoLength;
            _restScale = ScaleRelativeToView(view, _hips);
        }

        public void Fit()
        {
            bool canFit = _torso != null && _hips != null && _upperChest != null && _restLength > 0f;

            if (canFit == false)
                return;

            Transform rig = _view.transform;
            Vector3 from = rig.InverseTransformPoint(_hips.position);
            Vector3 to = rig.InverseTransformPoint(_upperChest.position);
            Vector3 delta = to - from;
            float length = delta.magnitude;

            if (length <= Mathf.Epsilon)
                return;

            Vector3 up = delta / length;
            Quaternion rigInverse = Quaternion.Inverse(rig.rotation);
            Quaternion average = Quaternion.Slerp(rigInverse * _hips.rotation, rigInverse * _upperChest.rotation, HALF);
            Vector3 forward = Vector3.ProjectOnPlane(average * Vector3.forward, up);

            if (forward.sqrMagnitude <= Mathf.Epsilon)
                forward = Vector3.ProjectOnPlane(Vector3.forward, up);

            _torso.localPosition = from;
            _torso.localRotation = Quaternion.LookRotation(forward.normalized, up);
            _torso.localScale = new Vector3(_restScale.x, _restScale.y * length / _restLength, _restScale.z);
        }

        private static Vector3 ScaleRelativeToView(CreatureRigView view, Transform hips)
        {
            if (hips == null)
                return Vector3.one;

            Vector3 boneScale = hips.lossyScale;
            Vector3 rootScale = view.transform.lossyScale;

            return new Vector3(boneScale.x / rootScale.x, boneScale.y / rootScale.y, boneScale.z / rootScale.z);
        }
    }
}
