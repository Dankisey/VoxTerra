#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.WorldDebug
{
    public sealed class ChunkBoundaryViewFactory
    {
        public ChunkBoundaryView Create(Material material)
        {
            GameObject instance = new GameObject(ChunkBoundaryView.OBJECT_NAME);
            ChunkBoundaryView view = instance.AddComponent<ChunkBoundaryView>();
            view.Configure(material);
            return view;
        }
    }
}
#endif

