using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Один снаряд на экране: меш, дуга, страховочный срок и уходящее смещение от дуги.</summary>
    /// <remarks>
    /// Модель нарисована вдоль своей оси Y с пивотом в середине — так её и доворачивает
    /// <see cref="RotateAlong"/>. Воксельный меш уже в метрах, масштаб не нужен.
    /// В воде дуга гаснет по тем же долям, что и снаряд симуляции (<see cref="ProjectileMotion"/>),
    /// иначе стрела на экране летела бы под водой дальше настоящей.
    /// </remarks>
    public sealed class FlyingProjectile
    {
        private readonly GameObject _object;
        private readonly ProjectileDefinition _definition;

        private Vector3 _arcPosition;
        private Vector3 _velocity;
        private float _gravity;
        private float _remainingSeconds;
        private float _elapsedSeconds;
        private ProjectileLaunchOffset _launchOffset;

        /// <param name="definition">Определение снаряда ради воды; без него дуга воду не замечает.</param>
        public FlyingProjectile(ProjectileVisualMessage message, ProjectileDefinition definition, Mesh mesh, Material material)
        {
            _definition = definition;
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
        public bool Advance(float deltaTime, IWorld world)
        {
            bool feelsWater = _definition != null;
            bool isInWater = feelsWater && ProjectileMotion.IsInWater(world, _arcPosition);
            float gravity = isInWater ? _gravity * _definition.WaterGravityScale : _gravity;

            _velocity.y += gravity * deltaTime;
            _arcPosition += _velocity * deltaTime;

            bool hasEnteredWater = feelsWater && isInWater == false && ProjectileMotion.IsInWater(world, _arcPosition);

            if (hasEnteredWater)
                _velocity *= _definition.WaterSpeedShare;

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
