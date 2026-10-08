using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Один снаряд на экране: меш, дуга, страховочный срок и уходящее смещение от дуги.</summary>
    /// <remarks>
    /// Модель направлена вдоль Y; реальный кончик берётся из bounds меша. Масштаб не нужен.
    /// Дуга идёт теми же фиксированными подшагами, что и серверный снаряд; кадр только
    /// интерполирует положение между ними. Вода и восходящий поток считаются общей формулой.
    /// Застрявший снаряд держит позу наконечника и поворот относительно поверхности: на теле — в осях тела
    /// (или кости, которой он следует), в блоке — в мире. Следование позе — отдельный шаг
    /// <see cref="FollowRest"/>: его зовут после того, как тела встали в позу кадра.
    /// </remarks>
    public sealed class FlyingProjectile
    {
        private const float NO_DEPTH = 0f;
        private const uint NO_BODY = 0u;

        private readonly GameObject _object;
        private readonly ProjectileDefinition _definition;
        private readonly float _tipDistance;
        private readonly uint _sourceNetworkId;

        private float _restEmbedDepth;
        private Vector3 _arcPosition;
        private Vector3 _previousArcPosition;
        private Vector3 _velocity;
        private float _gravity;
        private int _straightTicksLeft;
        private float _remainingSeconds;
        private float _elapsedSeconds;
        private float _pendingSeconds;
        private ProjectileLaunchOffset _launchOffset;
        private ProjectileRestMessage _rest;
        private bool _isResting;
        private Vector3 _restTip;
        private Quaternion _restRotation;
        private Transform _bone;
        private Vector3 _boneLocalTip;
        private Quaternion _boneLocalRotation;
        private IProjectileBodyFinder _bodies;
        private float _bodyWaitSeconds;
        private bool _isWaitingAtBody;
        private float _waitedSeconds;
        private uint _passedBodyNetworkId;

        /// <param name="definition">Общие параметры воды, воздушного потока и длины подшага.</param>
        public FlyingProjectile(ProjectileVisualMessage message, ProjectileDefinition definition, Mesh mesh, Material material)
        {
            _definition = definition;
            _sourceNetworkId = message.SourceNetworkId;
            _object = new GameObject("ProjectileVisual");
            _object.AddComponent<MeshFilter>().sharedMesh = mesh;
            _object.AddComponent<MeshRenderer>().sharedMaterial = material;
            _tipDistance = mesh != null ? mesh.bounds.max.y : 0f;
            _restEmbedDepth = ProjectileVisual.DEFAULT_REST_EMBED_DEPTH;

            Apply(message);
        }

        public uint SurfaceNetworkId => _isResting ? _rest.SurfaceNetworkId : 0u;

        public bool IsResting => _isResting;

        /// <summary>Остановлен ли полёт у видимого тела в ожидании серверного решения.</summary>
        public bool IsWaitingAtBody => _isWaitingAtBody;

        /// <summary>Задаёт погружение модели в блок; точка попадания остаётся серверной.</summary>
        public FlyingProjectile WithRestEmbedDepth(float depth)
        {
            _restEmbedDepth = Mathf.Max(depth, NO_DEPTH);

            return this;
        }

        /// <summary>Останавливает полёт у первого видимого тела и ждёт там решения сервера.</summary>
        /// <remarks>
        /// Предсказанная стрела иначе пролетала цель насквозь, пока не приходил серверный rest, и прыгала назад.
        /// Сервер может и промахнуться (цель у него стоит иначе): тогда через <paramref name="waitSeconds"/>
        /// стрела летит дальше, сквозь это тело. Cancel и rest приходят как обычно.
        /// </remarks>
        public FlyingProjectile WithBodyStop(IProjectileBodyFinder bodies, float waitSeconds)
        {
            _bodies = bodies;
            _bodyWaitSeconds = Mathf.Max(waitSeconds, 0f);

            return this;
        }

        /// <summary>Переставляет дугу на присланную. Начатое схождение из руки продолжается к новой дуге.</summary>
        public void Apply(ProjectileVisualMessage message)
        {
            // Обычный spawn и досылка могут встретиться после rest. Старый снимок полёта
            // не должен снова выпускать уже воткнувшуюся стрелу.
            if (_isResting)
                return;

            _arcPosition = message.Position;
            _previousArcPosition = message.Position;
            _velocity = message.Velocity;
            _gravity = message.Gravity;
            _straightTicksLeft = message.StraightTicks;
            _remainingSeconds = message.LifetimeSeconds;
            _pendingSeconds = 0f;
            _isWaitingAtBody = false;
            Show();
        }

        /// <summary>Ставит снаряд в серверную точку контакта с погружением в блок.</summary>
        /// <param name="bone">Кость, с которой снаряд дальше движется; <c>null</c> — следует поверхности.</param>
        public void ApplyRest(ProjectileRestMessage message, Transform surface, Transform bone)
        {
            bool isOnSurface = HasSurface(message, surface);
            Vector3 contact = isOnSurface ? message.LocalPosition : message.Position;
            Vector3 direction = (isOnSurface ? message.LocalDirection : message.Direction).normalized;
            Quaternion rotation = RotationAlong(direction, 0f);

            StartResting(message, contact + direction * _restEmbedDepth, rotation, surface, bone);
        }

        /// <summary>Ставит снаряд в тело по косметической позе в осях тела, а не в серверную точку.</summary>
        public void ApplyBodyRest(ProjectileRestMessage message, Transform surface, Transform bone, BodyRestPlacement placement)
        {
            if (HasSurface(message, surface) == false)
            {
                ApplyRest(message, surface, bone);

                return;
            }

            Quaternion rotation = RotationAlong(placement.Direction, placement.RollDegrees);
            StartResting(message, placement.Tip, rotation, surface, bone);
        }

        /// <summary>Начинает полёт из видимой точки и за <paramref name="catchUpSeconds"/> сводит его с дугой.</summary>
        public void StartFrom(Vector3 visibleOrigin, float catchUpSeconds)
        {
            Vector3 offset = visibleOrigin - _arcPosition;

            _elapsedSeconds = 0f;
            _launchOffset = new ProjectileLaunchOffset(offset, catchUpSeconds);
            Show();
        }

        /// <summary>Возвращает <c>true</c>, когда снаряд пора убрать: по страховочному сроку полёта или по сроку отдыха.</summary>
        /// <remarks>Полёт повторяет целые тики симуляции; застрявшая стрела стоит, её ведёт <see cref="FollowRest"/>.</remarks>
        public bool Advance(float deltaTime, IWorld world, uint tick)
        {
            if (_isResting)
                return tick >= _rest.UntilTick;

            _elapsedSeconds += deltaTime;
            _remainingSeconds -= deltaTime;

            if (_isWaitingAtBody)
                WaitAtBody(deltaTime);
            else
                Fly(deltaTime, world, tick);

            Show();

            return _remainingSeconds <= 0f;
        }

        /// <summary>Ставит застрявший снаряд по нынешней позе тела или кости; в блоке и без тела он стоит.</summary>
        public void FollowRest(Transform surface)
        {
            if (_isResting == false)
                return;

            if (_bone != null)
            {
                PlaceTip(_bone.TransformPoint(_boneLocalTip), _bone.rotation * _boneLocalRotation);

                return;
            }

            if (HasSurface(_rest, surface))
                PlaceTip(surface.position + surface.rotation * _restTip, surface.rotation * _restRotation);
        }

        public void Destroy()
        {
            Object.Destroy(_object);
        }

        private void StartResting(ProjectileRestMessage message, Vector3 tip, Quaternion rotation, Transform surface, Transform bone)
        {
            _rest = message;
            _isResting = true;
            _isWaitingAtBody = false;
            _launchOffset = default;
            _restTip = tip;
            _restRotation = rotation;

            if (HasSurface(message, surface))
                PlaceTip(surface.position + surface.rotation * tip, surface.rotation * rotation);
            else
                PlaceTip(tip, rotation);

            HoldOn(HasSurface(message, surface) ? bone : null);
        }

        private void Fly(float deltaTime, IWorld world, uint tick)
        {
            _pendingSeconds += deltaTime;

            while (_pendingSeconds >= SimulationTime.TICK_DELTA && _isWaitingAtBody == false)
            {
                _previousArcPosition = _arcPosition;
                AdvanceFlightTick(world, tick);
                _pendingSeconds -= SimulationTime.TICK_DELTA;
            }
        }

        /// <remarks>Не дождавшись решения сервера, стрела летит дальше и это тело больше не замечает.</remarks>
        private void WaitAtBody(float deltaTime)
        {
            _waitedSeconds += deltaTime;

            if (_waitedSeconds < _bodyWaitSeconds)
                return;

            _isWaitingAtBody = false;
            _pendingSeconds = 0f;
        }

        /// <remarks>Прямой участок отсчитывается целыми тиками дуги, как у сервера (<see cref="ProjectileFall"/>).</remarks>
        private void AdvanceFlightTick(IWorld world, uint tick)
        {
            bool isStraight = _straightTicksLeft > 0;

            if (isStraight)
                _straightTicksLeft--;

            if (_definition == null)
            {
                Vector3 start = _arcPosition;

                if (isStraight == false)
                    _velocity.y += _gravity * SimulationTime.TICK_DELTA;

                _arcPosition += _velocity * SimulationTime.TICK_DELTA;
                TryStopAtBody(start, _arcPosition, tick);

                return;
            }

            float3 position = _arcPosition;
            float3 velocity = _velocity;
            bool isInWater = ProjectileMotion.IsInWater(world, position);
            bool isFalling = isInWater || isStraight == false;
            int substeps = ProjectileMotion.BeginSubsteps(_definition, isInWater, isFalling, ref velocity, out float substepTicks);

            for (int index = 0; index < substeps; index++)
            {
                float3 start = position;
                position += ProjectileMotion.CalculateSubstep(world, position, _definition, ref velocity, substepTicks);
                _arcPosition = position;
                _velocity = velocity;

                if (TryStopAtBody(start, position, tick))
                    return;
            }
        }

        private bool TryStopAtBody(float3 start, float3 end, uint tick)
        {
            bool canHitBodies = _bodies != null && (_definition == null || _definition.HitsCharacters);

            if (canHitBodies == false)
                return false;

            float radius = _definition != null ? _definition.Radius : NO_DEPTH;
            bool isTouching = _bodies.TryFindContact(
                start,
                end,
                radius,
                _sourceNetworkId,
                _passedBodyNetworkId,
                tick,
                out float3 center,
                out uint bodyNetworkId
            );

            if (isTouching == false)
                return false;

            _arcPosition = center;
            _previousArcPosition = center;
            _pendingSeconds = 0f;
            _isWaitingAtBody = true;
            _waitedSeconds = 0f;
            _passedBodyNetworkId = bodyNetworkId;

            return true;
        }

        /// <remarks>
        /// Положение на кости запоминается после постановки по телу: в момент попадания стрела там, куда её вонзили.
        /// Держится наконечник, а не начало меша: цельный торс гуманоида растягивается по длине, и начало меша
        /// в 0.8 м от тела уводило бы наконечник из модели на сантиметр-другой.
        /// </remarks>
        private void HoldOn(Transform bone)
        {
            _bone = bone;

            if (bone == null)
                return;

            Transform arrow = _object.transform;
            Vector3 tip = arrow.position + arrow.rotation * Vector3.up * _tipDistance;
            _boneLocalTip = bone.InverseTransformPoint(tip);
            _boneLocalRotation = Quaternion.Inverse(bone.rotation) * arrow.rotation;
        }

        /// <summary>Наконечник в точку <paramref name="tip"/>: начало меша на расстоянии кончика назад по древку.</summary>
        private void PlaceTip(Vector3 tip, Quaternion rotation)
        {
            Vector3 forward = rotation * Vector3.up;
            _object.transform.SetPositionAndRotation(tip - forward * _tipDistance, rotation);
        }

        private static bool HasSurface(ProjectileRestMessage message, Transform surface)
        {
            return message.SurfaceNetworkId != NO_BODY && surface != null;
        }

        /// <summary>Длинная ось модели вдоль направления и поворот вокруг неё.</summary>
        private static Quaternion RotationAlong(Vector3 direction, float rollDegrees)
        {
            Vector3 forward = direction.sqrMagnitude > 0f ? direction.normalized : Vector3.up;

            return Quaternion.AngleAxis(rollDegrees, forward) * Quaternion.FromToRotation(Vector3.up, forward);
        }

        /// <remarks>
        /// Снаряд смотрит по дуге, а не по пути схождения: так он вылетает из лука под тем же углом,
        /// под которым лежал на тетиве, а не доворачивается к груди.
        /// </remarks>
        private void Show()
        {
            float alpha = _pendingSeconds * SimulationTime.TICK_RATE;
            Vector3 position = Vector3.Lerp(_previousArcPosition, _arcPosition, alpha);
            _object.transform.position = position + _launchOffset.At(_elapsedSeconds);

            if (_velocity.sqrMagnitude > 0f)
                _object.transform.rotation = Quaternion.FromToRotation(Vector3.up, _velocity.normalized);
        }
    }
}
