using _Project.Code.Shared.Net;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Один снаряд на экране: меш, скорость и страховочный срок.</summary>
    /// <remarks>
    /// Модель нарисована вдоль своей оси Y с пивотом в середине — так её и доворачивает
    /// <see cref="RotateAlongVelocity"/>. Воксельный меш уже в метрах, масштаб не нужен.
    /// </remarks>
    public sealed class FlyingProjectile
    {
        private readonly GameObject _object;

        private Vector3 _velocity;
        private float _gravity;
        private float _remainingSeconds;

        public FlyingProjectile(ProjectileVisualMessage message, Mesh mesh, Material material)
        {
            _object = new GameObject("ProjectileVisual");
            _object.AddComponent<MeshFilter>().sharedMesh = mesh;
            _object.AddComponent<MeshRenderer>().sharedMaterial = material;

            Apply(message);
        }

        public void Apply(ProjectileVisualMessage message)
        {
            _object.transform.position = message.Position;
            _velocity = message.Velocity;
            _gravity = message.Gravity;
            _remainingSeconds = message.LifetimeSeconds;
            RotateAlongVelocity();
        }

        /// <summary>Возвращает <c>true</c>, когда снаряд пора убрать по страховочному сроку.</summary>
        public bool Advance(float deltaTime)
        {
            _velocity.y += _gravity * deltaTime;
            _object.transform.position += _velocity * deltaTime;
            _remainingSeconds -= deltaTime;
            RotateAlongVelocity();

            return _remainingSeconds <= 0f;
        }

        public void Destroy()
        {
            Object.Destroy(_object);
        }

        private void RotateAlongVelocity()
        {
            if (_velocity.sqrMagnitude <= 0f)
                return;

            _object.transform.rotation = Quaternion.FromToRotation(Vector3.up, _velocity.normalized);
        }
    }
}
