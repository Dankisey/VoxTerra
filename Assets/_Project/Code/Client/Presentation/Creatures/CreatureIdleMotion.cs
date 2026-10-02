using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Ведёт спокойную стоячую позу существа поверх шагающего и боевого слоёв.</summary>
    /// <remarks>Только отображение. Перед новым кадром снимает свою прошлую добавку, чтобы повороты не накапливались.</remarks>
    public sealed class CreatureIdleMotion
    {
        private const float FULL_TURN = 2f * math.PI;
        private const float NO_WEIGHT = 0f;
        private const float FULL_WEIGHT = 1f;
        private const float MIN_SECONDS = 0.01f;
        private const float HALF = 0.5f;
        private const float NECK_YAW_SHARE = 0.4f;
        private const float SPINE_BREATH_SHARE = 0.5f;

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

        /// <summary>Кладёт дыхание и медленное движение поверх текущей позы; стопы после этого ставятся в мировые точки.</summary>
        public void Apply(CreatureBody body)
        {
            CreatureRigView rig = body.Rig;

            RestorePose(rig);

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

            MoveHips(rig, bodyOffset);
            _hipsTurn = AddTurn(rig, rig.Definition.RootBone, Quaternion.AngleAxis(-settings.WeightShiftRollDegrees * weightShift, Vector3.forward));
            _spineTurn = AddTurn(rig, CreatureBone.Spine, Quaternion.AngleAxis(chestLift * SPINE_BREATH_SHARE, Vector3.right));
            _chestTurn = AddTurn(rig, CreatureBone.Chest, Quaternion.AngleAxis(chestLift, Vector3.right));
            _neckTurn = AddTurn(rig, CreatureBone.Neck, Quaternion.AngleAxis(headYaw * NECK_YAW_SHARE, Vector3.up));
            _headTurn = AddTurn(rig, CreatureBone.Head, Quaternion.Euler(headPitch, headYaw, 0f));
            _tailTurn = AddTurn(rig, CreatureBone.Tail, Quaternion.AngleAxis(tailYaw, Vector3.up));
            _hasAppliedPose = true;
        }

        private static float AdvancedCycle(float cycle, float deltaTime, float cycleSeconds)
        {
            return math.frac(cycle + deltaTime / math.max(cycleSeconds, MIN_SECONDS));
        }

        private void MoveHips(CreatureRigView rig, Vector3 offset)
        {
            Transform hips = rig.BoneOf(rig.Definition.RootBone);

            _hipsLocalOffset = Vector3.zero;

            if (hips == null)
                return;

            Vector3 worldOffset = rig.transform.TransformVector(offset);
            _hipsLocalOffset = hips.parent == null ? worldOffset : hips.parent.InverseTransformVector(worldOffset);
            hips.localPosition += _hipsLocalOffset;
        }

        private static Quaternion AddTurn(CreatureRigView rig, CreatureBone bone, Quaternion turn)
        {
            Transform target = rig.BoneOf(bone);

            if (target == null)
                return Quaternion.identity;

            Quaternion rest = rig.RestRotationOf(bone);
            Quaternion localTurn = Quaternion.Inverse(rest) * turn * rest;

            target.localRotation *= localTurn;

            return localTurn;
        }

        private static void RemoveTurn(CreatureRigView rig, CreatureBone bone, Quaternion turn)
        {
            Transform target = rig.BoneOf(bone);

            if (target != null)
                target.localRotation *= Quaternion.Inverse(turn);
        }
    }
}
