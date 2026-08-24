using System.Collections.Generic;
using _Project.Code.Client.Presentation;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Streaming;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.World
{
    /// <summary>
    /// Центр резидентности клиента: мир прогружается вокруг камеры и на её радиус
    /// строятся меши.
    /// </summary>
    /// <remarks>
    /// Центром взята камера, а не позиция игрока, и это не мелочь: камера отводится орбитой
    /// на десяток метров, и при большом отдалении граница прогрузки уезжала бы в кадр.
    ///
    /// Пока камере некого показывать, источник молчит. Иначе клиент в первые кадры после
    /// подключения построил бы мир вокруг начала координат — там, где игрока нет, — и потом
    /// сразу его выгрузил.
    /// </remarks>
    public sealed class CameraResidencySource : IChunkResidencySource
    {
        private readonly FollowCamera _camera;
        private readonly int _radiusChunks;

        public CameraResidencySource(FollowCamera camera, WorldSettings settings)
        {
            _camera = camera;
            _radiusChunks = settings.VisualRadiusChunks;
        }

        public int RadiusChunks => _radiusChunks;

        public bool RequiresMesh => true;

        public void CollectCenters(List<float3> destination)
        {
            if (_camera == null || _camera.HasTarget == false)
                return;

            destination.Add((float3)_camera.transform.position);
        }
    }
}
