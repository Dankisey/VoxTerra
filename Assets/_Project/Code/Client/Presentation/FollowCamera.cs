using _Project.Code.Client.Features.Input;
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
    /// Столкновений камеры с миром здесь нет: они появятся вместе с воксельным миром
    /// в вехе M3, когда станет по чему их считать.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class FollowCamera : MonoBehaviour, ILateTickable
    {
        /// <summary>Высота точки, вокруг которой вращается камера. Примерно грудь персонажа.</summary>
        [SerializeField] private float _pivotHeight = 1.4f;

        [SerializeField, Min(0f)] private float _minDistance = 3f;
        [SerializeField, Min(0f)] private float _maxDistance = 12f;
        [SerializeField, Min(0f)] private float _distance = 7f;
        [SerializeField, Min(0f)] private float _zoomStep = 1f;
        [SerializeField, Min(0f)] private float _followResponsiveness = 12f;

        private ICameraLook _look;
        private Transform _target;
        private Vector3 _pivot;

        /// <summary>Есть ли кого показывать. До появления своего игрока камера стоит там, где стояла.</summary>
        public bool HasTarget => _target != null;

        [Inject]
        public void Construct(ICameraLook look)
        {
            _look = look;
        }

        public void SetTarget(Transform target)
        {
            _target = target;

            if (_target == null)
                return;

            _pivot = PivotOf(_target.position);
            ApplyTransform();
        }

        public void LateTick()
        {
            if (_target == null)
                return;

            _distance = math.clamp(_distance - _look.ConsumeZoomDelta() * _zoomStep, _minDistance, _maxDistance);

            // Экспонента вместо линейного коэффициента: сглаживание перестаёт зависеть
            // от частоты кадров, иначе на 30 и на 144 FPS камера догоняет по-разному.
            float step = 1f - Mathf.Exp(-_followResponsiveness * Time.deltaTime);
            _pivot = Vector3.Lerp(_pivot, PivotOf(_target.position), step);

            ApplyTransform();
        }

        private Vector3 PivotOf(Vector3 targetPosition)
        {
            return new Vector3(targetPosition.x, targetPosition.y + _pivotHeight, targetPosition.z);
        }

        private void ApplyTransform()
        {
            Quaternion rotation = math.mul(quaternion.RotateY(_look.Yaw), quaternion.RotateX(_look.Pitch));

            transform.SetPositionAndRotation(_pivot - rotation * Vector3.forward * _distance, rotation);
        }
    }
}
