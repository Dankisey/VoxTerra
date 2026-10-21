using System.Runtime.InteropServices;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.World.Meshing
{

    [StructLayout(LayoutKind.Sequential)]
    public struct ChunkVertex
    {
        public float3 Position;
        public float3 Normal;
        public Color32 Color;
    }
}
