using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Движение существа у отладочного водителя: куда оно хочет в режиме, как поворачивает и держится за землю.</summary>
    /// <remarks>
    /// Подставка для глаз, а не симуляция: существо в M6 живёт только у клиента, поэтому шаг
    /// кадровый и столкновений у тела нет. Всерьёз взяты две вещи, без которых походку не проверить:
    /// уступ выше <see cref="CreatureDebugSettings.MaxStepUp"/> и обрыв глубже
    /// <see cref="CreatureDebugSettings.MaxStepDown"/> останавливают существо, а высоту корпус
    /// догоняет сглаженно. Класс без Unity-объектов — его проверяют тестом на настоящих блоках.
    ///
    /// Летящее существо уступов не боится: оно держит высоту над самой высокой землёй на отрезке впереди,
    /// поэтому поднимается до холма, а не в него, и никогда не опускается ниже зазора над землёй под собой.
    /// </remarks>
    public sealed class CreatureDebugMotion
    {
        /// <summary>Насколько близко к концу прямой существо разворачивается обратно, метры.</summary>
        private const float LINE_END_DISTANCE = 0.5f;

        /// <summary>Насколько выше и ниже себя летящее существо ищет землю, метры.</summary>
        private const float FLIGHT_PROBE_UP = 32f;

        private const float FLIGHT_PROBE_DOWN = 64f;

        /// <summary>Шаг, с которым проверяется земля впереди по курсу, метры. Меньше блока — уступ не проскочит.</summary>
        private const float LOOK_AHEAD_STEP = 0.5f;

        /// <summary>Какая доля скорости остаётся у самой цели: без неё существо подползало бы к ней вечно.</summary>
        private const float ARRIVAL_MIN_SHARE = 0.15f;

        private readonly bool _isFlying;

        private float3 _position;
        private float _yaw;
        private float _renderedHeight;
        private float3 _anchor;
        private float3 _circleCenter;
        private float3 _lineDirection;
        private bool _isReturning;
        private bool _isBlocked;
        private float _speed;
        private bool _hasArrived;

        /// <param name="feet">Где стоят ступни. У летящего — где они висят в воздухе.</param>
        public CreatureDebugMotion(float3 feet, float yaw, bool isFlying = false)
        {
            _position = feet;
            _yaw = yaw;
            _renderedHeight = feet.y;
            _isFlying = isFlying;
        }

        public bool IsFlying => _isFlying;

        /// <summary>Где стоят ступни: верхняя грань блока, без сглаживания. У летящего — желаемая высота полёта.</summary>
        public float3 Position => _position;

        /// <summary>Где рисовать корень: по высоте корпус догоняет землю сглаженно.</summary>
        public float3 RenderedPosition => new float3(_position.x, _renderedHeight, _position.z);

        /// <summary>Курс корпуса в радианах.</summary>
        public float Yaw => _yaw;

        public quaternion Rotation => quaternion.RotateY(_yaw);

        /// <summary>Упёрлось ли существо в этом кадре в стену или в обрыв.</summary>
        public bool IsBlocked => _isBlocked;

        /// <summary>Начинает режим с текущего места: круг ложится справа, прямая идёт вперёд по курсу.</summary>
        public void Restart(CreatureDebugSettings settings)
        {
            _lineDirection = ForwardOf(_yaw);
            _isReturning = false;
            _anchor = _position;
            _circleCenter = _position + RightOf(_yaw) * settings.CircleRadius;
        }

        /// <param name="target">Цель режимов «за игроком» и «к прицелу». Остальные её не читают.</param>
        public void Step(
            CreatureDebugMode mode,
            float3 target,
            float speed,
            float deltaTime,
            IWorld world,
            CreatureDebugSettings settings
        )
        {
            _isBlocked = false;

            bool hasDirection = TryDesiredDirection(mode, target, settings, out float3 direction);
            float wantedSpeed = hasDirection ? speed * ArrivalShareOf(mode, target, settings) : 0f;

            // Скорость меняется разгоном, а не скачком: скачок 0 — 5 м/с за кадр у самой цели давал
            // двенадцать стартов и остановок в секунду и смену походки на каждом.
            _speed = MovedTowards(_speed, wantedSpeed, settings.Acceleration * deltaTime);

            if (hasDirection)
                Turn(direction, settings.TurnDegreesPerSecond, deltaTime);

            if (_speed > 0f)
            {
                // Доля считается после поворота: она смотрит на уже довёрнутый курс.
                float3 heading = hasDirection ? direction : ForwardOf(_yaw);
                float alignedSpeed = _speed * AlignedShareOf(heading, settings.TurningSpeedShare);
                Advance(mode, alignedSpeed, deltaTime, world, settings);
            }

            if (_isFlying)
            {
                HoldFlightHeight(world, settings, deltaTime);

                return;
            }

            _renderedHeight = FootStepper.SmoothedScalar(_renderedHeight, _position.y, deltaTime, settings.HeightTimeConstant);
        }

        /// <summary>Высота ступней над землёй прямо под существом. Нет земли в окне поиска — высота полёта.</summary>
        public float HeightAboveGround(IWorld world, CreatureDebugSettings settings)
        {
            float3 rendered = RenderedPosition;

            return rendered.y - GroundUnder(world, rendered, settings);
        }

        /// <summary>Самая высокая земля под существом и на отрезке впереди по курсу.</summary>
        public float HighestGroundAhead(IWorld world, CreatureDebugSettings settings)
        {
            float3 rendered = RenderedPosition;
            float3 forward = ForwardOf(_yaw);
            float highest = GroundUnder(world, rendered, settings);

            for (float distance = LOOK_AHEAD_STEP; distance <= settings.FlightLookAhead; distance += LOOK_AHEAD_STEP)
                highest = math.max(highest, GroundUnder(world, rendered + forward * distance, settings));

            return highest;
        }

        /// <summary>Держит высоту над землёй впереди сглаженно, но ниже зазора над землёй под собой не опускается.</summary>
        private void HoldFlightHeight(IWorld world, CreatureDebugSettings settings, float deltaTime)
        {
            float wantedHeight = HighestGroundAhead(world, settings) + settings.HoverHeight;
            float smoothedHeight = FootStepper.SmoothedScalar(_renderedHeight, wantedHeight, deltaTime, settings.ClimbTimeConstant);
            float lowestHeight = GroundUnder(world, RenderedPosition, settings) + settings.MinClearance;

            _position.y = wantedHeight;
            _renderedHeight = math.max(smoothedHeight, lowestHeight);
        }

        /// <summary>Верх первого не-воздушного блока под точкой, считая воду: над озером летят над водой, а не у дна.</summary>
        /// <remarks>Нет поверхности в окне поиска — считается, что существо уже на своей высоте.</remarks>
        private static float GroundUnder(IWorld world, float3 point, CreatureDebugSettings settings)
        {
            int column = (int)math.floor(point.x);
            int depth = (int)math.floor(point.z);
            int top = (int)math.floor(point.y + FLIGHT_PROBE_UP);
            int bottom = (int)math.floor(point.y - FLIGHT_PROBE_DOWN);

            for (int y = top; y >= bottom; y--)
            {
                if (world.GetBlock(new int3(column, y, depth)) != BlockType.Air)
                    return y + 1;
            }

            return point.y - settings.HoverHeight;
        }

        private bool TryDesiredDirection(CreatureDebugMode mode, float3 target, CreatureDebugSettings settings, out float3 direction)
        {
            switch (mode)
            {
                case CreatureDebugMode.Circle:
                    direction = CircleDirection(settings.CircleRadius);

                    return true;

                case CreatureDebugMode.Line:
                    direction = LineDirection(settings.LineLength);

                    return true;

                case CreatureDebugMode.FollowPlayer:
                case CreatureDebugMode.ToCrosshair:
                    return TryDirectionTo(target, settings, out direction);

                default:
                    direction = float3.zero;

                    return false;
            }
        }

        /// <summary>Касательная к кругу плюс поправка к его радиусу: сбился с круга — возвращается.</summary>
        private float3 CircleDirection(float radius)
        {
            float3 radial = Flat(_position - _circleCenter);
            float distance = math.length(radial);
            float3 outward = distance > math.EPSILON ? radial / distance : -RightOf(_yaw);
            float3 tangent = math.cross(math.up(), outward);
            float radiusCorrection = (radius - distance) / radius;

            return math.normalizesafe(tangent + outward * radiusCorrection);
        }

        private float3 LineDirection(float length)
        {
            float3 end = _isReturning ? _anchor : _anchor + _lineDirection * length;
            float3 toEnd = Flat(end - _position);
            float distance = math.length(toEnd);

            if (distance < LINE_END_DISTANCE)
            {
                _isReturning = _isReturning == false;

                return LineDirection(length);
            }

            return toEnd / distance;
        }

        /// <summary>Куда идти к цели. Дошедшее существо трогается снова, только когда цель отошла дальше зазора.</summary>
        /// <remarks>Без зазора игрок, шагнувший на сантиметр, каждый раз будил существо на полный шаг.</remarks>
        private bool TryDirectionTo(float3 target, CreatureDebugSettings settings, out float3 direction)
        {
            float3 toTarget = Flat(target - _position);
            float distance = math.length(toTarget);
            float resumeDistance = _hasArrived ? settings.StopDistance + settings.RestartMargin : settings.StopDistance;
            bool isFar = distance > resumeDistance;

            direction = distance > math.EPSILON ? toTarget / distance : float3.zero;
            _hasArrived = isFar == false;

            return isFar;
        }

        /// <summary>Доля скорости на подходе к цели: за дистанцию торможения она спадает к малой доле у самой цели.</summary>
        private float ArrivalShareOf(CreatureDebugMode mode, float3 target, CreatureDebugSettings settings)
        {
            bool hasTarget = mode == CreatureDebugMode.FollowPlayer || mode == CreatureDebugMode.ToCrosshair;

            if (hasTarget == false)
                return 1f;

            float distanceLeft = math.length(Flat(target - _position)) - settings.StopDistance;
            float share = math.saturate(distanceLeft / settings.ArrivalDistance);

            return math.max(share, ARRIVAL_MIN_SHARE);
        }

        private static float MovedTowards(float current, float wanted, float maxChange)
        {
            return current + math.clamp(wanted - current, -maxChange, maxChange);
        }

        /// <summary>Доля скорости при взгляде под углом к цели: косинус угла, но не меньше остатка на разворот.</summary>
        /// <remarks>Существо, которому надо назад, почти стоит и разворачивается на месте, а не описывает петлю — так просил пользователь.</remarks>
        private float AlignedShareOf(float3 direction, float turningShare)
        {
            float alignment = math.dot(ForwardOf(_yaw), direction);

            return math.max(alignment, turningShare);
        }

        private void Turn(float3 direction, float degreesPerSecond, float deltaTime)
        {
            float desired = math.atan2(direction.x, direction.z);
            float difference = FootStepper.WrappedAngle(desired - _yaw);
            float limit = math.radians(degreesPerSecond) * deltaTime;

            _yaw = FootStepper.WrappedAngle(_yaw + math.clamp(difference, -limit, limit));
        }

        /// <summary>Шаг вперёд по курсу, если впереди есть на что встать.</summary>
        /// <remarks>
        /// Идёт туда, куда смотрит, а не туда, куда хочет, — поэтому поворачивает дугой, а не боком.
        /// Упёрлось — на прямой разворачивается, в остальных режимах стоит и доворачивает.
        /// </remarks>
        private void Advance(CreatureDebugMode mode, float speed, float deltaTime, IWorld world, CreatureDebugSettings settings)
        {
            float3 next = _position + ForwardOf(_yaw) * (speed * deltaTime);

            if (_isFlying)
            {
                _position = next;

                return;
            }

            if (TryGroundAt(world, next, settings, out float ground))
            {
                _position = new float3(next.x, ground, next.z);

                return;
            }

            _isBlocked = true;

            if (mode == CreatureDebugMode.Line)
                _isReturning = _isReturning == false;
        }

        private bool TryGroundAt(IWorld world, float3 point, CreatureDebugSettings settings, out float ground)
        {
            if (FootStepper.TryFindGround(world, point, settings.MaxStepUp, settings.MaxStepDown, out ground) == false)
                return false;

            float rise = ground - _position.y;

            return rise <= settings.MaxStepUp;
        }

        private static float3 Flat(float3 vector)
        {
            return new float3(vector.x, 0f, vector.z);
        }

        private static float3 ForwardOf(float yaw)
        {
            return new float3(math.sin(yaw), 0f, math.cos(yaw));
        }

        private static float3 RightOf(float yaw)
        {
            return new float3(math.cos(yaw), 0f, -math.sin(yaw));
        }
    }
}
