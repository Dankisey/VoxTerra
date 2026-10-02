using _Project.Code.Shared.Net;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Один снаряд на экране: меш, дуга, страховочный срок и уходящее смещение от дуги.</summary>
    /// <remarks>
    /// Модель нарисована вдоль своей оси Y с пивотом в середине — так её и доворачивает
    /// <see cref="RotateAlong"/>. Воксельный меш уже в метрах, масштаб не нужен.
    /// </remarks>
    public sealed class FlyingProjectile
    {
        private readonly GameObject _object;

        private Vector3 _arcPosition;
        private Vector3 _velocity;
        private float _gravity;
        private float _remainingSeconds;
        private float _elapsedSeconds;
        private ProjectileLaunchOffset _launchOffset;

        public FlyingProjectile(ProjectileVisualMessage message, Mesh mesh, Material material)
        {
            _object = new GameObject("ProjectileVisual");
            _object.AddComponent<MeshFilter>().sharedMesh = mesh;
            _object.AddComponent<MeshRenderer>().sharedMaterial = material;

            Apply(message);
        }

        /// <summary>Переставляет дугу на присланную. Начатое схождение из руки продолжается к новой дуге.</summary>
        public void Apply(ProjectileVisualMessage message)
        {
            _arcPosition = message.Position;
            _velocity = message.Velocity;
            _gravity = message.Gravity;
            _remainingSeconds = message.LifetimeSeconds;
            Show();
        }

        /// <summary>Начинает полёт из видимой точки и за <paramref name="catchUpSeconds"/> сводит его с дугой.</summary>
        public void StartFrom(Vector3 visibleOrigin, float catchUpSeconds)
        {
            Vector3 offset = visibleOrigin - _arcPosition;

            _elapsedSeconds = 0f;
            _launchOffset = new ProjectileLaunchOffset(offset, catchUpSeconds);
            Show();
        }

        /// <summary>Возвращает <c>true</c>, когда снаряд пора убрать по страховочному сроку.</summary>
        public bool Advance(float deltaTime)
        {
            _velocity.y += _gravity * deltaTime;
            _arcPosition += _velocity * deltaTime;
            _elapsedSeconds += deltaTime;
            _remainingSeconds -= deltaTime;
            Show();

            return _remainingSeconds <= 0f;
        }

        public void Destroy()
        {
            Object.Destroy(_object);
        }

        /// <remarks>
        /// Снаряд смотрит по дуге, а не по пути схождения: так он вылетает из лука под тем же углом,
        /// под которым лежал на тетиве, а не доворачивается к груди.
        /// </remarks>
        private void Show()
        {
            _object.transform.position = _arcPosition + _launchOffset.At(_elapsedSeconds);
            RotateAlong(_velocity);
        }

        private void RotateAlong(Vector3 velocity)
        {
            if (velocity.sqrMagnitude <= 0f)
                return;

            _object.transform.rotation = Quaternion.FromToRotation(Vector3.up, velocity.normalized);
        }
    }
}
