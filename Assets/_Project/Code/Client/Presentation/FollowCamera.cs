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
    /// Поворот не сглаживается, а точка вращения сглаживается: запаздывание за мышью читается
    /// как «ватная камера», а персонаж движется тиками, и сглаживание убирает ступеньки.
    /// Кадровый шаг — <c>ILateTickable</c>, чтобы порядок относительно интерполяции задавал инсталлер.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class FollowCamera : MonoBehaviour, ILateTickable
    {
        private readonly CameraKick _kick = new();

        private CameraSettings _settings;
        private ICameraLook _look;
        private IWorld _world;
        private CombatContentState _combatContent;
        private CombatCameraInputState _combatInput;
        private CombatCameraTransition _transition;
        private Transform _target;
        private Vector3 _pivot;
        private float _freeDistance;

        public bool HasTarget => _target != null;

        [Inject]
        public void Construct(
            ICameraLook look,
            IWorld world,
            CombatContentState combatContent,
            CombatCameraInputState combatInput,
            CameraSettings settings
        )
        {
            _look = look;
            _world = world;
            _combatContent = combatContent;
            _combatInput = combatInput;
            _settings = settings;
            _transition = new CombatCameraTransition(settings);
        }

        public void SetTarget(Transform target)
        {
            _target = target;

            if (_target == null)
                return;

            _pivot = PivotOf(_target.position);
            _freeDistance = _settings.FreeStartDistance;
            ApplyPose();
        }

        public void Kick(Vector3 impactDirection, float degrees, float durationSeconds)
        {
            if (degrees <= 0f || durationSeconds <= 0f)
                return;

            bool hasDirection = impactDirection.sqrMagnitude > Mathf.Epsilon;
            Vector3 direction = hasDirection ? impactDirection.normalized : transform.forward;
            Vector3 localDirection = transform.InverseTransformDirection(direction);
            bool hasSideComponent = Mathf.Abs(localDirection.x) > Mathf.Epsilon;
            float horizontalSign = hasSideComponent ? Mathf.Sign(localDirection.x) : 1f;

            _kick.Start(horizontalSign, degrees, durationSeconds, Time.unscaledTime);
        }

        public void LateTick()
        {
            if (_target == null)
                return;

            if (_combatInput.IsCombatMode == false)
                ApplyFreeZoom();

            // Экспонента, а не линейный коэффициент: иначе на 30 и на 144 FPS камера догоняет по-разному.
            float followStep = 1f - Mathf.Exp(-_settings.FollowResponsiveness * Time.deltaTime);
            _pivot = Vector3.Lerp(_pivot, PivotOf(_target.position), followStep);
            ApplyPose();
        }

        private void ApplyFreeZoom()
        {
            float zoomDistance = _look.ConsumeZoomDelta() * _settings.FreeZoomStep;
            _freeDistance = math.clamp(_freeDistance - zoomDistance, _settings.FreeMinDistance, _settings.FreeMaxDistance);
        }

        private Vector3 PivotOf(Vector3 targetPosition)
        {
            return new Vector3(targetPosition.x, targetPosition.y + _settings.FreePivotHeight, targetPosition.z);
        }

        private void ApplyPose()
        {
            Quaternion freeRotation = math.mul(quaternion.RotateY(_look.Yaw), quaternion.RotateX(_look.Pitch));
            Vector3 freePosition = _pivot - freeRotation * Vector3.forward * _freeDistance;

            if (_combatContent.IsValidated)
                ApplyCombatPose(freePosition, freeRotation);
            else
                ApplyFreePose(freePosition, freeRotation);
        }

        /// <remarks>
        /// До рукопожатия чисел прицела нет, но без столкновения камера прошла бы сквозь рельеф,
        /// поэтому берутся умолчания — они же лежат в ассете.
        /// </remarks>
        private void ApplyFreePose(Vector3 freePosition, Quaternion freeRotation)
        {
            CombatAimParams aim = CombatAimParams.Default;
            CombatCameraPose pose = new(_pivot, freePosition, freeRotation * Vector3.forward);
            Vector3 position = ResolveCollision(pose, aim).Position;

            PlaceCamera(position, freeRotation);
        }

        private void ApplyCombatPose(Vector3 freePosition, Quaternion freeRotation)
        {
            CombatAimParams aim = _combatContent.Aim;
            float combatWeight = _transition.WeightAt(_combatInput);

            CombatCameraPose desiredCombat = CombatCameraMath.DesiredPose(
                _target.position,
                _look.Yaw,
                _look.Pitch,
                _combatInput.Zoom,
                aim
            );
            CombatCameraPose combat = ResolveCollision(desiredCombat, aim);

            Quaternion combatRotation = Quaternion.LookRotation(combat.Forward, Vector3.up);
            Vector3 transitionPivot = Vector3.Lerp(_pivot, combat.Pivot, combatWeight);
            Vector3 transitionPosition = Vector3.Lerp(freePosition, combat.Position, combatWeight);
            Quaternion rotation = Quaternion.Slerp(freeRotation, combatRotation, combatWeight);
            CombatCameraPose transition = new(transitionPivot, transitionPosition, combat.Forward);
            Vector3 position = ResolveCollision(transition, aim).Position;

            PlaceCamera(position, rotation);
        }

        private CombatCameraPose ResolveCollision(CombatCameraPose pose, CombatAimParams aim)
        {
            return CombatCameraMath.ResolveCollision(_world, pose, aim.CollisionMargin, aim.CollisionProbeRadius);
        }

        /// <remarks>Прицел считается от положения камеры на экране, поэтому оно уходит и во ввод.</remarks>
        private void PlaceCamera(Vector3 position, Quaternion rotation)
        {
            Quaternion kickedRotation = _kick.ApplyTo(rotation, Time.unscaledTime);

            transform.SetPositionAndRotation(position, kickedRotation);
            _combatInput.SetPosition(position);
        }
    }
}
