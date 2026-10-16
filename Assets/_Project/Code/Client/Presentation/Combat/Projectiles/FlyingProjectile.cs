using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Projectiles
{
    /// <summary>Один снаряд на экране: меш, дуга, страховочный срок и уходящее смещение от дуги.</summary>
    /// <remarks>
    /// Модель направлена вдоль Y, кончик берётся из bounds меша. Дуга идёт теми же подшагами, что и серверный
    /// снаряд; кадр лишь интерполирует между ними. <see cref="FollowRest"/> зовут после того, как тела встали
    /// в позу кадра.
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
        private bool _isWaitingAtBlock;
        private float _waitedSeconds;
        private uint _passedBodyNetworkId;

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

        public bool IsWaitingAtBody => _isWaitingAtBody;

        public FlyingProjectile WithRestEmbedDepth(float depth)
        {
            _restEmbedDepth = Mathf.Max(depth, NO_DEPTH);

            return this;
        }

        /// <remarks>
        /// Иначе предсказанная стрела пролетает цель, пока не придёт серверный rest, и прыгает назад. Сервер может
        /// промахнуться: тогда через <paramref name="waitSeconds"/> стрела летит дальше сквозь это тело.
        /// </remarks>
        public FlyingProjectile WithBodyStop(IProjectileBodyFinder bodies, float waitSeconds)
        {
            _bodies = bodies;
            _bodyWaitSeconds = Mathf.Max(waitSeconds, 0f);

            return this;
        }

        /// <remarks>Начатое схождение из руки продолжается к новой дуге.</remarks>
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
            _isWaitingAtBlock = false;
            Show();
        }

        /// <param name="bone">Кость, с которой снаряд дальше движется; <c>null</c> — следует поверхности.</param>
        public void ApplyRest(ProjectileRestMessage message, Transform surface, Transform bone)
        {
            bool isOnSurface = HasSurface(message, surface);
            Vector3 contact = isOnSurface ? message.LocalPosition : message.Position;
            Vector3 direction = (isOnSurface ? message.LocalDirection : message.Direction).normalized;
            Quaternion rotation = RotationAlong(direction, 0f);

            StartResting(message, contact + direction * _restEmbedDepth, rotation, surface, bone);
        }

        /// <summary>Ставит снаряд по косметической позе в осях тела, а не в серверную точку.</summary>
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

        public void StartFrom(Vector3 visibleOrigin, float catchUpSeconds)
        {
            Vector3 offset = visibleOrigin - _arcPosition;

            _elapsedSeconds = 0f;
            _launchOffset = new ProjectileLaunchOffset(offset, catchUpSeconds);
            Show();
        }

        /// <summary>Возвращает <c>true</c>, когда снаряд пора убрать: по страховочному сроку полёта или по сроку отдыха.</summary>
        public bool IsFinishedAt(uint tick)
        {
            return _isResting ? tick >= _rest.UntilTick : _remainingSeconds <= 0f;
        }

        public void Advance(float deltaTime, IWorld world, uint tick)
        {
            if (_isResting)
                return;

            _elapsedSeconds += deltaTime;
            _remainingSeconds -= deltaTime;

            if (_isWaitingAtBlock)
                return;

            if (_isWaitingAtBody)
                WaitAtBody(deltaTime);
            else
                Fly(deltaTime, world, tick);

            Show();
        }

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
            _isWaitingAtBlock = false;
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

            while (CanAdvanceFlightTick())
            {
                _previousArcPosition = _arcPosition;
                _pendingSeconds -= SimulationTime.TICK_DELTA;
                AdvanceFlightTick(world, tick);
            }
        }

        private bool CanAdvanceFlightTick()
        {
            return _pendingSeconds >= SimulationTime.TICK_DELTA && _isWaitingAtBody == false && _isWaitingAtBlock == false;
        }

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
                if (isStraight == false)
                    _velocity.y += _gravity * SimulationTime.TICK_DELTA;

                TryAdvanceSubstep(world, _velocity * SimulationTime.TICK_DELTA, tick);

                return;
            }

            float3 velocity = _velocity;
            bool isInWater = ProjectileMotion.IsInWater(world, _arcPosition);
            bool isFalling = isInWater || isStraight == false;
            int substeps = ProjectileMotion.BeginSubsteps(_definition, isInWater, isFalling, ref velocity, out float substepTicks);

            for (int index = 0; index < substeps; index++)
            {
                float3 substep = ProjectileMotion.CalculateSubstep(world, _arcPosition, _definition, ref velocity, substepTicks);
                _velocity = velocity;

                if (TryAdvanceSubstep(world, substep, tick) == false)
                    return;
            }
        }

        private bool TryAdvanceSubstep(IWorld world, float3 substep, uint tick)
        {
            float3 start = _arcPosition;
            float3 position = start;
            bool hasMovedFreely = true;

            if (world == null)
                position += substep;
            else
                hasMovedFreely = ProjectileMotion.TryMoveFreely(world, ref position, substep, math.length(substep));

            _arcPosition = position;

            if (TryStopAtBody(start, position, tick))
                return false;

            if (hasMovedFreely)
                return true;

            _previousArcPosition = _arcPosition;
            _pendingSeconds = 0f;
            _launchOffset = default;
            _isWaitingAtBlock = true;

            return false;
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
        /// Держится наконечник, а не начало меша: торс гуманоида растягивается по длине, и начало меша
        /// далеко от тела уводило бы наконечник из модели.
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

        private void PlaceTip(Vector3 tip, Quaternion rotation)
        {
            Vector3 forward = rotation * Vector3.up;
            _object.transform.SetPositionAndRotation(tip - forward * _tipDistance, rotation);
        }

        private static bool HasSurface(ProjectileRestMessage message, Transform surface)
        {
            return message.SurfaceNetworkId != NO_BODY && surface != null;
        }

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
            if (_isWaitingAtBlock)
            {
                PlaceTip(_arcPosition, RotationAlong(_velocity, 0f));

                return;
            }

            float alpha = _pendingSeconds * SimulationTime.TICK_RATE;
            Vector3 position = Vector3.Lerp(_previousArcPosition, _arcPosition, alpha);
            _object.transform.position = position + _launchOffset.At(_elapsedSeconds);

            if (_velocity.sqrMagnitude > 0f)
                _object.transform.rotation = Quaternion.FromToRotation(Vector3.up, _velocity.normalized);
        }
    }
}
