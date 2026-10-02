using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Плавно заменяет полёт низкой позой ошеломления, не двигая сетевые ступни.</summary>
    public sealed class FlyingCreatureStaggerPose
    {
        private const float NO_WEIGHT = 0f;
        private const float FULL_WEIGHT = 1f;
        private const float MIN_SECONDS = 0.01f;
        private const float FULL_TURN = 2f * math.PI;

        private float _fadeShare;
        private float _groundShare;
        private float _rockCycle;
        private float _groundHeight;
        private bool _isGrounded;
        private bool _hasGroundHeight;
        private bool _hasAppliedPose;
        private Vector3 _hipsLocalOffset;
        private Quaternion _hipsTurn = Quaternion.identity;

        public float Weight => math.smoothstep(NO_WEIGHT, FULL_WEIGHT, _fadeShare);
        public float GroundWeight => math.smoothstep(NO_WEIGHT, FULL_WEIGHT, _groundShare) * Weight;

        public void Advance(bool isStaggered, bool isGrounded, float deltaTime, FlyingCreatureStaggerSettings settings)
        {
            float frameSeconds = math.max(deltaTime, 0f);
            float wantedWeight = isStaggered ? FULL_WEIGHT : NO_WEIGHT;
            float fadeSeconds = isStaggered ? settings.FadeInSeconds : settings.FadeOutSeconds;
            float wantedGround = isGrounded ? FULL_WEIGHT : NO_WEIGHT;

            _fadeShare = Mathf.MoveTowards(_fadeShare, wantedWeight, frameSeconds / math.max(fadeSeconds, MIN_SECONDS));
            _groundShare = Mathf.MoveTowards(_groundShare, wantedGround, frameSeconds / math.max(settings.GroundSettleSeconds, MIN_SECONDS));
            _rockCycle = math.frac(_rockCycle + frameSeconds / math.max(settings.GroundRockSeconds, MIN_SECONDS));
            _isGrounded = isGrounded;
        }

        /// <summary>Снимает прошлую добавку до обычной FlightAttitude и головы следующего кадра.</summary>
        public void RestorePose(CreatureRigView rig)
        {
            if (_hasAppliedPose == false)
                return;

            Transform hips = rig.BoneOf(rig.Definition.RootBone);

            if (hips != null)
            {
                hips.localPosition -= _hipsLocalOffset;
                hips.localRotation *= Quaternion.Inverse(_hipsTurn);
            }

            _hipsLocalOffset = Vector3.zero;
            _hipsTurn = Quaternion.identity;
            _hasAppliedPose = false;
        }

        /// <summary>Накладывает текущую позу поверх уже поставленного корпуса.</summary>
        public void Apply(CreatureBody body)
        {
            CreatureRigView rig = body.Rig;
            RestorePose(rig);

            bool canApply = body.HasWings && Weight > NO_WEIGHT;

            if (canApply == false)
                return;

            Transform hips = rig.BoneOf(rig.Definition.RootBone);

            if (hips == null)
                return;

            FlyingCreatureStaggerSettings settings = body.Species.FlyingStagger;
            float grounded = math.smoothstep(NO_WEIGHT, FULL_WEIGHT, _groundShare);
            float rock = math.sin(FULL_TURN * _rockCycle) * settings.GroundRockDegrees;
            float pitch = math.lerp(settings.FallPitchDegrees, 0f, grounded);
            float roll = math.lerp(settings.FallRollDegrees, settings.GroundRollDegrees + rock, grounded);
            Vector3 target = rig.RestPositionOf(rig.Definition.RootBone);
            target.y *= math.lerp(FULL_WEIGHT, settings.GroundHeightShare, grounded);
            Quaternion turn = Quaternion.Euler(pitch, 0f, roll);
            Quaternion targetRotation = rig.transform.rotation * turn * rig.RestRotationOf(rig.Definition.RootBone);
            Vector3 basePosition = hips.localPosition;
            Quaternion baseRotation = hips.localRotation;

            hips.SetPositionAndRotation(
                Vector3.Lerp(hips.position, rig.transform.TransformPoint(target), Weight),
                Quaternion.Slerp(hips.rotation, targetRotation, Weight)
            );
            _hipsLocalOffset = hips.localPosition - basePosition;
            _hipsTurn = Quaternion.Inverse(baseRotation) * hips.localRotation;
            _hasAppliedPose = true;
        }

        /// <summary>После головы поднимает корпус до постановки опорных конечностей.</summary>
        public void KeepAboveGround(CreatureBody body)
        {
            bool isRestingOnGround = _isGrounded && body.IsFlightRequested == false;

            if (isRestingOnGround)
            {
                _groundHeight = body.Root.transform.position.y;
                _hasGroundHeight = true;
            }

            bool needsSupport = _isGrounded && _hasAppliedPose;

            if (needsSupport)
                LiftAboveGround(body, body.Root.transform.position.y, false);
        }

        /// <summary>Смешанные крылья не входят в блок на посадке и при отрыве от последней опоры.</summary>
        public void KeepTransitionAboveGround(CreatureBody body)
        {
            bool isLanding = _isGrounded && GroundWeight < FULL_WEIGHT;
            bool isLeavingGround = _isGrounded == false && _hasGroundHeight && GroundWeight > NO_WEIGHT;
            bool needsSupport = _hasAppliedPose && (isLanding || isLeavingGround);
            float supportHeight = _hasGroundHeight ? _groundHeight : body.Root.transform.position.y;

            if (needsSupport)
                LiftAboveGround(body, supportHeight, true);
        }

        /// <summary>Смерть сразу снимает живую позу до существующего падения на бок.</summary>
        public void Reset(CreatureRigView rig)
        {
            RestorePose(rig);
            _fadeShare = NO_WEIGHT;
            _groundShare = NO_WEIGHT;
            _rockCycle = 0f;
            _groundHeight = 0f;
            _isGrounded = false;
            _hasGroundHeight = false;
        }

        private void LiftAboveGround(CreatureBody body, float feetHeight, bool includesSupportParts)
        {
            Transform hips = body.Rig.BoneOf(body.Rig.Definition.RootBone);
            float lowest = feetHeight;

            foreach (MeshRenderer renderer in body.Renderers)
            {
                bool hasRenderer = renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy;
                bool getsLimbSupport = hasRenderer && includesSupportParts == false && GroundWeight > NO_WEIGHT
                    && GroundWingSupportPose.IsSupportPart(body, renderer.transform);
                bool isBodyPart = hasRenderer && getsLimbSupport == false && renderer.transform.IsChildOf(hips);

                if (isBodyPart)
                    lowest = math.min(lowest, renderer.bounds.min.y);
            }

            float lift = feetHeight - lowest;
            Vector3 offset = Vector3.up * lift;
            Vector3 localOffset = hips.parent == null ? offset : hips.parent.InverseTransformVector(offset);

            hips.localPosition += localOffset;
            _hipsLocalOffset += localOffset;
        }
    }
}
