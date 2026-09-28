using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Корпус летящего существа: крен в поворот, наклон носом по скорости и подъём на каждом взмахе вниз.</summary>
    /// <remarks>
    /// Скорость и разворот мерит сам по смещению корня, как шагатель, — о причине движения не знает ничего.
    /// Корпус поворачивается вокруг плечевых суставов крыльев: тело висит на крыльях, и наклон вокруг таза
    /// уводил бы крылья вниз вместе с носом.
    /// </remarks>
    public sealed class FlightAttitude
    {
        private const float FULL_TURN = 2f * math.PI;

        private readonly WingAnimationSettings _settings;
        private readonly Vector3 _pivotRest;

        private Vector3 _previousRoot;
        private float _previousYaw;
        private bool _isMeasured;
        private float _speed;
        private float _bankDegrees;
        private float _pitchDegrees;

        /// <param name="pivotRest">Точка, вокруг которой наклоняется корпус, в осях корня в позе покоя.</param>
        public FlightAttitude(WingAnimationSettings settings, Vector3 pivotRest)
        {
            _settings = settings;
            _pivotRest = pivotRest;
        }

        /// <summary>Горизонтальная скорость полёта за прошлый кадр, м/с.</summary>
        public float Speed => _speed;

        /// <summary>Крен вправо в градусах: правое крыло ниже левого.</summary>
        public float BankDegrees => _bankDegrees;

        /// <summary>Наклон носом вниз в градусах.</summary>
        public float PitchDegrees => _pitchDegrees;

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
            float wantedPitch = math.min(speed * _settings.PitchPerSpeed, _settings.MaxPitchDegrees);

            _speed = speed;
            _bankDegrees = FootStepper.SmoothedScalar(_bankDegrees, wantedBank, deltaTime, _settings.AttitudeTimeConstant);
            _pitchDegrees = FootStepper.SmoothedScalar(_pitchDegrees, wantedPitch, deltaTime, _settings.AttitudeTimeConstant);

            Remember(position, yaw);
        }

        /// <summary>Ставит таз так, чтобы корпус накренился и наклонился вокруг плеч крыльев и приподнялся на взмахе.</summary>
        /// <param name="flapPhase">Доля взмаха: корпус выше всего, когда крылья внизу.</param>
        public void Apply(CharacterRigView rig, float flapPhase)
        {
            CreatureBone rootBone = rig.Definition.RootBone;
            Transform hips = rig.BoneOf(rootBone);

            if (hips == null)
                return;

            Transform root = rig.transform;
            Quaternion attitude = Quaternion.AngleAxis(-_bankDegrees, Vector3.forward) * Quaternion.AngleAxis(_pitchDegrees, Vector3.right);
            Vector3 hipsFromPivot = rig.RestPositionOf(rootBone) - _pivotRest;
            Vector3 bob = Vector3.up * (_settings.BodyBobHeight * -math.sin(FULL_TURN * flapPhase));
            Vector3 hipsLocal = _pivotRest + attitude * hipsFromPivot + bob;

            hips.SetPositionAndRotation(root.TransformPoint(hipsLocal), root.rotation * attitude * rig.RestRotationOf(rootBone));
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
