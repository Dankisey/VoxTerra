using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Вторичное движение персонажа: мах кистями, качание и наклон корпуса, присед, в бою голова за взглядом.</summary>
    /// <remarks>
    /// Всё идёт от фазы походки и скорости, своих таймеров нет — кроме дыхания, которое обязано работать,
    /// когда походки нет. Кисть — маятник на плече с зазором до торса, плечо едет вместе с тазом.
    /// Только числа, без костей: проверяется тестами без сцены. Причины чисел — в <c>locomotion-debug-log.md</c>.
    /// </remarks>
    public sealed class BodyMotion
    {
        /// <summary>С какой доли скорости прыжок отклоняет корпус: стоя с одной ноги не оттолкнуться.</summary>
        private const float MIN_JUMP_ROLL_SHARE = 0.25f;

        /// <summary>Корпус подпрыгивает на каждом шаге — дважды за цикл походки, то есть четыре полуоборота.</summary>
        private const float BOB_HALF_TURNS_PER_CYCLE = 4f;

        /// <summary>Одна волна — два полуоборота: крен, мах рук и вдох идут одной волной на цикл.</summary>
        private const float HALF_TURNS_PER_WAVE = 2f;

        private const float LEFT = -1f;
        private const float RIGHT = 1f;
        private const float ON = 1f;
        private const float OFF = 0f;
        private const float WHOLE = 1f;

        private float3 _leftHand;
        private float3 _rightHand;

        // Кисти сглаживаются в осях тела, а не в мире: в мире догон отставал на бегу боком на 0.3 м — сквозь торс.
        private float3 _leftLocalHand;
        private float3 _rightLocalHand;
        private float _bob;
        private float _roll;
        private float _previousSpeed;
        private float _previousVerticalSpeed;
        private float _lean;
        private float _crouch;
        private float _airShare;
        private float _headYaw;
        private float _headPitch;
        private float _dodgePoseShare;
        private float2 _dodgeLocalDirection;
        private float _dodgeLeanRadians;
        private float _breathTime;
        private float _jumpRoll;
        private float _jumpRollSign = 1f;
        private float _jumpRollShare;
        private bool _isInitialized;
        private bool _wasAirborne;
        private bool _wasAirborneForRoll;

        public float3 LeftHand => _leftHand;
        public float3 RightHand => _rightHand;

        /// <summary>Насколько таз опущен относительно покоя: качание, присед и дыхание.</summary>
        public float HipDrop { get; private set; }

        /// <summary>Наклон корпуса вперёд в радианах. Отрицательный — назад.</summary>
        public float Lean => _lean + DodgeLean;

        /// <summary>Крен корпуса в радианах.</summary>
        public float Roll { get; private set; }

        /// <summary>Смещение головы от курса корпуса, радианы.</summary>
        public float HeadYaw => _headYaw;

        public float HeadPitch => _headPitch;

        /// <summary>Насколько процедурная поза рывка сейчас видима.</summary>
        public float DodgePoseShare => _dodgePoseShare;

        private float DodgeLean => _dodgeLocalDirection.y * _dodgePoseShare * _dodgeLeanRadians;
        private float DodgeRoll => -_dodgeLocalDirection.x * _dodgePoseShare * _dodgeLeanRadians;

        /// <summary>Считает один кадр вторичного движения.</summary>
        /// <param name="root">Ступни персонажа в мире.</param>
        /// <param name="look">Куда смотрит игрок: курс и наклон в радианах.</param>
        /// <param name="isCombatMode">В бою голова следует за взглядом, в свободном режиме — за телом.</param>
        /// <param name="velocity">Скорость видимого тела, включая вертикальную.</param>
        /// <param name="isAirborne">Летит ли персонаж — флаг из симуляции.</param>
        public void Update(
            float3 root,
            quaternion rotation,
            float2 look,
            bool isCombatMode,
            float3 velocity,
            float gaitPhase,
            bool isAirborne,
            in CharacterProportions body,
            float deltaTime,
            CharacterAnimationSettings settings,
            bool isDodging = false,
            float dodgeYaw = 0f
        )
        {
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            float swingShare = math.saturate(speed / math.max(settings.Arms.HandSwingFullSpeed, math.EPSILON));
            float bodyYaw = MovementStep.YawOf(rotation);

            UpdateLean(speed, swingShare, deltaTime, settings);
            UpdateCrouch(velocity.y, isAirborne, deltaTime, body.Scale, settings);
            UpdateAirShare(isAirborne, deltaTime, settings);
            UpdateJumpRoll(isAirborne, swingShare, deltaTime, settings);

            float breath = BreathOf(swingShare, deltaTime, settings);
            UpdateHead(bodyYaw, look, isCombatMode, deltaTime, settings);
            UpdateDodgePose(isDodging, bodyYaw, dodgeYaw, deltaTime, settings);
            UpdateSway(gaitPhase, swingShare, breath, body, deltaTime, settings);
            UpdateHands(root, rotation, gaitPhase, swingShare, breath, body, deltaTime, settings);
        }

        /// <summary>Обрезает вектор от плеча до кисти длиной руки, не трогая направление.</summary>
        /// <remarks>
        /// Беговая поза, подъём и разведение складываются независимыми смещениями и уводили кисть на полторы
        /// длины руки. Обрезается только превышение: беговая кисть ближе полной длины намеренно — это локоть.
        /// </remarks>
        public static float3 WithinArmReach(float3 arm, in CharacterProportions body)
        {
            float length = math.length(arm);

            if (length <= body.ArmReach || length <= math.EPSILON)
                return arm;

            return arm * (body.ArmReach / length);
        }

        /// <remarks>
        /// Качание и крен сглаживаются: на быстрой походке крен доходит до шести герц, а подъём таза — до
        /// двенадцати, и несглаженные они читаются дребезгом. В воздухе качание гаснет, и место занимает
        /// крен отрыва — сложенные, они тянули корпус обратно весь полёт.
        /// </remarks>
        private void UpdateSway(
            float gaitPhase,
            float swingShare,
            float breath,
            in CharacterProportions body,
            float deltaTime,
            CharacterAnimationSettings settings
        )
        {
            float bobTarget = math.sin(gaitPhase * BOB_HALF_TURNS_PER_CYCLE * math.PI) * settings.Body.BobHeight * swingShare * body.Scale;
            float rollTarget = math.sin(gaitPhase * HALF_TURNS_PER_WAVE * math.PI) * math.radians(settings.Body.RollDegrees) * swingShare;

            _bob = FootStepper.SmoothedScalar(_bob, bobTarget, deltaTime, settings.Body.SwayTimeConstant);
            _roll = FootStepper.SmoothedScalar(_roll, rollTarget, deltaTime, settings.Body.SwayTimeConstant);

            HipDrop = _crouch - _bob - breath * settings.Body.BreathHeight * body.Scale;
            Roll = _roll * (WHOLE - _airShare) + DodgeRoll + _jumpRoll;
        }

        /// <remarks>
        /// Кисти в противофазе ногам: правая рука идёт вперёд с левой ногой. Подъём — одно число на обе позы:
        /// в воздухе руки идут выше, в покое их поднимает дыхание, а разведение поднять кисть не может.
        /// </remarks>
        private void UpdateHands(
            float3 root,
            quaternion rotation,
            float gaitPhase,
            float swingShare,
            float breath,
            in CharacterProportions body,
            float deltaTime,
            CharacterAnimationSettings settings
        )
        {
            ArmAnimationSettings arms = settings.Arms;
            float leftSwing = math.sin(gaitPhase * HALF_TURNS_PER_WAVE * math.PI + math.PI) * swingShare;
            float landShare = math.saturate(_crouch / math.max(settings.Body.MaxCrouch * body.Scale, math.EPSILON));
            float spread = math.radians(arms.AirArmSpreadDegrees) * _airShare + math.radians(arms.LandingArmSpreadDegrees) * landShare;
            float airSwing = math.radians(arms.AirArmSwingDegrees) * _airShare;
            float3 dodgeTrail = new float3(-_dodgeLocalDirection.x, 0f, -_dodgeLocalDirection.y)
                * settings.Pose.DodgeHandTrail * _dodgePoseShare * body.Scale;
            quaternion torso = math.mul(quaternion.RotateX(_lean), quaternion.RotateZ(_roll));
            float lift = (arms.AirArmLiftShare * _airShare + settings.Body.BreathHandLiftShare * breath) * body.ArmReach;

            float3 leftOffset = HandOffsetOf(torso, LEFT, leftSwing, swingShare, airSwing, spread, lift, body, settings);
            float3 rightOffset = HandOffsetOf(torso, RIGHT, -leftSwing, swingShare, airSwing, spread, lift, body, settings);
            float3 leftTarget = WithDodgeTrail(leftOffset, dodgeTrail, LEFT, body);
            float3 rightTarget = WithDodgeTrail(rightOffset, dodgeTrail, RIGHT, body);

            if (_isInitialized == false)
            {
                _isInitialized = true;
                _leftLocalHand = leftTarget;
                _rightLocalHand = rightTarget;
            }
            else
            {
                _leftLocalHand = FootStepper.SmoothedTowards(_leftLocalHand, leftTarget, deltaTime, arms.HandTimeConstant);
                _rightLocalHand = FootStepper.SmoothedTowards(_rightLocalHand, rightTarget, deltaTime, arms.HandTimeConstant);
            }

            _leftHand = root + math.mul(rotation, _leftLocalHand);
            _rightHand = root + math.mul(rotation, _rightLocalHand);
        }

        /// <summary>Желаемая точка кисти в осях тела: смесь висящего маятника и руки в движении.</summary>
        /// <remarks>
        /// Плечо едет с тазом и корпусом, от него — вектор до кисти, двумя способами, смешанными по скорости:
        /// без порога, который читался бы щелчком. Зазор до торса проверяется последним — внутрь тела кисти
        /// нельзя ни при каких числах.
        /// </remarks>
        private float3 HandOffsetOf(
            quaternion torso,
            float sideSign,
            float swing,
            float runShare,
            float airSwing,
            float extraSpread,
            float lift,
            in CharacterProportions body,
            CharacterAnimationSettings settings
        )
        {
            float3 hips = new float3(0f, body.HipHeight - HipDrop, 0f);
            float3 shoulderFromHips = new float3(sideSign * body.ShoulderHalfWidth, body.ShoulderHeight - body.HipHeight, 0f);
            float3 shoulder = hips + math.mul(torso, shoulderFromHips);

            float3 hanging = HangingArmOf(sideSign, swing, airSwing, extraSpread, body, settings);
            float3 running = RunningArmOf(sideSign, swing, airSwing, extraSpread, body, settings);
            float3 arm = WithinArmReach(math.lerp(hanging, running, runShare) + new float3(0f, lift, 0f), body);
            float3 local = shoulder + math.mul(torso, arm);

            // Висящая кисть опускается ниже, чем дотягивается рука: рука коротка, а кубику без локтя ломаться нечему.
            local.y -= settings.Arms.HandRestDrop * body.Scale * (WHOLE - runShare);
            local.x = OutsideTorso(local.x, sideSign, body);

            return local;
        }

        /// <summary>Вектор от плеча до кисти для висящей руки: маятник на полную длину.</summary>
        /// <remarks>Подъём на концах дуги придавлен: маятник дёргает кисть вверх вдвое чаще шагов, а локтя, который это гасит, нет.</remarks>
        private static float3 HangingArmOf(
            float sideSign,
            float swing,
            float airSwing,
            float extraSpread,
            in CharacterProportions body,
            CharacterAnimationSettings settings
        )
        {
            float spread = SpreadOf(body) + extraSpread;
            float angle = swing * math.radians(settings.Arms.HandSwingDegrees) + airSwing;
            float3 arm = new float3(sideSign * math.sin(spread), -math.cos(spread), 0f) * body.ArmReach;
            float3 swung = math.mul(quaternion.RotateX(angle), arm);

            swung.y = arm.y + (swung.y - arm.y) * settings.Arms.HandArcRise;

            return swung;
        }

        /// <summary>Вектор от плеча до кисти для руки в движении: согнутая рука, ход почти по горизонтали.</summary>
        /// <remarks>
        /// Поперечный ход — от зазора до торса: на выносе кисть приходит ровно на зазор, на отмахе уходит наружу,
        /// и рука идёт по диагонали. Воздух и разведение — линейными смещениями: вращать короткую руку нечем.
        /// </remarks>
        private static float3 RunningArmOf(
            float sideSign,
            float swing,
            float airSwing,
            float extraSpread,
            in CharacterProportions body,
            CharacterAnimationSettings settings
        )
        {
            ArmAnimationSettings arms = settings.Arms;
            float reach = body.ArmReach;
            float sideways = arms.RunSwingSidewaysShare * reach;
            float outward = math.max(body.HandClearance - body.ShoulderHalfWidth, 0f) + sideways;
            float x = sideSign * (outward - sideways * swing + math.sin(extraSpread) * reach);
            float y = -arms.RunHandDropShare * reach + arms.RunSwingRiseShare * reach * swing;
            float z = arms.RunHandForwardShare * reach + arms.RunSwingLengthShare * reach * swing + math.sin(airSwing) * reach;

            return new float3(x, y, z);
        }

        private static float3 WithDodgeTrail(float3 hand, float3 dodgeTrail, float sideSign, in CharacterProportions body)
        {
            hand += dodgeTrail;
            hand.x = OutsideTorso(hand.x, sideSign, body);

            return hand;
        }

        /// <summary>Держит кисть снаружи зазора до торса со своей стороны: кисть внутри тела — поломка, а не число.</summary>
        private static float OutsideTorso(float x, float sideSign, in CharacterProportions body)
        {
            return sideSign * math.max(x * sideSign, body.HandClearance);
        }

        /// <summary>Угол отведения руки от вертикали, при котором кисть встаёт ровно на зазоре от торса.</summary>
        /// <remarks>Выводится из зазора и длины руки: заданный числом, он разъехался бы с ними при первой правке пропорций.</remarks>
        private static float SpreadOf(in CharacterProportions body)
        {
            float reach = math.max(body.ArmReach, math.EPSILON);
            float outward = math.clamp((body.HandClearance - body.ShoulderHalfWidth) / reach, -1f, 1f);

            return math.asin(outward);
        }

        /// <remarks>Разница свёрнута в ±180°: курс тела приходит свёрнутым, а угол взгляда клиент копит без свёртки.</remarks>
        private void UpdateHead(float bodyYaw, float2 look, bool isCombatMode, float deltaTime, CharacterAnimationSettings settings)
        {
            float desiredYaw = 0f;
            float desiredPitch = 0f;

            if (isCombatMode)
            {
                float yawLimit = math.radians(settings.Body.MaxHeadYawDegrees);
                float pitchLimit = math.radians(settings.Body.MaxHeadPitchDegrees);

                desiredYaw = math.clamp(FootStepper.WrappedAngle(look.x - bodyYaw), -yawLimit, yawLimit);
                desiredPitch = math.clamp(look.y, -pitchLimit, pitchLimit);
            }

            _headYaw = FootStepper.SmoothedAngleTowards(_headYaw, desiredYaw, deltaTime, settings.Body.HeadTimeConstant);
            _headPitch = FootStepper.SmoothedAngleTowards(_headPitch, desiredPitch, deltaTime, settings.Body.HeadTimeConstant);
        }

        private void UpdateDodgePose(bool isDodging, float bodyYaw, float dodgeYaw, float deltaTime, CharacterAnimationSettings settings)
        {
            float targetShare = isDodging ? ON : OFF;
            _dodgeLeanRadians = math.radians(settings.Pose.DodgeLeanDegrees);
            _dodgePoseShare = SmoothedShare(_dodgePoseShare, targetShare, deltaTime, settings.Pose.DodgePoseTimeConstant);

            if (isDodging)
                _dodgeLocalDirection = DodgePose.LocalDirection(bodyYaw, dodgeYaw);
        }

        /// <remarks>
        /// Два слагаемых: постоянный наклон от скорости — «упирается на бегу», без него ровный бег выглядел
        /// скольжением; и от ускорения — масса на старте и остановке. Ускорение мгновенное, и одно оно не видно.
        /// </remarks>
        private void UpdateLean(float speed, float speedShare, float deltaTime, CharacterAnimationSettings settings)
        {
            if (deltaTime <= 0f)
                return;

            float acceleration = (speed - _previousSpeed) / deltaTime;
            _previousSpeed = speed;

            float limit = math.radians(settings.Body.MaxLeanDegrees);
            float steady = math.radians(settings.Body.RunLeanDegrees) * speedShare;
            float fromAcceleration = math.radians(acceleration * settings.Body.LeanDegreesPerAcceleration);
            float desired = math.clamp(steady + fromAcceleration, -limit, limit);

            _lean = FootStepper.SmoothedAngleTowards(_lean, desired, deltaTime, settings.Body.LeanTimeConstant);
        }

        /// <summary>Насколько персонаж «в полёте» с точки зрения рук, сглажено.</summary>
        private void UpdateAirShare(bool isAirborne, float deltaTime, CharacterAnimationSettings settings)
        {
            float target = isAirborne ? ON : OFF;
            _airShare = SmoothedShare(_airShare, target, deltaTime, settings.Arms.AirArmTimeConstant);
        }

        /// <summary>Крен корпуса на отрыве; знак чередуется от прыжка к прыжку, как толчок то одной ногой, то другой.</summary>
        /// <remarks>
        /// Ловится фронт «был на земле — стал в воздухе» своим флагом: общий <see cref="_wasAirborne"/> на кадре
        /// отрыва ещё не поднят. Знак меняется, только если прыжок отклонил корпус, — иначе прыжки с места
        /// съедали бы очередь. Крен держится весь полёт: затухающий, он возвращался ещё в воздухе.
        /// </remarks>
        private void UpdateJumpRoll(bool isAirborne, float speedShare, float deltaTime, CharacterAnimationSettings settings)
        {
            bool hasTakenOff = isAirborne && _wasAirborneForRoll == false;

            if (hasTakenOff)
            {
                _jumpRollShare = speedShare >= MIN_JUMP_ROLL_SHARE ? speedShare : 0f;

                if (_jumpRollShare > 0f)
                    _jumpRollSign = -_jumpRollSign;
            }

            _wasAirborneForRoll = isAirborne;

            float target = isAirborne
                ? _jumpRollSign * math.radians(settings.Body.JumpRollDegrees) * _jumpRollShare
                : 0f;

            _jumpRoll = FootStepper.SmoothedScalar(_jumpRoll, target, deltaTime, settings.Body.JumpRollTimeConstant);
        }

        /// <summary>Фаза дыхания от −1 до 1, погашенная движением и полётом: там её не видно или она спорит с руками.</summary>
        private float BreathOf(float speedShare, float deltaTime, CharacterAnimationSettings settings)
        {
            _breathTime += deltaTime;

            float period = math.max(settings.Body.BreathSeconds, math.EPSILON);
            float share = math.saturate(WHOLE - speedShare) * math.saturate(WHOLE - _airShare);

            return math.sin(_breathTime * HALF_TURNS_PER_WAVE * math.PI / period) * share;
        }

        /// <remarks>
        /// Присед заводится в момент касания, глубиной от скорости падения, и распрямляется линейно. Работает
        /// только с честным флагом земли от симуляции: щуп объявлял касание за метр до земли.
        /// </remarks>
        private void UpdateCrouch(float verticalSpeed, bool isAirborne, float deltaTime, float scale, CharacterAnimationSettings settings)
        {
            if (isAirborne)
            {
                _previousVerticalSpeed = verticalSpeed;
                _wasAirborne = true;
                _crouch = Recovered(_crouch, deltaTime, scale, settings);

                return;
            }

            if (_wasAirborne)
            {
                _wasAirborne = false;

                float fallSpeed = math.max(-_previousVerticalSpeed, 0f);
                float landingCrouch = fallSpeed * settings.Body.LandingCrouchPerFallSpeed * scale;

                _crouch = math.min(landingCrouch, settings.Body.MaxCrouch * scale);

                return;
            }

            _crouch = Recovered(_crouch, deltaTime, scale, settings);
        }

        private static float Recovered(float crouch, float deltaTime, float scale, CharacterAnimationSettings settings)
        {
            float step = deltaTime / math.max(settings.Body.CrouchRecoverySeconds, math.EPSILON) * settings.Body.MaxCrouch * scale;

            return math.max(crouch - step, 0f);
        }

        /// <summary>Сглаживает долю от нуля до единицы той же функцией, что точки.</summary>
        private static float SmoothedShare(float current, float target, float deltaTime, float timeConstant)
        {
            float3 smoothed = FootStepper.SmoothedTowards(
                new float3(current, 0f, 0f),
                new float3(target, 0f, 0f),
                deltaTime,
                timeConstant
            );

            return math.saturate(smoothed.x);
        }
    }
}
