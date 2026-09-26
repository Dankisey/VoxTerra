using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>
    /// Движение существа у отладочного водителя: куда оно хочет идти в выбранном режиме,
    /// как поворачивает и как держится за землю.
    /// </summary>
    /// <remarks>
    /// Это не симуляция и не ИИ, а подставка для глаз: существо в вехе M6 живёт только
    /// у клиента, и двигать его по тикам незачем — оно ничего не решает в игре. Поэтому
    /// шаг кадровый, по <c>deltaTime</c>, и столкновений у тела нет: существо просто стоит
    /// на верхней грани блока под собой.
    ///
    /// Две вещи всё же взяты всерьёз, потому что без них походку не проверить. Существо
    /// <b>не забирается на стену</b>: уступ выше <see cref="CreatureDebugSettings.MaxStepUp"/>
    /// останавливает его, как и обрыв глубже <see cref="CreatureDebugSettings.MaxStepDown"/>.
    /// И корпус догоняет смену высоты <b>сглаженно</b>: скачок на блок за кадр читался бы
    /// как подпрыгивание самого шагателя.
    ///
    /// Класс чистый — без Unity-объектов, — чтобы проверить его тестом на настоящих блоках.
    /// </remarks>
    public sealed class CreatureDebugMotion
    {
        /// <summary>Насколько близко к концу прямой существо разворачивается обратно, метры.</summary>
        private const float LINE_END_DISTANCE = 0.5f;

        private float3 _position;
        private float _yaw;
        private float _renderedHeight;
        private float3 _anchor;
        private float3 _circleCenter;
        private float3 _lineDirection;
        private bool _isReturning;
        private bool _isBlocked;

        public CreatureDebugMotion(float3 feet, float yaw)
        {
            _position = feet;
            _yaw = yaw;
            _renderedHeight = feet.y;
        }

        /// <summary>Где стоят ступни: верхняя грань блока, без сглаживания.</summary>
        public float3 Position => _position;

        /// <summary>Где рисовать корень: по высоте корпус догоняет землю сглаженно.</summary>
        public float3 RenderedPosition => new float3(_position.x, _renderedHeight, _position.z);

        /// <summary>Курс корпуса в радианах.</summary>
        public float Yaw => _yaw;

        public quaternion Rotation => quaternion.RotateY(_yaw);

        /// <summary>Упёрлось ли существо в этом кадре в стену или в обрыв.</summary>
        public bool IsBlocked => _isBlocked;

        /// <summary>
        /// Начинает режим с текущего места: круг ложится справа от существа, прямая идёт
        /// вперёд по его курсу.
        /// </summary>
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
            CreatureDebugSettings settings)
        {
            _isBlocked = false;

            if (speed > 0f && TryDesiredDirection(mode, target, settings, out float3 direction))
            {
                Turn(direction, settings.TurnDegreesPerSecond, deltaTime);
                Advance(mode, speed * AlignedShareOf(direction, settings.TurningSpeedShare), deltaTime, world, settings);
            }

            _renderedHeight = FootStepper.SmoothedScalar(_renderedHeight, _position.y, deltaTime, settings.HeightTimeConstant);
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
                    return TryDirectionTo(target, settings.StopDistance, out direction);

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

            return math.normalizesafe(tangent + outward * ((radius - distance) / radius));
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

        private bool TryDirectionTo(float3 target, float stopDistance, out float3 direction)
        {
            float3 toTarget = Flat(target - _position);
            float distance = math.length(toTarget);

            direction = distance > math.EPSILON ? toTarget / distance : float3.zero;

            return distance > stopDistance;
        }

        /// <summary>
        /// Какую долю скорости существо берёт, смотря под углом к цели.
        /// </summary>
        /// <remarks>
        /// Косинус угла: прямо на цель — полная скорость, боком — остаток, спиной — тоже
        /// остаток. Так существо, которому надо назад, почти стоит и разворачивается на месте,
        /// а не описывает петлю: этого прямо попросил пользователь.
        /// </remarks>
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
        /// Существо идёт туда, куда смотрит, а не туда, куда хочет: так оно поворачивает
        /// на ходу по дуге, как живое, а не боком. Упёрлось — на прямой разворачивается,
        /// в остальных режимах просто стоит и доворачивает.
        /// </remarks>
        private void Advance(CreatureDebugMode mode, float speed, float deltaTime, IWorld world, CreatureDebugSettings settings)
        {
            float3 next = _position + ForwardOf(_yaw) * (speed * deltaTime);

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

            return ground - _position.y <= settings.MaxStepUp;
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
