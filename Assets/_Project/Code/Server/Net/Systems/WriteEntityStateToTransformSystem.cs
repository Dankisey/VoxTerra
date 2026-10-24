using _Project.Code.Shared.EntitasCore;
using UnityEngine;

namespace _Project.Code.Server.Net.Systems
{
    public sealed class WriteEntityStateToTransformSystem : IteratingSystem
    {
        private readonly NetworkObjectRegistry _objects;

        public WriteEntityStateToTransformSystem(Contexts contexts, NetworkObjectRegistry objects)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.Rotation))
        {
            _objects = objects;
        }

        protected override void Execute(GameEntity entity)
        {
            if (_objects.TryGet(entity.networkId.Value, out Transform objectTransform))
                objectTransform.SetPositionAndRotation(entity.position.Value, entity.rotation.Value);
        }
    }
}
