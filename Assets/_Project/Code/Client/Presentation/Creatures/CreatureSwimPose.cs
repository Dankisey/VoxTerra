using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Плывущее существо: корпус задирает нос, лапы гребут по-собачьи.</summary>
    /// <remarks>
    /// Накладывается после обычных стоп: таз и стопы ставятся заново абсолютно, поэтому слой не копится
    /// и снимать его не нужно. Гребок идёт по времени и чаще на скорости — опоры, от которой мерить шаги,
    /// в воде нет. Лапы ходят в основном вперёд-назад почти на одной высоте (вверху вперёд, внизу назад —
    /// толчок), смотрят носком вниз и отгибаются против своего хода, как лопасть в воде; передние гребут перед грудью. Лапы пояса
    /// в противофазе, а по диагонали — вместе, как у плывущей собаки.
    /// </remarks>
    public sealed class CreatureSwimPose
    {
        private const float NO_WEIGHT = 0f;
        private const float FULL_WEIGHT = 1f;
        private const float MIN_SECONDS = 0.01f;
        private const float ONE_CYCLE = 1f;
        private const float HALF_CYCLE = 0.5f;
        private const float FULL_TURN = 2f * math.PI;
        private const int FRONT_PAIR = 0;
        private const int LEGS_PER_PAIR = 2;

        private Vector3[] _feetBefore = new Vector3[0];

        private float _fadeShare;
        private float _moveShare;
        private float _phase;
        private float _bobPhase;
        private Vector3 _lastRoot;
        private bool _hasLastRoot;

        public float Weight => math.smoothstep(NO_WEIGHT, FULL_WEIGHT, _fadeShare);

        public void Advance(bool isSwimming, Vector3 root, float deltaTime, CreatureSwimSettings settings)
        {
            float frameSeconds = math.max(deltaTime, 0f);
            float fadeSeconds = isSwimming ? settings.EnterSeconds : settings.ExitSeconds;
            float fadeStep = frameSeconds / math.max(fadeSeconds, MIN_SECONDS);

            _fadeShare = Mathf.MoveTowards(_fadeShare, isSwimming ? FULL_WEIGHT : NO_WEIGHT, fadeStep);

            Vector3 velocity = _hasLastRoot && frameSeconds > 0f ? (root - _lastRoot) / frameSeconds : Vector3.zero;
            _lastRoot = root;
            _hasLastRoot = true;
            _moveShare = math.saturate(new Vector3(velocity.x, 0f, velocity.z).magnitude / settings.FullPaddleSpeed);

            float cycleSeconds = Mathf.Lerp(settings.IdlePaddleSeconds, settings.PaddleSeconds, _moveShare);
            _phase = (_phase + frameSeconds / cycleSeconds) % ONE_CYCLE;
            _bobPhase = (_bobPhase + frameSeconds / settings.BobSeconds) % ONE_CYCLE;
        }

        /// <remarks>Таз — до стоп: стопы его дети, и сдвинутый после таз унёс бы их.</remarks>
        public void Apply(CreatureBody body, CreatureSwimSettings settings)
        {
            if (Weight <= NO_WEIGHT)
                return;

            CreatureRigView rig = body.Rig;
            Transform root = rig.transform;
            CreatureBone rootBone = rig.Definition.RootBone;
            Transform hips = rig.BoneOf(rootBone);

            if (hips == null)
                return;

            Vector3[] feetBefore = CaptureFeet(body);
            Vector3 restHips = rig.RestPositionOf(rootBone);
            Quaternion noseUpInRoot = Quaternion.AngleAxis(-settings.NoseUpDegrees, Vector3.right);
            Quaternion noseUp = root.rotation * noseUpInRoot;

            // Тело покачивается на воде; лапы ставятся от покоя, поэтому качаются вместе с ним.
            Vector3 bob = Vector3.up * (settings.BobHeight * math.sin(FULL_TURN * _bobPhase));

            hips.SetPositionAndRotation(
                Vector3.Lerp(hips.position, root.TransformPoint(restHips) + bob, Weight),
                Quaternion.Slerp(hips.rotation, noseUp * rig.RestRotationOf(rootBone), Weight)
            );

            for (int leg = 0; leg < body.FootBones.Length; leg++)
            {
                Vector3 restFoot = rig.RestPositionOf(body.FootBones[leg]);
                Vector3 tilted = restHips + noseUpInRoot * (restFoot - restHips);
                Vector3 target = root.TransformPoint(tilted + PaddleOffsetOf(leg, settings)) + bob;
                Vector3 blended = Vector3.Lerp(feetBefore[leg], target, Weight);
                float swimPitch = settings.PawDownDegrees + PawBendOf(leg, settings);
                float pitch = body.Feet.FootPitchOf(leg) + math.radians(swimPitch) * Weight;

                BonePlacement.PlaceInWorld(rig, body.FootBones[leg], blended, body.Feet.FootYawOf(leg), pitch);
            }
        }

        /// <summary>Отгиб лапы против хода: идёт вперёд — носок отстаёт вниз-назад, толкает назад — уходит вперёд-вверх.</summary>
        /// <remarks>Ход вперёд пропорционален синусу фазы (производная минус косинуса), отсюда и знак.</remarks>
        private float PawBendOf(int leg, CreatureSwimSettings settings)
        {
            float strength = Mathf.Lerp(settings.IdlePaddleShare, FULL_WEIGHT, _moveShare);

            return settings.PawBendDegrees * math.sin(CycleOf(leg)) * strength;
        }

        private float CycleOf(int leg)
        {
            int pair = leg / LEGS_PER_PAIR;
            bool isRightSide = leg % LEGS_PER_PAIR == 1;
            float shift = (isRightSide ? HALF_CYCLE : NO_WEIGHT) + (pair == FRONT_PAIR ? NO_WEIGHT : HALF_CYCLE);

            return FULL_TURN * (_phase + shift);
        }

        /// <summary>Смещение лапы в осях корня: вперёд-назад, чуть вверх на ходу вперёд.</summary>
        private Vector3 PaddleOffsetOf(int leg, CreatureSwimSettings settings)
        {
            int pair = leg / LEGS_PER_PAIR;
            float cycle = CycleOf(leg);
            float strength = Mathf.Lerp(settings.IdlePaddleShare, FULL_WEIGHT, _moveShare);

            // Минус у косинуса: пока лапа вверху (синус больше нуля), она идёт вперёд, внизу — толкает назад.
            if (pair == FRONT_PAIR)
            {
                Vector3 frontCircle = new Vector3(0f, settings.FrontLift * math.sin(cycle), -settings.FrontReach * math.cos(cycle));

                return Vector3.forward * settings.FrontForward + frontCircle * strength;
            }

            Vector3 hindSweep = new Vector3(0f, settings.HindLift * math.max(math.sin(cycle), 0f), -settings.HindKick * math.cos(cycle));

            return Vector3.forward * settings.HindForward + hindSweep * strength;
        }

        private Vector3[] CaptureFeet(CreatureBody body)
        {
            if (_feetBefore.Length != body.FootBones.Length)
                _feetBefore = new Vector3[body.FootBones.Length];

            Vector3[] feet = _feetBefore;

            for (int leg = 0; leg < body.FootBones.Length; leg++)
            {
                Transform foot = body.Rig.BoneOf(body.FootBones[leg]);
                feet[leg] = foot != null ? foot.position : Vector3.zero;
            }

            return feet;
        }
    }
}
