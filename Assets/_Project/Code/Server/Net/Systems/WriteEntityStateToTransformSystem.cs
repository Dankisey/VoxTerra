using _Project.Code.Shared.EntitasCore;
using UnityEngine;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>
    /// Переносит позицию и поворот сущности в <c>Transform</c> её сетевого объекта.
    /// </summary>
    /// <remarks>
    /// Это единственное место на сервере, где симуляция встречается с объектами сцены.
    /// Сами системы движения <c>Transform</c> не трогают: они считают арифметику над
    /// компонентами, а репликация — задача <c>NetworkTransform</c>, которому нужен
    /// заполненный <c>Transform</c>.
    /// </remarks>
    public sealed class WriteEntityStateToTransformSystem : IteratingSystem
    {
        private readonly NetworkObjectRegistry _objects;

        public WriteEntityStateToTransformSystem(Contexts contexts, NetworkObjectRegistry objects)
            : base(contexts.game, GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.Position,
                GameMatcher.Rotation))
        {
            _objects = objects;
        }

        protected override void Execute(GameEntity entity)
        {
            if (_objects.TryGet(entity.networkId.Value, out Transform objectTransform) == false)
                return;

            objectTransform.SetPositionAndRotation(entity.position.Value, entity.rotation.Value);
        }
    }
}
