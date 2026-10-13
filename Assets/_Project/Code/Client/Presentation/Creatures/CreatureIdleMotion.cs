using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Часы спокойного движения и добавки позы в осях костей.</summary>
    public sealed class CreatureIdleMotion
    {
        private const float FULL_TURN = 2f * math.PI;
        private const float NO_WEIGHT = 0f;
        private const float FULL_WEIGHT = 1f;
        private const float MIN_SECONDS = 0.01f;
        private const float HALF = 0.5f;
        private const float NECK_YAW_SHARE = 0.4f;
        private const float SPINE_BREATH_SHARE = 0.5f;

        private static readonly CreatureBone[] _bodyBones =
        {
            CreatureBone.Spine, CreatureBone.Chest, CreatureBone.Neck, CreatureBone.Head, CreatureBone.Tail
        };

        private float _weight;
        private float _weightCycle;
        private float _lookCycle;
        private float _tailCycle;
        private Vector3 _hipsLocalOffset;
        private Quaternion _hipsTurn = Quaternion.identity;
        private Quaternion _spineTurn = Quaternion.identity;
        private Quaternion _chestTurn = Quaternion.identity;
        private Quaternion _neckTurn = Quaternion.identity;
        private Quaternion _headTurn = Quaternion.identity;
        private Quaternion _tailTurn = Quaternion.identity;
        private bool _hasAppliedPose;

        public float Weight => _weight;

        public void Advance(
            CreatureIdleAnimationSettings settings,
            float speed,
            bool isGrounded,
            bool isPerformingAction,
            bool isStaggered,
            float deltaTime
        )
        {
            float frameSeconds = math.max(deltaTime, 0f);
            bool isStanding = settings.IsEnabled && isGrounded && isPerformingAction == false && isStaggered == false;
            float movingShare = math.smoothstep(NO_WEIGHT, FULL_WEIGHT, speed / math.max(settings.FadeOutSpeed, MIN_SECONDS));
            float wantedWeight = isStanding ? FULL_WEIGHT - movingShare : NO_WEIGHT;
            bool isEntering = wantedWeight > _weight;
            float fadeSeconds = isEntering ? settings.FadeInSeconds : settings.FadeOutSeconds;
            float weightStep = frameSeconds / math.max(fadeSeconds, MIN_SECONDS);

            _weight = Mathf.MoveTowards(_weight, wantedWeight, weightStep);
            _weightCycle = AdvancedCycle(_weightCycle, frameSeconds, settings.WeightShiftSeconds);
            _lookCycle = AdvancedCycle(_lookCycle, frameSeconds, settings.HeadLookSeconds);
            _tailCycle = AdvancedCycle(_tailCycle, frameSeconds, settings.TailSwingSeconds);
        }

        /// <summary>Снимает свою добавку до шагателя, обычной позы головы и хвоста.</summary>
        public void RestorePose(CreatureRigView rig)
        {
            if (_hasAppliedPose == false)
                return;

            Transform hips = rig.BoneOf(rig.Definition.RootBone);

            if (hips != null)
                hips.localPosition -= _hipsLocalOffset;

            RemoveTurn(rig, rig.Definition.RootBone, _hipsTurn);
            RemoveTurn(rig, CreatureBone.Spine, _spineTurn);
            RemoveTurn(rig, CreatureBone.Chest, _chestTurn);
            RemoveTurn(rig, CreatureBone.Neck, _neckTurn);
            RemoveTurn(rig, CreatureBone.Head, _headTurn);
            RemoveTurn(rig, CreatureBone.Tail, _tailTurn);
            _hasAppliedPose = false;
        }

        /// <summary>Готовит смещение и повороты текущего кадра, не меняя кости.</summary>
        public void PreparePose(CreatureBody body)
        {
            CreatureRigView rig = body.Rig;

            ResetPreparedPose();

            if (_weight <= NO_WEIGHT)
                return;

            CreatureIdleAnimationSettings settings = body.Species.Idle;
            float breathCycle = FULL_TURN * body.BreathSeconds / math.max(body.Species.BreathSeconds, MIN_SECONDS);
            float inhaleShare = HALF - HALF * math.cos(breathCycle);
            float weightCycle = FULL_TURN * _weightCycle;
            float weightShift = math.sin(weightCycle) * _weight;
            float lookCycle = FULL_TURN * _lookCycle;
            float headYaw = settings.HeadYawDegrees * math.sin(lookCycle) * _weight;
            float headPitch = settings.HeadPitchDegrees * math.sin(breathCycle) * _weight;
            float tailYaw = settings.TailYawDegrees * math.sin(FULL_TURN * _tailCycle) * _weight;
            float chestLift = -settings.ChestBreathDegrees * inhaleShare * _weight;
            Vector3 bodyOffset = new Vector3(settings.WeightShiftDistance * weightShift, settings.BreathHeight * inhaleShare * _weight, 0f);

            _hipsLocalOffset = HipOffsetInParent(rig, bodyOffset);
            _hipsTurn = TurnInBoneAxes(rig, rig.Definition.RootBone, Quaternion.AngleAxis(-settings.WeightShiftRollDegrees * weightShift, Vector3.forward));
            _spineTurn = TurnInBoneAxes(rig, CreatureBone.Spine, Quaternion.AngleAxis(chestLift * SPINE_BREATH_SHARE, Vector3.right));
            _chestTurn = TurnInBoneAxes(rig, CreatureBone.Chest, Quaternion.AngleAxis(chestLift, Vector3.right));
            _neckTurn = TurnInBoneAxes(rig, CreatureBone.Neck, Quaternion.AngleAxis(headYaw * NECK_YAW_SHARE, Vector3.up));
            _headTurn = TurnInBoneAxes(rig, CreatureBone.Head, Quaternion.Euler(headPitch, headYaw, 0f));
            _tailTurn = TurnInBoneAxes(rig, CreatureBone.Tail, Quaternion.AngleAxis(tailYaw, Vector3.up));
        }

        /// <summary>Читает готовую добавку в осях родителя и самой кости.</summary>
        public bool TryGetLocalPose(
            CreatureBone bone,
            CreatureRigView rig,
            out Vector3 offsetInParent,
            out Quaternion turnInBone
        )
        {
            offsetInParent = Vector3.zero;
            turnInBone = Quaternion.identity;
            bool hasPose = _weight > NO_WEIGHT && rig.BoneOf(bone) != null;

            if (hasPose == false)
                return false;

            if (bone == rig.Definition.RootBone)
            {
                offsetInParent = _hipsLocalOffset;
                turnInBone = _hipsTurn;

                return true;
            }

            switch (bone)
            {
                case CreatureBone.Spine:
                    turnInBone = _spineTurn;
                    return true;

                case CreatureBone.Chest:
                    turnInBone = _chestTurn;
                    return true;

                case CreatureBone.Neck:
                    turnInBone = _neckTurn;
                    return true;

                case CreatureBone.Head:
                    turnInBone = _headTurn;
                    return true;

                case CreatureBone.Tail:
                    turnInBone = _tailTurn;
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>Кладёт дыхание и медленное движение поверх текущей позы; стопы после этого ставятся в мировые точки.</summary>
        public void Apply(CreatureBody body)
        {
            CreatureRigView rig = body.Rig;
            RestorePose(rig);
            PreparePose(body);

            if (_weight <= NO_WEIGHT)
                return;

            ApplyLocalPose(rig, rig.Definition.RootBone);

            foreach (CreatureBone bone in _bodyBones)
                ApplyLocalPose(rig, bone);

            _hasAppliedPose = true;
        }

        private static float AdvancedCycle(float cycle, float deltaTime, float cycleSeconds)
        {
            return math.frac(cycle + deltaTime / math.max(cycleSeconds, MIN_SECONDS));
        }

        private void ResetPreparedPose()
        {
            _hipsLocalOffset = Vector3.zero;
            _hipsTurn = Quaternion.identity;
            _spineTurn = Quaternion.identity;
            _chestTurn = Quaternion.identity;
            _neckTurn = Quaternion.identity;
            _headTurn = Quaternion.identity;
            _tailTurn = Quaternion.identity;
        }

        private static Vector3 HipOffsetInParent(CreatureRigView rig, Vector3 offset)
        {
            Transform hips = rig.BoneOf(rig.Definition.RootBone);

            if (hips == null)
                return Vector3.zero;

            Vector3 worldOffset = rig.transform.TransformVector(offset);

            return hips.parent == null ? worldOffset : hips.parent.InverseTransformVector(worldOffset);
        }

        private static Quaternion TurnInBoneAxes(CreatureRigView rig, CreatureBone bone, Quaternion turn)
        {
            Transform target = rig.BoneOf(bone);

            if (target == null)
                return Quaternion.identity;

            Quaternion rest = rig.RestRotationOf(bone);

            return Quaternion.Inverse(rest) * turn * rest;
        }

        private void ApplyLocalPose(CreatureRigView rig, CreatureBone bone)
        {
            if (TryGetLocalPose(bone, rig, out Vector3 offset, out Quaternion turn) == false)
                return;

            Transform target = rig.BoneOf(bone);

            if (bone == rig.Definition.RootBone)
                target.localPosition += offset;

            target.localRotation *= turn;
        }

        private static void RemoveTurn(CreatureRigView rig, CreatureBone bone, Quaternion turn)
        {
            Transform target = rig.BoneOf(bone);

            if (target != null)
                target.localRotation *= Quaternion.Inverse(turn);
        }
    }
}
