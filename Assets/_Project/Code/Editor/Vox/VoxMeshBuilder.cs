using System.Collections.Generic;
using _Project.Code.Shared.World.Meshing;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Editor.Vox
{
    /// <summary>
    /// Собирает меш части из <c>.vox</c>: грань между двумя заполненными вокселями не строится,
    /// цвет вокселя уезжает в цвет вершины.
    /// </summary>
    /// <remarks>
    /// Базис граней берётся из <see cref="ChunkFaces"/> — того же кода, что мешит мир: своя копия
    /// таблицы рано или поздно вывернула бы части наизнанку. Перестановка осей Y и Z между файлом
    /// и Unity — не зеркало, а совпадение: правая тройка файла переходит в левую Unity.
    /// </remarks>
    public static class VoxMeshBuilder
    {
        private const int COORDINATE_LIMIT = 255;
        private const int Y_SHIFT = 8;
        private const int X_SHIFT = 16;
        private const float HALF = 0.5f;

        private static readonly float3 CellCenter = new(HALF, HALF, HALF);

        public static int3 SizeInUnityAxes(VoxModel model)
        {
            return ToUnityAxes(model.Size);
        }

        /// <summary>Точка, которая станет нулём меша: в осях Unity, в вокселях самой модели.</summary>
        /// <remarks>Числа <see cref="VoxPivot.Custom"/> при смене кратности надо пересчитать руками.</remarks>
        public static Vector3 PivotOf(VoxModel model, VoxPivot pivot, Vector3 customPivotVoxels)
        {
            int3 size = SizeInUnityAxes(model);

            return pivot switch
            {
                VoxPivot.Center => new Vector3(size.x * HALF, size.y * HALF, size.z * HALF),

                VoxPivot.Custom => customPivotVoxels,

                _ => new Vector3(size.x * HALF, 0f, size.z * HALF)
            };
        }

        public static Mesh Build(VoxModel model, float voxelSize, Vector3 pivotVoxels, string name)
        {
            HashSet<int> filled = FilledCellsOf(model);
            MeshLists lists = new();

            foreach (VoxVoxel voxel in model.Voxels)
                AddVisibleFaces(voxel, model, filled, voxelSize, pivotVoxels, lists);

            return lists.ToMesh(name);
        }

        public static int3 ToUnityAxes(int3 fileCoordinate)
        {
            return new int3(fileCoordinate.x, fileCoordinate.z, fileCoordinate.y);
        }

        /// <summary>Совпадает с прямой перекладкой: это та же перестановка двух осей.</summary>
        public static int3 ToFileAxes(int3 unityCoordinate)
        {
            return new int3(unityCoordinate.x, unityCoordinate.z, unityCoordinate.y);
        }

        private static void AddVisibleFaces(
            VoxVoxel voxel,
            VoxModel model,
            HashSet<int> filled,
            float voxelSize,
            float3 pivot,
            MeshLists lists
        )
        {
            int3 cell = ToUnityAxes(new int3(voxel.X, voxel.Y, voxel.Z));
            Color32 color = model.Palette[voxel.ColorIndex];

            for (int direction = 0; direction < ChunkFaces.DIRECTION_COUNT; direction++)
            {
                ChunkFaces.BasisOf(direction, out int3 normal, out int3 right, out int3 up);
                bool isHidden = IsFilled(filled, cell + normal);

                if (isHidden == false)
                    AddFace(cell, normal, right, up, color, voxelSize, pivot, lists);
            }
        }

        private static void AddFace(
            int3 cell,
            int3 normal,
            int3 right,
            int3 up,
            Color32 color,
            float voxelSize,
            float3 pivot,
            MeshLists lists
        )
        {
            float3 faceCenter = cell + CellCenter + (float3)normal * HALF - pivot;
            int firstVertex = lists.Vertices.Count;

            for (int corner = 0; corner < ChunkFaces.CORNER_COUNT; corner++)
            {
                float rightStep = ChunkFaces.RightStepOf(corner) - HALF;
                float upStep = ChunkFaces.UpStepOf(corner) - HALF;
                float3 cornerOffset = (float3)right * rightStep + (float3)up * upStep;
                float3 position = (faceCenter + cornerOffset) * voxelSize;

                lists.Vertices.Add(position);
                lists.Normals.Add((float3)normal);
                lists.Colors.Add(color);
            }

            lists.AddQuad(firstVertex);
        }

        private static HashSet<int> FilledCellsOf(VoxModel model)
        {
            HashSet<int> filled = new();

            foreach (VoxVoxel voxel in model.Voxels)
                filled.Add(KeyOf(new int3(voxel.X, voxel.Y, voxel.Z)));

            return filled;
        }

        private static bool IsFilled(HashSet<int> filled, int3 unityCell)
        {
            int3 fileCell = ToFileAxes(unityCell);
            bool isOutsideFile = math.any(fileCell < 0) || math.any(fileCell > COORDINATE_LIMIT);

            return isOutsideFile == false && filled.Contains(KeyOf(fileCell));
        }

        /// <summary>В файле каждая ось не больше байта, поэтому координата помещается в один int.</summary>
        private static int KeyOf(int3 fileCell)
        {
            return (fileCell.x << X_SHIFT) | (fileCell.y << Y_SHIFT) | fileCell.z;
        }

        private sealed class MeshLists
        {
            public readonly List<Vector3> Vertices = new();
            public readonly List<Vector3> Normals = new();
            public readonly List<Color32> Colors = new();
            public readonly List<int> Triangles = new();

            public void AddQuad(int firstVertex)
            {
                Triangles.Add(firstVertex);
                Triangles.Add(firstVertex + 1);
                Triangles.Add(firstVertex + 2);
                Triangles.Add(firstVertex);
                Triangles.Add(firstVertex + 2);
                Triangles.Add(firstVertex + 3);
            }

            public Mesh ToMesh(string name)
            {
                Mesh mesh = new() { name = name };
                bool needsWideIndices = Vertices.Count > ushort.MaxValue;

                if (needsWideIndices)
                    mesh.indexFormat = IndexFormat.UInt32;

                mesh.SetVertices(Vertices);
                mesh.SetNormals(Normals);
                mesh.SetColors(Colors);
                mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateBounds();

                return mesh;
            }
        }
    }
}
