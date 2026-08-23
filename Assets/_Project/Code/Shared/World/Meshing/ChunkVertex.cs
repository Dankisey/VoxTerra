using System.Runtime.InteropServices;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.World.Meshing
{
    /// <summary>
    /// Вершина меша чанка: позиция в локальных координатах чанка, нормаль грани и цвет.
    /// </summary>
    /// <remarks>
    /// Текстур нет: цвет типа блока, умноженный на затенение в углах, едет прямо в вершине.
    ///
    /// Канал <c>A</c> цвета не используется и обязан быть нулём. Он зарезервирован под индекс
    /// слоя текстуры: решение «цвет в вершине, без текстур» принято осознанно, но переход
    /// на texture array не должен требовать переписывания формата вершины и всего,
    /// что от него зависит.
    ///
    /// Раскладка полей фиксирована атрибутом, потому что этот же байтовый образ уходит
    /// в вершинный буфер меша без промежуточного преобразования.
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct ChunkVertex
    {
        public float3 Position;
        public float3 Normal;
        public Color32 Color;
    }
}
