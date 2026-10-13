using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures.Poses
{
    /// <summary>Корпус между поясами и волна походки; воздух удерживает последнюю локальную основу.</summary>
    public sealed class CreatureBodyLayer : IPoseLayer
    {
        private const float SPINE_WAVE_SHARE = 0.5f;
        private const float WAVE_FADE_TIME_CONSTANT = 0.1f;
        private const float FULL_TURN = 2f * math.PI;
        private const float QUARTER_TURN = 0.5f * math.PI;
        private const float WAVE_ON = 1f;
        private const float WAVE_OFF = 0f;
        private const float HALF = 0.5f;
        private const int FRONT_PAIR = 0;

        private readonly CreatureBody _body;
        private readonly Quaternion _spineParentFromHips;
        private Vector3 _hipsPosition;
        private Quaternion _hipsRotation;
        private Quaternion _spineRotation;

        public CreatureBodyLayer(CreatureBody body)
        {
            _body = body;
            CreatureRigView rig = body.Rig;
            CreatureBone rootBone = rig.Definition.RootBone;
            Transform hips = rig.BoneOf(rootBone);
            Transform spine = rig.BoneOf(CreatureBone.Spine);
            _hipsPosition = rig.RestLocalPositionOf(rootBone);
            _hipsRotation = rig.RestLocalRotationOf(rootBone);
            _spineRotation = rig.RestLocalRotationOf(CreatureBone.Spine);
            _spineParentFromHips = hips != null && spine != null && spine.parent != null
                ? Quaternion.Inverse(hips.rotation) * spine.parent.rotation
                : Quaternion.identity;
        }

        public PoseLayerKind Kind => PoseLayerKind.BodyMotion;

        public void Advance(bool isGrounded, float deltaTime)
        {
            bool hasGroundPose = _body.Feet.PairCount > 1 && isGrounded;

            if (hasGroundPose == false)
                return;

            CreatureRigView rig = _body.Rig;
            Transform root = rig.transform;
            CreatureBone rootBone = rig.Definition.RootBone;
            Transform hips = rig.BoneOf(rootBone);

            if (hips == null)
                return;

            int rearPair = _body.Feet.PairCount - 1;
            float3 front = _body.Feet.HipOf(FRONT_PAIR);
            float3 rear = _body.Feet.HipOf(rearPair);
            Vector3 frontFromRear = Quaternion.Inverse(root.rotation) * (Vector3)(front - rear);
            float pitchDegrees = math.degrees(math.atan2(frontFromRear.y, frontFromRear.z));
            Quaternion pitched = root.rotation * Quaternion.AngleAxis(-pitchDegrees, Vector3.right);
            Vector3 hipsFromRearJoint = rig.RestPositionOf(rootBone) - _body.RearJointRest;
            Vector3 position = (Vector3)rear + pitched * hipsFromRearJoint;
            Quaternion rotation = pitched * rig.RestRotationOf(rootBone);

            float wantedWeight = IsAnyPairHopping() ? WAVE_OFF : WAVE_ON;
            _body.WaveWeight = FootStepper.SmoothedScalar(_body.WaveWeight, wantedWeight, deltaTime, WAVE_FADE_TIME_CONSTANT);
            float amplitude = _body.Species.Gaits[_body.Feet.GaitIndex].BodyWaveDegrees * _body.WaveWeight;
            _spineRotation = rig.RestLocalRotationOf(CreatureBone.Spine);

            if (amplitude > 0f)
            {
                float cycle = FULL_TURN * _body.Feet.GaitPhase;
                Vector3 right = root.right;
                Vector3 middle = (Vector3)(front + rear) * HALF;
                Quaternion rock = Quaternion.AngleAxis(-amplitude * math.sin(cycle), right);
                position = middle + rock * (position - middle);
                rotation = rock * rotation;
                float spineBendDegrees = amplitude * SPINE_WAVE_SHARE * math.sin(cycle - QUARTER_TURN);
                Quaternion spineParent = rotation * _spineParentFromHips;
                Quaternion spineWorld = spineParent * _spineRotation;
                Quaternion bentSpine = Quaternion.AngleAxis(spineBendDegrees, right) * spineWorld;
                _spineRotation = Quaternion.Inverse(spineParent) * bentSpine;
            }

            _hipsPosition = hips.parent != null ? hips.parent.InverseTransformPoint(position) : position;
            _hipsRotation = hips.parent != null ? Quaternion.Inverse(hips.parent.rotation) * rotation : rotation;
        }

        /// <remarks>Плавание оставляет новую основу таза. Снимается только численная добавка Idle, кости не меняются.</remarks>
        public void RememberAfterComposition()
        {
            CreatureRigView rig = _body.Rig;
            CreatureBone rootBone = rig.Definition.RootBone;
            Transform hips = rig.BoneOf(rootBone);
            Transform spine = rig.BoneOf(CreatureBone.Spine);

            if (hips != null)
            {
                _hipsPosition = hips.localPosition;
                _hipsRotation = hips.localRotation;

                if (_body.Idle.TryGetLocalPose(rootBone, rig, out Vector3 offset, out Quaternion turn))
                {
                    _hipsPosition -= offset;
                    _hipsRotation *= Quaternion.Inverse(turn);
                }
            }

            if (spine != null)
            {
                _spineRotation = spine.localRotation;

                if (_body.Idle.TryGetLocalPose(CreatureBone.Spine, rig, out Vector3 _, out Quaternion turn))
                    _spineRotation *= Quaternion.Inverse(turn);
            }
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (bone == frame.Rig.Definition.RootBone)
            {
                target = BoneTarget.PlaceInParent(_hipsPosition, _hipsRotation, BoneTarget.FULL_WEIGHT);

                return true;
            }

            if (bone == CreatureBone.Spine)
            {
                target = BoneTarget.TurnInParent(_spineRotation, BoneTarget.FULL_WEIGHT);

                return true;
            }

            return false;
        }

        private bool IsAnyPairHopping()
        {
            for (int pair = 0; pair < _body.Feet.PairCount; pair++)
            {
                if (_body.Feet.IsPairHopping(pair))
                    return true;
            }

            return false;
        }
    }
}
