using System.Collections.Generic;
using _Project.Code.Client.Presentation;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Streaming;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.World
{
    /// <remarks>
    /// Центр — камера, а не игрок: на большом отдалении граница прогрузки иначе уезжала бы в кадр.
    /// Без цели источник молчит, чтобы не строить мир вокруг начала координат.
    /// </remarks>
    public sealed class CameraResidencySource : IChunkResidencySource
    {
        private readonly FollowCamera _camera;

        public CameraResidencySource(FollowCamera camera, WorldSettings settings)
        {
            _camera = camera;
            RadiusChunks = settings.VisualRadiusChunks;
        }

        public int RadiusChunks { get; }
        public bool RequiresMesh => true;
        public bool RequiresPathGraph => false;

        public void CollectCenters(List<float3> destination)
        {
            bool hasCameraTarget = _camera != null && _camera.HasTarget;

            if (hasCameraTarget)
                destination.Add((float3)_camera.transform.position);
        }
    }
}
