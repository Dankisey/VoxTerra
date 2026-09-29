using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Корпус и лапы летящего существа: наклон по скорости, крен в поворот, качание в такт взмахам.</summary>
    /// <remarks>
    /// Как у летучей мыши: в зависании корпус задран носом вверх и к крейсерской скорости выравнивается,
    /// таз ходит за крыльями, лапы тянутся назад — перепонка идёт от крыла к лодыжкам, — а голова
    /// держится ровно. Скорость и разворот мерит сам по смещению корня, о причине движения не знает ничего.
    /// Корпус поворачивается вокруг плеч крыльев: тело висит на них.
    /// </remarks>
    public sealed class FlightAttitude
    {
        private const float FULL_TURN = 2f * math.PI;

        private readonly WingAnimationSettings _settings;
        private readonly Vector3 _pivotRest;
        private readonly CreatureLimb[] _legs;

        private Vector3 _previousRoot;
        private float _previousYaw;
        private bool _isMeasured;
        private float _speed;
        private float _bankDegrees;
        private float _noseUpDegrees;

        /// <param name="pivotRest">Точка, вокруг которой наклоняется корпус, в осях корня в позе покоя.</param>
        public FlightAttitude(WingAnimationSettings settings, Vector3 pivotRest, IReadOnlyList<CreatureLimb> legs)
        {
            _settings = settings;
            _pivotRest = pivotRest;
            _legs = new CreatureLimb[legs.Count];

            for (int index = 0; index < legs.Count; index++)
                _legs[index] = legs[index];

            _noseUpDegrees = settings.HoverPitchDegrees;
        }

        /// <summary>Горизонтальная скорость полёта за прошлый кадр, м/с.</summary>
        public float Speed => _speed;

        /// <summary>Крен вправо в градусах: правое крыло ниже левого.</summary>
        public float BankDegrees => _bankDegrees;

        /// <summary>Наклон носом вверх в градусах, без качания от взмахов.</summary>
        public float NoseUpDegrees => _noseUpDegrees;

        public void Measure(Transform root, float deltaTime)
        {
            Vector3 position = root.position;
            float yaw = MovementYawOf(root);

            if (_isMeasured == false || deltaTime <= 0f)
            {
                Remember(position, yaw);

                return;
            }

            Vector3 shift = position - _previousRoot;
            float speed = new Vector2(shift.x, shift.z).magnitude / deltaTime;
            float turnRate = FootStepper.WrappedAngle(yaw - _previousYaw) / deltaTime;

            // Крен уравновешивает центростремительное ускорение: скорость на угловую скорость.
            float sidewaysAcceleration = speed * turnRate;
            float wantedBank = math.clamp(sidewaysAcceleration * _settings.BankPerAcceleration, -_settings.MaxBankDegrees, _settings.MaxBankDegrees);
            float cruiseShare = math.saturate(speed / _settings.CruiseSpeed);
            float wantedNoseUp = math.lerp(_settings.HoverPitchDegrees, _settings.CruisePitchDegrees, cruiseShare);

            _speed = speed;
            _bankDegrees = FootStepper.SmoothedScalar(_bankDegrees, wantedBank, deltaTime, _settings.AttitudeTimeConstant);
            _noseUpDegrees = FootStepper.SmoothedScalar(_noseUpDegrees, wantedNoseUp, deltaTime, _settings.AttitudeTimeConstant);

            Remember(position, yaw);
        }

        /// <summary>Ставит таз, голову и лапы на этот кадр полёта.</summary>
        /// <param name="flapPhase">Доля взмаха, ноль — крылья наверху: корпус ниже всего наверху взмаха и выше всего внизу.</param>
        public void Apply(CharacterRigView rig, float flapPhase)
        {
            float beat = -math.cos(FULL_TURN * flapPhase);

            PlaceBody(rig, beat);
            KeepHeadLevel(rig);
            TrailLegs(rig, beat);
        }

        /// <summary>Наклоняет и кренит корпус вокруг плеч крыльев и поднимает его на взмахе вниз.</summary>
        private void PlaceBody(CharacterRigView rig, float beat)
        {
            CreatureBone rootBone = rig.Definition.RootBone;
            Transform hips = rig.BoneOf(rootBone);

            if (hips == null)
                return;

            Transform root = rig.transform;
            float noseUp = _noseUpDegrees + _settings.BodyRockDegrees * beat;
            Quaternion attitude = Quaternion.AngleAxis(-_bankDegrees, Vector3.forward) * Quaternion.AngleAxis(-noseUp, Vector3.right);
            Vector3 hipsFromPivot = rig.RestPositionOf(rootBone) - _pivotRest;
            Vector3 bob = Vector3.up * (_settings.BodyBobHeight * beat);
            Vector3 hipsLocal = _pivotRest + attitude * hipsFromPivot + bob;

            hips.SetPositionAndRotation(root.TransformPoint(hipsLocal), root.rotation * attitude * rig.RestRotationOf(rootBone));
        }

        /// <summary>Голова смотрит почти ровно вперёд, пока корпус качается: так её держат и птицы, и мыши.</summary>
        private void KeepHeadLevel(CharacterRigView rig)
        {
            Transform head = rig.BoneOf(CreatureBone.Head);

            if (head == null)
                return;

            Quaternion level = rig.transform.rotation * rig.RestRotationOf(CreatureBone.Head);

            head.rotation = Quaternion.Slerp(head.rotation, level, _settings.HeadSteadyShare);
        }

        /// <summary>Отводит лапы назад и в стороны и качает их вслед за крыльями.</summary>
        private void TrailLegs(CharacterRigView rig, float beat)
        {
            float trail = _settings.LegTrailDegrees - _settings.LegSwingDegrees * beat;

            foreach (CreatureLimb leg in _legs)
            {
                float outward = leg.Side == CreatureBodySide.Left ? -1f : 1f;

                // Назад — вокруг оси вбок, в сторону — вокруг оси вперёд: висящая вниз нога от положительного угла уходит вправо.
                Quaternion splayed = Quaternion.AngleAxis(_settings.LegSplayDegrees * outward, Vector3.forward);
                Quaternion trailed = Quaternion.AngleAxis(trail, Vector3.right);

                rig.TurnFromRest(leg.Root, splayed * trailed);
            }
        }

        private void Remember(Vector3 position, float yaw)
        {
            _previousRoot = position;
            _previousYaw = yaw;
            _isMeasured = true;
        }

        private static float MovementYawOf(Transform root)
        {
            Vector3 forward = root.forward;

            return math.atan2(forward.x, forward.z);
        }
    }
}
