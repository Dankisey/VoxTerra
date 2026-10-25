using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Editor.Vox
{
    public sealed class VoxelCells
    {
        private const int EDGE_SIDES = 2;

        private readonly byte[,,] _colors;
        private readonly int3 _size;
        private readonly Color32[] _palette;
        private readonly float _voxelSize;
        private readonly VoxMeshBuilder _voxMeshBuilder = new VoxMeshBuilder();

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

        public void FillChamferedBox(int x, int y, int z, int width, int height, int depth, byte color)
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

        public void FillBoxWithCutVerticalEdges(int x, int y, int z, int width, int height, int depth, byte color)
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

        public void FillRoundedLayer(int y, int left, int right, int back, int front, int round, byte color)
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

        public Mesh Build(string name, Vector3 pivot)
        {
            List<VoxVoxel> voxels = Voxels();
            VoxModel model = new VoxModel(_voxMeshBuilder.ToFileAxes(_size), voxels.ToArray(), _palette, true, 1);

            return _voxMeshBuilder.Build(model, _voxelSize, pivot, name, false);
        }

        private int IsOuter(int value, int start, int length)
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
