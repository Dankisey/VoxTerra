using System.Runtime.InteropServices;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.World.Meshing
{
    /// <summary>Позиция в локальных координатах чанка.</summary>
    /// <remarks>
    /// Раскладка фиксирована: этот же байтовый образ уходит в вершинный буфер меша без преобразования.
    /// Канал <c>A</c> цвета обязан быть нулём — он зарезервирован под индекс слоя текстуры.
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct ChunkVertex
    {
        public float3 Position;
        public float3 Normal;
        public Color32 Color;
    }
}
