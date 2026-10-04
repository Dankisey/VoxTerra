using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Поза плывущего игрока: корпус ложится вдоль движения, руки гребут, ноги работают. Корень и симуляция не меняются.</summary>
    /// <remarks>
    /// Снимаемый слой, как посадка Stagger: перед кадром кости возвращаются. На месте тело держится стоя и подгребает
    /// руками перед грудью; в движении ложится вдоль скорости — у поверхности не дальше предела, чтобы голова
    /// оставалась над водой, под водой целиком, головой вперёд. Корпус поворачивается вокруг точки выше таза:
    /// лёжа тело лежит у поверхности, а не у ступней своей коробки. Ноги свисают из таза чуть согнутыми и бьют
    /// поворотом стопы. Удар и выстрел плавно выпрямляют корпус и забирают руки — пловец бьёт стоя, —
    /// а ноги продолжают работать. Гребок идёт по времени, чаще на скорости: у воды нет опоры, от которой мерить шаги.
    /// </remarks>
    public sealed class CharacterSwimPose
    {
        private const float NO_WEIGHT = 0f;
        private const float FULL_WEIGHT = 1f;
        private const float MIN_SECONDS = 0.01f;
        private const float ARMS_BUSY_WEIGHT = 0.5f;
        private const float STILL_SPEED = 0.05f;
        private const float UPRIGHT_DEGREES = 0f;
        private const float FLAT_DEGREES = 90f;
        private const float HEAD_DOWN_DEGREES = 180f;
        private const float ONE_CYCLE = 1f;
        private const float HALF_CYCLE = 0.5f;
        private const float FULL_TURN = 2f * math.PI;
        private const float QUARTER_TURN = 0.5f * math.PI;
        private const float LEFT = -1f;
        private const float RIGHT = 1f;

        /// <summary>Сколько глубины гребка остаётся рукам над спиной, когда они возвращаются вперёд.</summary>
        private const float RECOVERY_DEPTH_SHARE = 0.3f;

        /// <summary>Насколько ниже плеч держатся кисти, подгребающие на месте, в метрах.</summary>
        private const float TREAD_HAND_DROP = 0.15f;

        private const int HIPS = 0;
        private const int SPINE = 1;
        private const int CHEST = 2;
        private const int NECK = 3;
        private const int HEAD = 4;
        private const int LEFT_HAND = 5;
        private const int RIGHT_HAND = 6;
        private const int LEFT_FOOT = 7;
        private const int RIGHT_FOOT = 8;

        private static readonly CreatureBone[] _bones =
        {
            CreatureBone.Hips,
            CreatureBone.Spine,
            CreatureBone.Chest,
            CreatureBone.Neck,
            CreatureBone.Head,
            CreatureBone.LeftHand,
            CreatureBone.RightHand,
            CreatureBone.LeftFoot,
            CreatureBone.RightFoot
        };

        private readonly Vector3[] _localPositions = new Vector3[_bones.Length];
        private readonly Quaternion[] _localRotations = new Quaternion[_bones.Length];
        private readonly Vector3[] _worldPositions = new Vector3[_bones.Length];
        private readonly Quaternion[] _worldRotations = new Quaternion[_bones.Length];

        private float _fadeShare;
        private float _actionShare;
        private float _leanDegrees;
        private float _moveShare;
        private float _strokePhase;
        private float _bobPhase;
        private Vector3 _lastRoot;
        private bool _hasLastRoot;
        private bool _hasAppliedPose;

        /// <summary>Вес корпуса и рук: его забирает удар или выстрел.</summary>
        public float Weight => LegsWeight * (FULL_WEIGHT - math.smoothstep(NO_WEIGHT, FULL_WEIGHT, _actionShare));

        /// <summary>Вес ног: работают всё время, пока тело в воде.</summary>
        public float LegsWeight => math.smoothstep(NO_WEIGHT, FULL_WEIGHT, _fadeShare);

        /// <summary>Руки заняты гребками: оружие на это время визуально убрано.</summary>
        public bool IsStroking => Weight > ARMS_BUSY_WEIGHT;

        /// <param name="isHeadUnderWater">Голова под водой: тело ложится вдоль движения целиком, а не до предела поверхности.</param>
        public void Advance(
            bool isSwimming,
            bool isDead,
            float actionWeight,
            Vector3 root,
            Quaternion rotation,
            bool isHeadUnderWater,
            float deltaTime,
            CharacterSwimPoseSettings settings
        )
        {
            if (isDead)
            {
                _fadeShare = NO_WEIGHT;

                return;
            }

            float frameSeconds = math.max(deltaTime, 0f);
            float fadeSeconds = isSwimming ? settings.EnterSeconds : settings.ExitSeconds;
            float fadeStep = frameSeconds / math.max(fadeSeconds, MIN_SECONDS);

            float actionStep = frameSeconds / math.max(settings.ActionBlendSeconds, MIN_SECONDS);

            _fadeShare = Mathf.MoveTowards(_fadeShare, isSwimming ? FULL_WEIGHT : NO_WEIGHT, fadeStep);
            _actionShare = Mathf.MoveTowards(_actionShare, math.saturate(actionWeight), actionStep);

            Vector3 velocity = MeasureVelocity(root, frameSeconds);
            _moveShare = math.saturate(velocity.magnitude / settings.FullStrokeSpeed);

            float wantedLean = WantedLeanOf(velocity, rotation, isHeadUnderWater, settings);
            float leanStep = math.saturate(frameSeconds / settings.LeanTimeConstant);
            _leanDegrees = Mathf.Lerp(_leanDegrees, wantedLean, leanStep);

            float cycleSeconds = Mathf.Lerp(settings.TreadSeconds, settings.StrokeSeconds, _moveShare);
            _strokePhase = (_strokePhase + frameSeconds / cycleSeconds) % ONE_CYCLE;
            _bobPhase = (_bobPhase + frameSeconds / settings.BobSeconds) % ONE_CYCLE;
        }

        /// <summary>Возвращает кости, которые слой изменил в прошлом кадре, перед обычной процедурной позой.</summary>
        public void RestorePose(CreatureRigView rig)
        {
            if (_hasAppliedPose == false)
                return;

            for (int index = 0; index < _bones.Length; index++)
            {
                Transform bone = rig.BoneOf(_bones[index]);

                if (bone != null)
                    bone.SetLocalPositionAndRotation(_localPositions[index], _localRotations[index]);
            }

            _hasAppliedPose = false;
        }

        /// <remarks>Корпус — до кистей и стоп: они дети таза, и сдвинутый после таз унёс бы их.</remarks>
        public void Apply(CreatureRigView rig, in CharacterProportions body, CharacterSwimPoseSettings settings)
        {
            RestorePose(rig);

            if (LegsWeight <= NO_WEIGHT)
                return;

            CapturePose(rig);

            Transform root = rig.transform;
            Quaternion leanInRoot = Quaternion.AngleAxis(_leanDegrees, Vector3.right);
            Quaternion lean = root.rotation * leanInRoot;
            float headLean = _leanDegrees * (FULL_WEIGHT - settings.HeadUpShare);
            Quaternion headTurn = root.rotation * Quaternion.AngleAxis(headLean, Vector3.right);
            Quaternion neckTurn = Quaternion.Slerp(lean, headTurn, HALF_CYCLE);

            PlaceHips(rig, root, leanInRoot, lean, settings);
            Bob(rig, body, settings);
            Turn(rig, SPINE, lean * rig.RestRotationOf(CreatureBone.Spine));
            Turn(rig, CHEST, lean * rig.RestRotationOf(CreatureBone.Chest));
            Turn(rig, NECK, neckTurn * rig.RestRotationOf(CreatureBone.Neck));
            Turn(rig, HEAD, headTurn * rig.RestRotationOf(CreatureBone.Head));

            Vector3 bodyUp = lean * Vector3.up;
            Vector3 belly = lean * Vector3.forward;
            PlaceHand(rig, body, settings, LEFT_HAND, CreatureBone.LeftUpperArm, LEFT, bodyUp, belly, lean);
            PlaceHand(rig, body, settings, RIGHT_HAND, CreatureBone.RightUpperArm, RIGHT, bodyUp, belly, lean);
            PlaceFoot(rig, body, settings, LEFT_FOOT, LEFT);
            PlaceFoot(rig, body, settings, RIGHT_FOOT, RIGHT);
            _hasAppliedPose = true;
        }

        public void Reset(CreatureRigView rig)
        {
            RestorePose(rig);
            _fadeShare = NO_WEIGHT;
            _actionShare = NO_WEIGHT;
            _leanDegrees = UPRIGHT_DEGREES;
            _hasLastRoot = false;
        }

        private Vector3 MeasureVelocity(Vector3 root, float frameSeconds)
        {
            Vector3 velocity = _hasLastRoot && frameSeconds > 0f ? (root - _lastRoot) / frameSeconds : Vector3.zero;
            _lastRoot = root;
            _hasLastRoot = true;

            return velocity;
        }

        /// <remarks>
        /// Наклон от вертикали вдоль движения: вперёд по горизонтали — плашмя, вверх — стоя, вниз — головой вниз.
        /// Назад тело не ложится на спину: плывущий спиной вперёд держится стоя.
        /// </remarks>
        private static float WantedLeanOf(Vector3 velocity, Quaternion rotation, bool isHeadUnderWater, CharacterSwimPoseSettings settings)
        {
            if (velocity.magnitude < STILL_SPEED)
                return settings.TreadLeanDegrees;

            Vector3 forward = rotation * Vector3.forward;
            float ahead = Vector3.Dot(new Vector3(velocity.x, 0f, velocity.z), new Vector3(forward.x, 0f, forward.z).normalized);
            float elevationDegrees = math.degrees(math.atan2(velocity.y, ahead));
            float alongMotion = math.clamp(FLAT_DEGREES - elevationDegrees, UPRIGHT_DEGREES, HEAD_DOWN_DEGREES);

            if (isHeadUnderWater == false)
                alongMotion = math.min(alongMotion, settings.SurfaceMaxLeanDegrees);

            float moveShare = math.saturate(velocity.magnitude / settings.FullStrokeSpeed);

            return Mathf.Lerp(settings.TreadLeanDegrees, alongMotion, moveShare);
        }

        private void PlaceHips(CreatureRigView rig, Transform root, Quaternion leanInRoot, Quaternion lean, CharacterSwimPoseSettings settings)
        {
            Transform hips = rig.BoneOf(CreatureBone.Hips);

            if (hips == null)
                return;

            Vector3 pivot = Vector3.up * settings.BodyPivotHeight;
            Vector3 restHips = rig.RestPositionOf(CreatureBone.Hips);
            Vector3 target = root.TransformPoint(pivot + leanInRoot * (restHips - pivot));

            hips.SetPositionAndRotation(
                Vector3.Lerp(_worldPositions[HIPS], target, Weight),
                Quaternion.Slerp(_worldRotations[HIPS], lean * rig.RestRotationOf(CreatureBone.Hips), Weight)
            );
        }

        /// <summary>Тело покачивается на воде вверх-вниз; и во время удара — ноги и корпус в воде остаются.</summary>
        private void Bob(CreatureRigView rig, in CharacterProportions body, CharacterSwimPoseSettings settings)
        {
            Transform hips = rig.BoneOf(CreatureBone.Hips);

            if (hips == null)
                return;

            float rise = settings.BobHeight * body.Scale * math.sin(FULL_TURN * _bobPhase) * LegsWeight;
            hips.position += Vector3.up * rise;
        }

        /// <remarks>
        /// Кроль: кисть уходит вперёд по телу, тянет под животом назад и возвращается над спиной; руки — в противофазе.
        /// На месте кисти подгребают перед грудью вбок. Между ними — смесь по скорости.
        /// </remarks>
        private void PlaceHand(
            CreatureRigView rig,
            in CharacterProportions body,
            CharacterSwimPoseSettings settings,
            int index,
            CreatureBone shoulderBone,
            float side,
            Vector3 bodyUp,
            Vector3 belly,
            Quaternion lean
        )
        {
            Transform shoulder = rig.BoneOf(shoulderBone);
            Transform hand = rig.BoneOf(_bones[index]);

            if (shoulder == null || hand == null)
                return;

            Vector3 right = rig.transform.right;
            float cycle = FULL_TURN * (_strokePhase + (side > 0f ? HALF_CYCLE : 0f));
            float pull = math.sin(cycle);
            float depth = pull > 0f ? pull : pull * RECOVERY_DEPTH_SHARE;
            Vector3 stroke = bodyUp * (settings.StrokeReach * math.cos(cycle))
                + belly * (settings.StrokeDepth * depth)
                + right * (side * settings.HandSide);
            Vector3 tread = belly * settings.TreadHandForward
                + right * (side * (settings.HandSide + settings.TreadHandSweep * math.sin(cycle)))
                - bodyUp * TREAD_HAND_DROP;
            Vector3 target = shoulder.position + Vector3.Lerp(tread, stroke, _moveShare) * body.Scale;
            Vector3 limited = (Vector3)FootStepper.WithinJointReach(Vector3.Lerp(_worldPositions[index], target, Weight), shoulder.position, body.ArmReach);
            Quaternion rotation = lean * rig.RestRotationOf(_bones[index]);

            hand.SetPositionAndRotation(limited, Quaternion.Slerp(_worldRotations[index], rotation, Weight));
        }

        /// <summary>Нога свисает из таза вниз-назад, чуть согнута, и бьёт ходом и поворотом стопы.</summary>
        /// <remarks>
        /// Оси — таза, а не корня: в стойке лучника таз повёрнут боком, и удар вдоль корня выглядел бы приставным
        /// шагом. У лежащего тела нога немного провисает к низу, иначе стопы торчали бы над водой. Видимых бедра
        /// и голени нет, поэтому удар читается стопой: она ходит вдоль живота и поворачивается вокруг щиколотки —
        /// верхней задней кромки, а не своего центра: машет носок, щиколотка идёт по ходу ноги.
        /// </remarks>
        private void PlaceFoot(CreatureRigView rig, in CharacterProportions body, CharacterSwimPoseSettings settings, int index, float side)
        {
            Transform hips = rig.BoneOf(CreatureBone.Hips);
            Transform foot = rig.BoneOf(_bones[index]);

            if (hips == null || foot == null)
                return;

            Quaternion bodyFrame = hips.rotation * Quaternion.Inverse(rig.RestRotationOf(CreatureBone.Hips));
            Vector3 bodyDown = bodyFrame * Vector3.down;
            Vector3 bodyBack = bodyFrame * Vector3.back;
            Vector3 belly = bodyFrame * Vector3.forward;
            Vector3 right = bodyFrame * Vector3.right;
            Vector3 legDirection = (Vector3.Lerp(bodyDown, Vector3.down, settings.LegSagShare) + bodyBack * settings.LegBackShare).normalized;

            float cycle = FULL_TURN * (_strokePhase * settings.KicksPerStroke + (side > 0f ? HALF_CYCLE : 0f));
            float kick = math.sin(cycle);
            float travel = Mathf.Lerp(settings.TreadKickTravel, settings.KickTravel, _moveShare) * body.Scale;
            float kickDegrees = Mathf.Lerp(settings.TreadKickDegrees, settings.KickDegrees, _moveShare);

            Vector3 ankle = hips.position
                + legDirection * (body.LegReach * settings.LegLengthShare)
                + right * (side * body.StanceHalfWidth)
                + belly * (travel * kick);
            Vector3 reachableAnkle = (Vector3)FootStepper.WithinJointReach(ankle, hips.position, body.LegReach);
            // Стопа запаздывает за ходом на четверть цикла, как хлыст: в той же фазе поворот вокруг щиколотки гасил бы ход.
            float whip = math.sin(cycle - QUARTER_TURN);
            Quaternion pitch = Quaternion.AngleAxis(settings.PointDegrees + kickDegrees * whip, Vector3.right);
            Vector3 ankleFromFoot = new Vector3(0f, body.AnkleHeight, -settings.AnkleBack * body.Scale);
            Vector3 target = reachableAnkle - bodyFrame * (pitch * ankleFromFoot);
            Quaternion rotation = bodyFrame * pitch * rig.RestRotationOf(_bones[index]);

            foot.SetPositionAndRotation(
                Vector3.Lerp(_worldPositions[index], target, LegsWeight),
                Quaternion.Slerp(_worldRotations[index], rotation, LegsWeight)
            );
        }

        private void CapturePose(CreatureRigView rig)
        {
            for (int index = 0; index < _bones.Length; index++)
            {
                Transform bone = rig.BoneOf(_bones[index]);

                if (bone == null)
                    continue;

                _localPositions[index] = bone.localPosition;
                _localRotations[index] = bone.localRotation;
                _worldPositions[index] = bone.position;
                _worldRotations[index] = bone.rotation;
            }
        }

        private void Turn(CreatureRigView rig, int index, Quaternion rotation)
        {
            Transform bone = rig.BoneOf(_bones[index]);

            if (bone != null)
                bone.rotation = Quaternion.Slerp(_worldRotations[index], rotation, Weight);
        }
    }
}
