using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Вторичное движение персонажа: мах кистями, покачивание и наклон корпуса, присед
    /// при приземлении и поворот головы к взгляду.
    /// </summary>
    /// <remarks>
    /// Всё считается от фазы походки и от скорости — отдельных таймеров нет намеренно:
    /// таймер, живущий сам по себе, рано или поздно разъезжается с шагами, и руки начинают
    /// махать не в такт ногам.
    ///
    /// Класс знает только числа: точки в мире, углы и скорости. Ни костей, ни Unity-объектов,
    /// поэтому проверяется тестами без сцены — как и постановка стоп.
    ///
    /// <b>Зачем это вообще.</b> Персонаж с правильно поставленными стопами и висящими руками
    /// читается как скользящее туловище: ноги мелькают, остальное неподвижно. Мах, качание
    /// и присед стоят дешево, а дают ровно то ощущение живости, за которым сюда и шли.
    /// </remarks>
    public sealed class BodyMotion
    {
        private float3 _leftHand;
        private float3 _rightHand;
        private float _previousSpeed;
        private float _previousVerticalSpeed;
        private float _lean;
        private float _crouch;
        private float _headYaw;
        private float _headPitch;
        private bool _isInitialized;
        private bool _wasAirborne;

        /// <summary>Точка левой кисти в мире.</summary>
        public float3 LeftHand => _leftHand;

        /// <summary>Точка правой кисти в мире.</summary>
        public float3 RightHand => _rightHand;

        /// <summary>Насколько таз опущен относительно покоя: качание плюс присед.</summary>
        public float HipDrop { get; private set; }

        /// <summary>Наклон корпуса вперёд в радианах. Отрицательный — назад.</summary>
        public float Lean => _lean;

        /// <summary>Крен корпуса в радианах от фазы шага.</summary>
        public float Roll { get; private set; }

        /// <summary>
        /// Доворот головы <b>относительно курса корпуса</b>, в радианах.
        /// </summary>
        /// <remarks>
        /// Относительно, а не абсолютно, потому что корпус уже развёрнут: голова добирает
        /// то, что корпус не довернул. Именно эта разница и делает свободный прицел
        /// читаемым — корпус останавливается в мёртвой зоне доворота, и без головы
        /// персонаж выглядит косящим.
        /// </remarks>
        public float HeadYaw => _headYaw;

        /// <summary>
        /// Наклон головы в радианах: положительный смотрит вниз, как поворот вокруг X
        /// в Unity.
        /// </summary>
        /// <remarks>
        /// В отличие от курса, здесь нет «того, что не довернул корпус»: по вертикали корпус
        /// не поворачивается вовсе, и голова отрабатывает весь наклон взгляда сама — до своего
        /// предела.
        /// </remarks>
        public float HeadPitch => _headPitch;

        /// <summary>
        /// Считает один кадр вторичного движения.
        /// </summary>
        /// <param name="root">Ступни персонажа в мире.</param>
        /// <param name="rotation">Курс корпуса.</param>
        /// <param name="look">Куда смотрит игрок: курс и наклон в радианах.</param>
        /// <param name="velocity">Скорость видимого тела, включая вертикальную.</param>
        /// <param name="gaitPhase">Фаза походки от шагателя.</param>
        /// <param name="isAirborne">Летит ли персонаж.</param>
        /// <param name="scale">Масштаб модели: все смещения заданы в её единицах.</param>
        public void Update(
            float3 root,
            quaternion rotation,
            float2 look,
            float3 velocity,
            float gaitPhase,
            bool isAirborne,
            float scale,
            float deltaTime,
            CharacterAnimationSettings settings)
        {
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            float swingShare = math.saturate(speed / math.max(settings.HandSwingFullSpeed, math.EPSILON));

            UpdateLean(speed, deltaTime, settings);
            UpdateCrouch(velocity.y, isAirborne, deltaTime, scale, settings);
            UpdateHead(MovementStep.YawOf(rotation), look, deltaTime, settings);

            // Кисти ходят в противофазе ногам: полуоборот фазы между ними, и правая рука
            // идёт вперёд вместе с левой ногой.
            float leftSwing = math.sin(gaitPhase * 2f * math.PI + math.PI) * settings.HandSwingAmplitude * swingShare * scale;
            float rightSwing = -leftSwing;

            float bob = math.sin(gaitPhase * 4f * math.PI) * settings.BobHeight * swingShare * scale;

            HipDrop = _crouch - bob;
            Roll = math.sin(gaitPhase * 2f * math.PI) * math.radians(settings.RollDegrees) * swingShare;

            float3 leftTarget = HandTargetOf(root, rotation, -settings.HandSideOffset, leftSwing, scale, settings);
            float3 rightTarget = HandTargetOf(root, rotation, settings.HandSideOffset, rightSwing, scale, settings);

            if (_isInitialized == false)
            {
                _isInitialized = true;
                _leftHand = leftTarget;
                _rightHand = rightTarget;

                return;
            }

            _leftHand = FootStepper.SmoothedTowards(_leftHand, leftTarget, deltaTime, settings.HandTimeConstant);
            _rightHand = FootStepper.SmoothedTowards(_rightHand, rightTarget, deltaTime, settings.HandTimeConstant);
        }

        /// <summary>Желаемая точка кисти: сбоку от тела, на своей высоте, со сдвигом маха.</summary>
        private static float3 HandTargetOf(
            float3 root,
            quaternion rotation,
            float sideOffset,
            float swing,
            float scale,
            CharacterAnimationSettings settings)
        {
            float3 local = new float3(sideOffset * scale, settings.HandHeight * scale, swing);

            return root + math.mul(rotation, local);
        }

        /// <remarks>
        /// Разница считается <b>свёрнутой</b> в ±180°, и это обязательно: курс корпуса
        /// приходит кватернионом, то есть уже свёрнутым, а угол взгляда копится клиентом
        /// без свёртки. Несвёрнутая разница дала бы голову, вывернутую на несколько оборотов.
        ///
        /// Сглаживание тут не украшение: у зрителя чужого персонажа угол взгляда приезжает
        /// синхронизируемым полем, то есть ступеньками, и без сглаживания голова дёргалась бы
        /// на каждой посылке.
        /// </remarks>
        private void UpdateHead(float bodyYaw, float2 look, float deltaTime, CharacterAnimationSettings settings)
        {
            float yawLimit = math.radians(settings.MaxHeadYawDegrees);
            float pitchLimit = math.radians(settings.MaxHeadPitchDegrees);

            float desiredYaw = math.clamp(FootStepper.WrappedAngle(look.x - bodyYaw), -yawLimit, yawLimit);
            float desiredPitch = math.clamp(look.y, -pitchLimit, pitchLimit);

            _headYaw = FootStepper.SmoothedAngleTowards(_headYaw, desiredYaw, deltaTime, settings.HeadTimeConstant);
            _headPitch = FootStepper.SmoothedAngleTowards(_headPitch, desiredPitch, deltaTime, settings.HeadTimeConstant);
        }

        /// <remarks>
        /// Наклон считается от изменения скорости, а не от самой скорости: на ровном бегу
        /// тело стоит прямо, а кренится в момент разгона и торможения. Сглаживание нужно
        /// затем, что ускорение по кадрам шумное.
        /// </remarks>
        private void UpdateLean(float speed, float deltaTime, CharacterAnimationSettings settings)
        {
            if (deltaTime <= 0f)
                return;

            float acceleration = (speed - _previousSpeed) / deltaTime;

            _previousSpeed = speed;

            float limit = math.radians(settings.MaxLeanDegrees);
            float desired = math.clamp(
                math.radians(acceleration * settings.LeanDegreesPerAcceleration),
                -limit,
                limit);

            _lean = FootStepper.SmoothedAngleTowards(_lean, desired, deltaTime, settings.LeanTimeConstant);
        }

        /// <remarks>
        /// Присед заводится в момент касания земли и распрямляется линейно за отведённое время.
        /// Глубина — от скорости падения: спрыгнул с уступа мягко, свалился с горы глубоко.
        /// </remarks>
        private void UpdateCrouch(float verticalSpeed, bool isAirborne, float deltaTime, float scale, CharacterAnimationSettings settings)
        {
            if (isAirborne)
            {
                _previousVerticalSpeed = verticalSpeed;
                _wasAirborne = true;
                _crouch = math.max(_crouch - deltaTime / math.max(settings.CrouchRecoverySeconds, math.EPSILON) * settings.MaxLandingCrouch * scale, 0f);

                return;
            }

            if (_wasAirborne)
            {
                _wasAirborne = false;

                float fallSpeed = math.max(-_previousVerticalSpeed, 0f);

                _crouch = math.min(
                    fallSpeed * settings.LandingCrouchPerFallSpeed * scale,
                    settings.MaxLandingCrouch * scale);

                return;
            }

            _crouch = math.max(_crouch - deltaTime / math.max(settings.CrouchRecoverySeconds, math.EPSILON) * settings.MaxLandingCrouch * scale, 0f);
        }
    }
}
