using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation
{
    /// <summary>
    /// Камера от третьего лица: вращается мышью вокруг персонажа и следует за ним.
    /// </summary>
    /// <remarks>
    /// Это отображение, а не симуляция, поэтому Time.deltaTime здесь уместен: камера
    /// не влияет на состояние игры и не переигрывается при откате предсказания.
    ///
    /// Поворот применяется без сглаживания, а точка вращения — со сглаживанием, и это
    /// не оплошность. Сглаженный поворот означает, что камера догоняет мышь с задержкой,
    /// а мышь игрок чувствует напрямую — любое запаздывание читается как «камера ватная».
    /// Точка же догоняет персонажа, который и сам движется тиками, и сглаживание там,
    /// наоборот, убирает ступеньки.
    ///
    /// Кадровый шаг сделан через ILateTickable, а не через LateUpdate, чтобы порядок
    /// относительно интерполяции отображений задавался явно — в инсталлере, через
    /// BindExecutionOrder. Иначе камера иногда следовала бы за позицией прошлого кадра
    /// и картинка подрагивала бы на движении.
    ///
    /// Положение боевой камеры сокращается DDA-лучом по данным вокселей, без Unity Physics.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class FollowCamera : MonoBehaviour, ILateTickable
    {
        private CameraSettings _settings;
        private ICameraLook _look;
        private IWorld _world;
        private CombatContentState _combatContent;
        private CombatCameraInputState _combatInput;
        private Transform _target;
        private Vector3 _pivot;
        private float _freeDistance;
        private bool _transitionTarget;
        private bool _hasTransition;
        private uint _transitionStartTick;
        private float _transitionStartWeight;
        private uint _seenModeChangeTick;
        private float _kickStartedAtTime;
        private float _kickDurationSeconds;
        private float _kickPitchDegrees;
        private float _kickYawDegrees;

        /// <summary>Есть ли кого показывать. До появления своего игрока камера стоит там, где стояла.</summary>
        public bool HasTarget => _target != null;

        [Inject]
        public void Construct(
            ICameraLook look,
            IWorld world,
            CombatContentState combatContent,
            CombatCameraInputState combatInput,
            CameraSettings settings)
        {
            _look = look;
            _world = world;
            _combatContent = combatContent;
            _combatInput = combatInput;
            _settings = settings;
        }

        public void SetTarget(Transform target)
        {
            _target = target;

            if (_target == null)
                return;

            _pivot = PivotOf(_target.position);
            _freeDistance = _settings.FreeStartDistance;
            ApplyTransform();
        }

        /// <summary>Коротко дёргает только камеру локального персонажа, получившего урон.</summary>
        public void Kick(Vector3 impactDirection, float degrees, float durationSeconds)
        {
            if (degrees <= 0f || durationSeconds <= 0f)
                return;

            Vector3 direction = impactDirection.sqrMagnitude > Mathf.Epsilon
                ? impactDirection.normalized
                : transform.forward;
            Vector3 localDirection = transform.InverseTransformDirection(direction);
            float horizontalSign = Mathf.Abs(localDirection.x) > Mathf.Epsilon
                ? Mathf.Sign(localDirection.x)
                : 1f;

            _kickStartedAtTime = Time.unscaledTime;
            _kickDurationSeconds = durationSeconds;
            _kickPitchDegrees = -degrees;
            _kickYawDegrees = -horizontalSign * degrees * 0.35f;
        }

        public void LateTick()
        {
            if (_target == null)
                return;

            if (_combatInput.IsCombatMode == false)
            {
                _freeDistance = math.clamp(
                    _freeDistance - _look.ConsumeZoomDelta() * _settings.FreeZoomStep,
                    _settings.FreeMinDistance,
                    _settings.FreeMaxDistance);
            }

            // Экспонента вместо линейного коэффициента: сглаживание перестаёт зависеть
            // от частоты кадров, иначе на 30 и на 144 FPS камера догоняет по-разному.
            float step = 1f - Mathf.Exp(-_settings.FollowResponsiveness * Time.deltaTime);
            _pivot = Vector3.Lerp(_pivot, PivotOf(_target.position), step);
            ApplyTransform();
        }

        private Vector3 PivotOf(Vector3 targetPosition)
        {
            return new Vector3(targetPosition.x, targetPosition.y + _settings.FreePivotHeight, targetPosition.z);
        }

        private void ApplyTransform()
        {
            Quaternion freeRotation = math.mul(quaternion.RotateY(_look.Yaw), quaternion.RotateX(_look.Pitch));
            Vector3 freePosition = _pivot - freeRotation * Vector3.forward * _freeDistance;

            // До рукопожатия чисел прицела ещё нет, но столкновение камеры нужно с первого
            // кадра: без него свободная камера проходит сквозь рельеф и показывает мир снизу.
            // Берутся умолчания — они же в ассете, и расходиться им незачем.
            CombatAimParams aim = _combatContent.IsValidated ? _combatContent.Aim : CombatAimParams.Default;

            if (_combatContent.IsValidated == false)
            {
                Vector3 freeSafePosition = CombatCameraMath.ResolveCollision(
                    _world,
                    new CombatCameraPose(_pivot, freePosition, freeRotation * Vector3.forward),
                    aim.CollisionMargin,
                    aim.CollisionProbeRadius).Position;

                transform.SetPositionAndRotation(freeSafePosition, ApplyKick(freeRotation));
                _combatInput.SetPosition(freeSafePosition);

                return;
            }

            float weight = CombatWeightAt(_combatInput.CurrentTick);
            CombatCameraPose combat = CombatCameraMath.DesiredPose(
                _target.position,
                _look.Yaw,
                _look.Pitch,
                _combatInput.Zoom,
                _combatContent.Aim);
            combat = CombatCameraMath.ResolveCollision(_world, combat, aim.CollisionMargin, aim.CollisionProbeRadius);

            Quaternion combatRotation = Quaternion.LookRotation(combat.Forward, Vector3.up);
            Vector3 transitionPivot = Vector3.Lerp(_pivot, combat.Pivot, weight);
            Vector3 transitionPosition = Vector3.Lerp(freePosition, combat.Position, weight);
            Quaternion rotation = Quaternion.Slerp(freeRotation, combatRotation, weight);
            CombatCameraPose transition = new CombatCameraPose(
                transitionPivot,
                transitionPosition,
                combat.Forward);
            Vector3 position = CombatCameraMath.ResolveCollision(
                _world,
                transition,
                aim.CollisionMargin,
                aim.CollisionProbeRadius).Position;

            transform.SetPositionAndRotation(position, ApplyKick(rotation));

            // Прицел считается от этого же числа: пока камера летит к плечу, формула боевой
            // позы даёт конечную точку, а игрок смотрит через ту камеру, что на экране.
            _combatInput.SetPosition(position);
        }

        private Quaternion ApplyKick(Quaternion rotation)
        {
            if (_kickDurationSeconds <= 0f)
                return rotation;

            float elapsed = Time.unscaledTime - _kickStartedAtTime;

            if (elapsed >= _kickDurationSeconds)
            {
                _kickDurationSeconds = 0f;

                return rotation;
            }

            float weight = 1f - Mathf.Clamp01(elapsed / _kickDurationSeconds);
            weight *= weight;
            Quaternion offset = Quaternion.Euler(
                _kickPitchDegrees * weight,
                _kickYawDegrees * weight,
                0f);

            return rotation * offset;
        }

        private float CombatWeightAt(uint tick)
        {
            if (_hasTransition == false)
            {
                _hasTransition = true;
                _seenModeChangeTick = _combatInput.ChangedAtTick;
                _transitionTarget = _combatInput.IsCombatMode;
                _transitionStartTick = tick;
                _transitionStartWeight = _transitionTarget ? 1f : 0f;
            }

            if (_seenModeChangeTick != _combatInput.ChangedAtTick)
            {
                float weightBeforeModeChange = TransitionWeightAt(tick);
                _seenModeChangeTick = _combatInput.ChangedAtTick;
                _transitionStartTick = _combatInput.ChangedAtTick;
                _transitionStartWeight = weightBeforeModeChange;
                _transitionTarget = _combatInput.IsCombatMode;
            }

            float currentWeight = TransitionWeightAt(tick);
            float nextTickWeight = TransitionWeightAt(tick + 1u);

            return CombatCameraTickInterpolation.Interpolate(
                currentWeight,
                nextTickWeight,
                _combatInput.TickPercent);
        }

        private float TransitionWeightAt(uint tick)
        {
            if (_settings.CombatTransitionTicks == 0)
                return _transitionTarget ? 1f : 0f;

            uint elapsed = tick < _transitionStartTick ? 0u : tick - _transitionStartTick;
            float progress = math.saturate(elapsed / (float)_settings.CombatTransitionTicks);
            float target = _transitionTarget ? 1f : 0f;

            return math.lerp(_transitionStartWeight, target, progress);
        }
    }
}
