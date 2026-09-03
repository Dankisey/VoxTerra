using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Вторичное движение персонажа: мах кистями, покачивание и наклон корпуса, присед
    /// при приземлении; в бою голова следует за взглядом.
    /// </summary>
    /// <remarks>
    /// Всё считается от фазы походки и от скорости — отдельных таймеров нет намеренно:
    /// таймер, живущий сам по себе, рано или поздно разъезжается с шагами, и руки начинают
    /// махать не в такт ногам.
    ///
    /// Класс знает только числа: точки в мире, углы и скорости. Ни костей, ни Unity-объектов,
    /// поэтому проверяется тестами без сцены — как и постановка стоп.
    ///
    /// <b>Кисть висит на плече, а не на корне персонажа.</b> Раньше она ставилась в точку
    /// «сбоку от ступней на такой-то высоте» и махала прямым отрезком вперёд-назад: высота
    /// не менялась, отступ вбок не менялся, и снаружи это выглядело как два камушка
    /// на верёвочке. Теперь считается маятник — вектор длины руки, повёрнутый вокруг
    /// плечевого сустава, — поэтому кисть идёт по дуге и на махе поднимается, как настоящая.
    /// А отступ вбок задан <b>зазором до торса</b>, и кисть не имеет права в него зайти:
    /// прежние 0.3 оставляли между кистью и боком торса два миллиметра — на экране части
    /// сливались, а на крене корпуса пересекались.
    ///
    /// <b>Плечи ездят вместе с тазом.</b> Наклон, крен и присед двигают весь корпус, и кисти
    /// обязаны ехать вместе с ним — иначе при любом приседе они остаются висеть на прежней
    /// высоте и въезжают в торс.
    /// </remarks>
    public sealed class BodyMotion
    {
        /// <summary>
        /// С какой доли скорости прыжок начинает отклонять корпус.
        /// </summary>
        /// <remarks>
        /// Прыжок с места тело не наклоняет вовсе: отклонение читается как «оттолкнулся
        /// на бегу с одной ноги», а стоя отталкиваться с одной ноги не с чего.
        /// </remarks>
        private const float MIN_JUMP_ROLL_SHARE = 0.25f;

        private float3 _leftHand;
        private float3 _rightHand;

        /// <summary>
        /// Точки кистей <b>в осях тела</b>, относительно ступней. Сглаживаются именно они.
        /// </summary>
        /// <remarks>
        /// Сглаживание в мировых координатах и было причиной жалобы «при движении вбок кисти
        /// залетают внутрь тела». Зажим по зазору стоял в осях тела и отрабатывал честно,
        /// но после него точка переводилась в мир и там догонялась экспоненциально: при
        /// боковом беге 6 м/с с постоянной 0.05 с кисть отставала в мире примерно на 0.3 м,
        /// то есть уезжала на треть метра в ту сторону, откуда тело ушло, — прямо сквозь торс
        /// полуширины 0.25. В осях тела отставать нечему: перенос и разворот корпуса
        /// в сглаживание больше не попадают, сглаживается только сам мах.
        /// </remarks>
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

        /// <summary>Точка левой кисти в мире.</summary>
        public float3 LeftHand => _leftHand;

        /// <summary>Точка правой кисти в мире.</summary>
        public float3 RightHand => _rightHand;

        /// <summary>Насколько таз опущен относительно покоя: качание плюс присед.</summary>
        public float HipDrop { get; private set; }

        /// <summary>Наклон корпуса вперёд в радианах. Отрицательный — назад.</summary>
        public float Lean => _lean + DodgeLean;

        /// <summary>Крен корпуса в радианах от фазы шага.</summary>
        public float Roll { get; private set; }

        /// <summary>
        /// Смещение головы относительно курса корпуса, в радианах.
        /// </summary>
        public float HeadYaw => _headYaw;

        /// <summary>Смещение наклона головы относительно корпуса в радианах.</summary>
        public float HeadPitch => _headPitch;

        /// <summary>Насколько процедурная поза рывка сейчас видима.</summary>
        public float DodgePoseShare => _dodgePoseShare;

        /// <summary>
        /// Поднимает таз до нижней границы общего приседа, если клип увёл его глубже.
        /// </summary>
        /// <remarks>
        /// Координаты заданы в осях арматуры, поэтому предел масштабируется вместе с ней
        /// автоматически. Горизонтальные смещения и движение выше позы покоя не меняются.
        /// </remarks>
        public static float3 LimitedAnimationHipsPosition(float3 sampledPosition, float3 restPosition, float maxCrouch)
        {
            sampledPosition.y = math.max(sampledPosition.y, restPosition.y - math.max(maxCrouch, 0f));

            return sampledPosition;
        }

        /// <summary>
        /// Считает один кадр вторичного движения.
        /// </summary>
        /// <param name="root">Ступни персонажа в мире.</param>
        /// <param name="rotation">Курс корпуса.</param>
        /// <param name="look">Куда смотрит игрок: курс и наклон в радианах.</param>
        /// <param name="isCombatMode">В бою голова следует за взглядом, в свободном режиме — за телом.</param>
        /// <param name="velocity">Скорость видимого тела, включая вертикальную.</param>
        /// <param name="gaitPhase">Фаза походки от шагателя.</param>
        /// <param name="isAirborne">Летит ли персонаж. Приходит флагом из симуляции.</param>
        /// <param name="body">Пропорции: высоты суставов и вылет руки.</param>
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
            CharacterAnimationSettings settings)
        {
            Update(
                root,
                rotation,
                look,
                isCombatMode,
                false,
                0f,
                velocity,
                gaitPhase,
                isAirborne,
                body,
                deltaTime,
                settings);
        }

        /// <summary>Считает один кадр вторичного движения с процедурной позой рывка.</summary>
        public void Update(
            float3 root,
            quaternion rotation,
            float2 look,
            bool isCombatMode,
            bool isDodging,
            float dodgeYaw,
            float3 velocity,
            float gaitPhase,
            bool isAirborne,
            in CharacterProportions body,
            float deltaTime,
            CharacterAnimationSettings settings)
        {
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            float swingShare = math.saturate(speed / math.max(settings.Arms.HandSwingFullSpeed, math.EPSILON));

            UpdateLean(speed, swingShare, deltaTime, settings);
            UpdateCrouch(velocity.y, isAirborne, deltaTime, body.Scale, settings);
            UpdateAirShare(isAirborne, deltaTime, settings);
            UpdateJumpRoll(isAirborne, swingShare, deltaTime, settings);

            float breath = BreathOf(swingShare, deltaTime, settings);
            UpdateHead(MovementStep.YawOf(rotation), look, isCombatMode, deltaTime, settings);
            UpdateDodgePose(isDodging, MovementStep.YawOf(rotation), dodgeYaw, deltaTime, settings);

            // Качание и крен сглаживаются, и это не украшение. Оба идут от фазы походки,
            // а частота шагов теперь выводится из скорости: у коротконогого персонажа
            // на бегу она доходит до дюжины шагов в секунду, то есть качание — до шести
            // герц, а подъём-опускание таза — до двенадцати. Несглаженные, они читаются
            // не как походка, а как дребезг тела и головы из стороны в сторону. Фильтр
            // с постоянной времени сам пропускает медленную походку и давит быструю,
            // и настраивать под каждую скорость его не надо.
            float bobTarget = math.sin(gaitPhase * 4f * math.PI) * settings.Body.BobHeight * swingShare * body.Scale;
            float rollTarget = math.sin(gaitPhase * 2f * math.PI) * math.radians(settings.Body.RollDegrees) * swingShare;

            _bob = FootStepper.SmoothedScalar(_bob, bobTarget, deltaTime, settings.Body.SwayTimeConstant);
            _roll = FootStepper.SmoothedScalar(_roll, rollTarget, deltaTime, settings.Body.SwayTimeConstant);

            HipDrop = _crouch - _bob - breath * settings.Body.BreathHeight * body.Scale;

            // В воздухе качание от походки гаснет, а его место занимает крен отрыва. Складывать
            // их нельзя: качание продолжает колебаться и весь полёт тянет корпус обратно —
            // снаружи это выглядит как «наклонился и тут же выпрямился».
            Roll = _roll * (1f - _airShare) + DodgeRoll + _jumpRoll;

            // Кисти ходят в противофазе ногам: полуоборот фазы между ними, и правая рука
            // идёт вперёд вместе с левой ногой. Мах отдаётся синусом от -1 до 1, а не углом:
            // угол нужен только висящему маятнику, а беговая рука ходит смещениями в метрах.
            float leftSwing = math.sin(gaitPhase * 2f * math.PI + math.PI) * swingShare;
            float landShare = math.saturate(_crouch / math.max(settings.Body.MaxCrouch * body.Scale, math.EPSILON));
            float spread = math.radians(settings.Arms.AirArmSpreadDegrees) * _airShare + math.radians(settings.Arms.LandingArmSpreadDegrees) * landShare;
            float airSwing = math.radians(settings.Arms.AirArmSwingDegrees) * _airShare;
            float3 dodgeTrail = new float3(-_dodgeLocalDirection.x, 0f, -_dodgeLocalDirection.y)
                * settings.Pose.DodgeHandTrail * _dodgePoseShare * body.Scale;

            quaternion torso = math.mul(quaternion.RotateX(_lean), quaternion.RotateZ(_roll));

            // Подъём кистей приходит одним числом на обе позы: в воздухе руки идут не только
            // шире, но и выше, а в покое их поднимает дыхание. Разведение отвечает только
            // за ширину и поднять кисть не может.
            float lift = (settings.Arms.AirArmLiftShare * _airShare + settings.Body.BreathHandLiftShare * breath)
                * body.ArmReach;

            float3 leftTarget = WithDodgeTrail(
                HandOffsetOf(torso, -1f, leftSwing, swingShare, airSwing, spread, lift, body, settings),
                dodgeTrail,
                -1f,
                body);
            float3 rightTarget = WithDodgeTrail(
                HandOffsetOf(torso, 1f, -leftSwing, swingShare, airSwing, spread, lift, body, settings),
                dodgeTrail,
                1f,
                body);

            if (_isInitialized == false)
            {
                _isInitialized = true;
                _leftLocalHand = leftTarget;
                _rightLocalHand = rightTarget;
            }
            else
            {
                _leftLocalHand = FootStepper.SmoothedTowards(_leftLocalHand, leftTarget, deltaTime, settings.Arms.HandTimeConstant);
                _rightLocalHand = FootStepper.SmoothedTowards(_rightLocalHand, rightTarget, deltaTime, settings.Arms.HandTimeConstant);
            }

            _leftHand = root + math.mul(rotation, _leftLocalHand);
            _rightHand = root + math.mul(rotation, _rightLocalHand);
        }

        /// <summary>
        /// Желаемая точка кисти <b>в осях тела</b>: смесь висящего маятника и беговой руки.
        /// </summary>
        /// <remarks>
        /// Порядок сборки такой. Таз опускается на присед и качание, корпус кренится
        /// на наклон и крен, плечо едет вместе с ним. От плеча отходит вектор до кисти,
        /// и вот он считается двумя разными способами.
        ///
        /// <b>Стоя и на шаге кисть висит маятником</b> — вектор длиной в руку, отведённый
        /// вбок ровно на зазор от торса и повёрнутый вокруг плеча на угол маха.
        ///
        /// <b>На бегу кисть несётся согнутой рукой и ходит почти горизонтально.</b> Локтя
        /// в кадре нет и гнуть нечего, поэтому «согнуто» выражается тем, что кисть висит
        /// не на полной длине руки, а выше и впереди плеча; ход при этом задан смещениями
        /// в метрах, а не поворотом. У маятника продольный ход неизбежно тянет за собой
        /// вертикальный — кисть поднимается на обоих концах дуги, и снаружи бег читается
        /// как ходьба с прямыми руками.
        ///
        /// Между двумя способами идёт обычная линейная смесь по скорости, той же долей,
        /// что задаёт и амплитуду маха. Отдельного порога нет намеренно: он читался бы как
        /// щелчок при переходе с шага на бег.
        ///
        /// Последним действием зазор проверяется ещё раз: на большом наклоне поворот корпуса
        /// способен занести кисть внутрь, а внутрь торса ей нельзя ни при каких числах.
        ///
        /// Отдаётся именно смещение в осях тела, а не мировая точка: сглаживать надо его,
        /// иначе в сглаживание попадают перенос и разворот корпуса — см.
        /// <see cref="_leftLocalHand"/>.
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
            CharacterAnimationSettings settings)
        {
            float3 hips = new float3(0f, body.HipHeight - HipDrop, 0f);

            float3 shoulder = hips + math.mul(torso, new float3(
                sideSign * body.ShoulderHalfWidth,
                body.ShoulderHeight - body.HipHeight,
                0f));

            float3 hanging = HangingArmOf(sideSign, swing, airSwing, extraSpread, body, settings);
            float3 running = RunningArmOf(sideSign, swing, airSwing, extraSpread, body, settings);
            float3 arm = WithinArmReach(math.lerp(hanging, running, runShare) + new float3(0f, lift, 0f), body);

            float3 local = shoulder + math.mul(torso, arm);

            // Кисти опускаются ниже того, куда дотягивается рука. Локтя в кадре нет,
            // ломаться нечему, а рука коротка: висящая прямо вниз кисть встаёт у пояса.
            // На бегу поправка не нужна — там кисть и так несётся выше.
            local.y -= settings.Arms.HandRestDrop * body.Scale * (1f - runShare);

            // Зазор до торса — правило, а не число для подстройки: кисть внутри тела
            // считается поломкой.
            local.x = sideSign * math.max(local.x * sideSign, body.HandClearance);

            return local;
        }

        /// <summary>
        /// Обрезает вектор от плеча до кисти длиной руки, не трогая направление.
        /// </summary>
        /// <remarks>
        /// Правило того же рода, что и предел вылета ноги, и появилось оно по той же причине.
        /// Висящая рука — это поворот вектора постоянной длины, у неё нарушить предел нечем.
        /// А беговая поза, подъём в воздухе и разведение рук собираются <b>сложением
        /// независимых смещений</b>, и вместе они уводили кисть на полторы длины руки от плеча.
        /// Снаружи это и была жалоба «руки улетают слишком далеко».
        ///
        /// Обрезается только превышение: беговая кисть висит <b>ближе</b> полной длины
        /// намеренно — это и есть согнутый локоть, — и растягивать её до предела нельзя.
        /// Для превышения же деление на длину означает поворот руки, а не втягивание кисти
        /// в плечо, и это ровно то, что делает живая рука.
        /// </remarks>
        public static float3 WithinArmReach(float3 arm, in CharacterProportions body)
        {
            float length = math.length(arm);

            if (length <= body.ArmReach || length <= math.EPSILON)
                return arm;

            return arm * (body.ArmReach / length);
        }

        /// <summary>Вектор от плеча до кисти для висящей руки: маятник на полную длину.</summary>
        private static float3 HangingArmOf(
            float sideSign,
            float swing,
            float airSwing,
            float extraSpread,
            in CharacterProportions body,
            CharacterAnimationSettings settings)
        {
            float spread = SpreadOf(body) + extraSpread;
            float angle = swing * math.radians(settings.Arms.HandSwingDegrees) + airSwing;
            float3 arm = new float3(sideSign * math.sin(spread), -math.cos(spread), 0f) * body.ArmReach;
            float3 swung = math.mul(quaternion.RotateX(angle), arm);

            // Подъём кисти на концах дуги придавливается, и это не косметика. Маятник
            // вокруг неподвижного плеча поднимает кисть на обоих концах маха, то есть
            // по вертикали она колеблется вдвое чаще, чем шагают ноги. Сзади продольного
            // движения не видно вовсе — видно только это вертикальное дёрганье. У живого
            // человека его гасит локоть; локтя у нас нет, поэтому гасим числом.
            swung.y = arm.y + (swung.y - arm.y) * settings.Arms.HandArcRise;

            return swung;
        }

        /// <summary>
        /// Вектор от плеча до кисти для беговой руки: согнутая рука, ход почти по горизонтали.
        /// </summary>
        /// <remarks>
        /// Поперечный ход считается от зазора до торса, а не от нуля: на выносе вперёд кисть
        /// приходит ровно на зазор и ближе к средней линии не подбирается, а на отмахе назад
        /// уходит наружу на двойную долю. Так рука идёт по диагонали, как у бегущего человека,
        /// и при этом ни в одной точке маха не оказывается в торсе.
        ///
        /// Воздух и разведение рук приезжают сюда линейными смещениями, а не поворотами:
        /// у беговой руки поворачивать вокруг плеча нечего — она короче собственной длины.
        /// </remarks>
        private static float3 RunningArmOf(
            float sideSign,
            float swing,
            float airSwing,
            float extraSpread,
            in CharacterProportions body,
            CharacterAnimationSettings settings)
        {
            float reach = body.ArmReach;
            float sideways = settings.Arms.RunSwingSidewaysShare * reach;
            float outward = math.max(body.HandClearance - body.ShoulderHalfWidth, 0f) + sideways;

            return new float3(
                sideSign * (outward - sideways * swing + math.sin(extraSpread) * reach),
                -settings.Arms.RunHandDropShare * reach + settings.Arms.RunSwingRiseShare * reach * swing,
                settings.Arms.RunHandForwardShare * reach + settings.Arms.RunSwingLengthShare * reach * swing
                    + math.sin(airSwing) * reach);
        }

        private static float3 WithDodgeTrail(float3 hand, float3 dodgeTrail, float sideSign, in CharacterProportions body)
        {
            hand += dodgeTrail;
            hand.x = sideSign * math.max(hand.x * sideSign, body.HandClearance);

            return hand;
        }

        /// <summary>
        /// Угол отведения руки от вертикали, при котором кисть встаёт ровно на зазоре
        /// от торса.
        /// </summary>
        /// <remarks>
        /// Считается, а не задаётся числом: зазор задан шириной торса, длина руки — арматурой,
        /// и угол между ними выводится однозначно. Заданный руками, он разъехался бы с обоими
        /// при первой же правке пропорций.
        /// </remarks>
        private static float SpreadOf(in CharacterProportions body)
        {
            float reach = math.max(body.ArmReach, math.EPSILON);
            float outward = math.clamp((body.HandClearance - body.ShoulderHalfWidth) / reach, -1f, 1f);

            return math.asin(outward);
        }

        /// <remarks>
        /// Разница считается <b>свёрнутой</b> в ±180°, и это обязательно: курс корпуса
        /// приходит кватернионом, то есть уже свёрнутым, а угол взгляда копится клиентом
        /// без свёртки.
        /// </remarks>
        private void UpdateHead(
            float bodyYaw,
            float2 look,
            bool isCombatMode,
            float deltaTime,
            CharacterAnimationSettings settings)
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

        private void UpdateDodgePose(
            bool isDodging,
            float bodyYaw,
            float dodgeYaw,
            float deltaTime,
            CharacterAnimationSettings settings)
        {
            float targetShare = isDodging ? 1f : 0f;
            _dodgeLeanRadians = math.radians(settings.Pose.DodgeLeanDegrees);
            _dodgePoseShare = math.saturate(FootStepper.SmoothedTowards(
                new float3(_dodgePoseShare, 0f, 0f),
                new float3(targetShare, 0f, 0f),
                deltaTime,
                settings.Pose.DodgePoseTimeConstant).x);

            if (isDodging)
                _dodgeLocalDirection = DodgePose.LocalDirection(bodyYaw, dodgeYaw);
        }

        private float DodgeLean
        {
            get
            {
                return _dodgeLocalDirection.y * _dodgePoseShare * _dodgeLeanRadians;
            }
        }

        private float DodgeRoll
        {
            get
            {
                return -_dodgeLocalDirection.x * _dodgePoseShare * _dodgeLeanRadians;
            }
        }

        /// <remarks>
        /// Наклон складывается из двух слагаемых, и оба нужны. Постоянный от скорости —
        /// это то, что читается как «персонаж упирается на бегу»: без него ровный бег
        /// выглядит скольжением прямостоящего тела, и именно на это жаловались на приёмке.
        /// Переменный от ускорения — это масса: кивок вперёд на разгоне и откидывание назад
        /// на торможении. Раньше было только второе, а ускорение в этой игре мгновенное:
        /// скорость выставляется в тик, всплеск живёт один кадр и сглаживание съедает его
        /// почти целиком.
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

        /// <summary>Насколько сильно персонаж «в полёте» с точки зрения рук. Сглажено.</summary>
        private void UpdateAirShare(bool isAirborne, float deltaTime, CharacterAnimationSettings settings)
        {
            _airShare = math.saturate(FootStepper.SmoothedTowards(
                new float3(_airShare, 0f, 0f),
                new float3(isAirborne ? 1f : 0f, 0f, 0f),
                deltaTime,
                settings.Arms.AirArmTimeConstant).x);
        }

        /// <summary>
        /// Крен корпуса в момент отрыва от земли, со знаком, чередующимся от прыжка к прыжку.
        /// </summary>
        /// <remarks>
        /// Жалоба глазами: серия прыжков с зажатой клавишей выглядит странно. Причина в том,
        /// что все отрывы одинаковы — качание корпуса идёт от фазы походки, а она к моменту
        /// касания земли приходит в одну и ту же точку. Живой человек отталкивается то одной
        /// ногой, то другой, поэтому знак крена здесь просто чередуется.
        ///
        /// Ловится именно фронт «был на земле — стал в воздухе». Отдельный флаг, а не общий
        /// <see cref="_wasAirborne"/>: тот живёт по другим правилам — его сбрасывает приземление,
        /// и на кадре отрыва он ещё не поднят.
        /// </remarks>
        private void UpdateJumpRoll(bool isAirborne, float speedShare, float deltaTime, CharacterAnimationSettings settings)
        {
            if (isAirborne && _wasAirborneForRoll == false)
            {
                _jumpRollShare = speedShare >= MIN_JUMP_ROLL_SHARE ? speedShare : 0f;

                // Знак меняется только когда прыжок и вправду отклонил корпус. Иначе
                // серия прыжков с места молча съедала бы очередь и следующие два прыжка
                // в движении уходили бы в одну сторону.
                if (_jumpRollShare > 0f)
                    _jumpRollSign = -_jumpRollSign;
            }

            _wasAirborneForRoll = isAirborne;

            // Крен держится весь полёт, а не гаснет сразу после отрыва. Затухающий толчок
            // и был жалобой «наклонился и тут же вернулся»: тело успевало выпрямиться ещё
            // в воздухе, и на земле от прыжка не оставалось следа.
            float target = isAirborne
                ? _jumpRollSign * math.radians(settings.Body.JumpRollDegrees) * _jumpRollShare
                : 0f;

            _jumpRoll = FootStepper.SmoothedScalar(_jumpRoll, target, deltaTime, settings.Body.JumpRollTimeConstant);
        }

        /// <summary>
        /// Фаза дыхания от -1 до 1, погашенная движением и полётом.
        /// </summary>
        /// <remarks>
        /// Собственные часы здесь появляются впервые и заведены сознательно: всё остальное
        /// вторичное движение идёт от фазы походки, а дыхание обязано работать ровно тогда,
        /// когда походки нет. Привязать его к фазе шага значит остановить вместе с ногами.
        ///
        /// В движении и в воздухе дыхание гасится до нуля. В движении его всё равно не видно
        /// за качанием корпуса, а в воздухе оно спорит с разведением рук.
        /// </remarks>
        private float BreathOf(float speedShare, float deltaTime, CharacterAnimationSettings settings)
        {
            _breathTime += deltaTime;

            float period = math.max(settings.Body.BreathSeconds, math.EPSILON);
            float share = math.saturate(1f - speedShare) * math.saturate(1f - _airShare);

            return math.sin(_breathTime * 2f * math.PI / period) * share;
        }

        /// <remarks>
        /// Присед заводится в момент касания земли и распрямляется линейно за отведённое время.
        /// Глубина — от скорости падения: спрыгнул с уступа мягко, свалился с горы глубоко.
        ///
        /// Работает это только при честном флаге земли. Пока флаг выводился щупом на 1.2 м
        /// вниз, «приземление» случалось за метр с лишним до касания и успевало распрямиться
        /// в воздухе — удара не было видно вовсе.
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

                _crouch = math.min(
                    fallSpeed * settings.Body.LandingCrouchPerFallSpeed * scale,
                    settings.Body.MaxCrouch * scale);

                return;
            }

            _crouch = Recovered(_crouch, deltaTime, scale, settings);
        }

        private static float Recovered(float crouch, float deltaTime, float scale, CharacterAnimationSettings settings)
        {
            float step = deltaTime / math.max(settings.Body.CrouchRecoverySeconds, math.EPSILON) * settings.Body.MaxCrouch * scale;

            return math.max(crouch - step, 0f);
        }
    }
}
