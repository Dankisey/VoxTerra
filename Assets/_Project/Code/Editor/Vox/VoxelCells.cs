using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Editor.Vox
{
    /// <summary>Сетка вокселей части, которую рисует скрипт: блоки, срезы рёбер, перекраска и сборка меша.</summary>
    /// <remarks>Оси Unity: X вправо, Y вверх, Z вперёд. Нулевой цвет — пустая клетка.</remarks>
    public sealed class VoxelCells
    {
        private const int EDGE_SIDES = 2;

        private readonly byte[,,] _colors;
        private readonly int3 _size;
        private readonly Color32[] _palette;
        private readonly float _voxelSize;

        public VoxelCells(int width, int height, int depth, Color32[] palette, float voxelSize)
        {
            _size = new int3(width, height, depth);
            _colors = new byte[width, height, depth];
            _palette = palette;
            _voxelSize = voxelSize;
        }

        public void Box(int x, int y, int z, int width, int height, int depth, byte color)
        {
            for (int vx = x; vx < x + width; vx++)
            {
                for (int vy = y; vy < y + height; vy++)
                {
                    for (int vz = z; vz < z + depth; vz++)
                        _colors[vx, vy, vz] = color;
                }
            }
        }

        /// <summary>Блок без вокселей на рёбрах и углах: срез в один воксель, как у головы игрока.</summary>
        public void ChamferedBox(int x, int y, int z, int width, int height, int depth, byte color)
        {
            for (int vx = x; vx < x + width; vx++)
            {
                for (int vy = y; vy < y + height; vy++)
                {
                    for (int vz = z; vz < z + depth; vz++)
                    {
                        int outerSides = IsOuter(vx, x, width) + IsOuter(vy, y, height) + IsOuter(vz, z, depth);
                        bool isOnEdge = outerSides >= EDGE_SIDES;

                        if (isOnEdge == false)
                            _colors[vx, vy, vz] = color;
                    }
                }
            }
        }

        /// <summary>Блок без вокселей только на вертикальных рёбрах: верх и низ плоские, как у торса игрока.</summary>
        public void BoxWithCutVerticalEdges(int x, int y, int z, int width, int height, int depth, byte color)
        {
            for (int vx = x; vx < x + width; vx++)
            {
                for (int vy = y; vy < y + height; vy++)
                {
                    for (int vz = z; vz < z + depth; vz++)
                    {
                        int outerSides = IsOuter(vx, x, width) + IsOuter(vz, z, depth);
                        bool isOnVerticalEdge = outerSides >= EDGE_SIDES;

                        if (isOnVerticalEdge == false)
                            _colors[vx, vy, vz] = color;
                    }
                }
            }
        }

        /// <summary>Один горизонтальный слой — прямоугольник со скруглёнными углами радиусом <paramref name="round"/> вокселей.</summary>
        /// <param name="right">Граница справа, не включая её; так же <paramref name="front"/>.</param>
        public void RoundedLayer(int y, int left, int right, int back, int front, int round, byte color)
        {
            float radius = round;

            for (int vx = left; vx < right; vx++)
            {
                for (int vz = back; vz < front; vz++)
                {
                    float cornerX = math.max(math.max(left + radius - (vx + 0.5f), vx + 0.5f - (right - radius)), 0f);
                    float cornerZ = math.max(math.max(back + radius - (vz + 0.5f), vz + 0.5f - (front - radius)), 0f);
                    bool isInside = cornerX * cornerX + cornerZ * cornerZ <= radius * radius;

                    if (isInside)
                        _colors[vx, y, vz] = color;
                }
            }
        }

        /// <summary>Перекрашивает только уже заполненные воксели: срезанные рёбра остаются пустыми.</summary>
        public void Paint(int x, int y, int z, int width, int height, int depth, byte color)
        {
            for (int vx = x; vx < x + width; vx++)
            {
                for (int vy = y; vy < y + height; vy++)
                {
                    for (int vz = z; vz < z + depth; vz++)
                    {
                        if (_colors[vx, vy, vz] != 0)
                            _colors[vx, vy, vz] = color;
                    }
                }
            }
        }

        /// <param name="pivot">Точка крепления в вокселях этой сетки.</param>
        public Mesh Build(string name, Vector3 pivot)
        {
            List<VoxVoxel> voxels = Voxels();
            VoxModel model = new VoxModel(VoxMeshBuilder.ToFileAxes(_size), voxels.ToArray(), _palette, true, 1);

            return VoxMeshBuilder.Build(model, _voxelSize, pivot, name);
        }

        private static int IsOuter(int value, int start, int length)
        {
            bool isOuter = value == start || value == start + length - 1;

            return isOuter ? 1 : 0;
        }

        private List<VoxVoxel> Voxels()
        {
            List<VoxVoxel> voxels = new List<VoxVoxel>();

            for (int x = 0; x < _size.x; x++)
            {
                for (int y = 0; y < _size.y; y++)
                {
                    for (int z = 0; z < _size.z; z++)
                    {
                        byte color = _colors[x, y, z];

                        if (color != 0)
                            voxels.Add(new VoxVoxel((byte)x, (byte)z, (byte)y, color));
                    }
                }
            }

            return voxels;
        }
    }
}
