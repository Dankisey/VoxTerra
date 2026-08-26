using System.Collections.Generic;
using _Project.Code.Shared.World.Meshing;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Editor.Vox
{
    /// <summary>
    /// Собирает меш части тела из разобранного <c>.vox</c>: грань между двумя заполненными
    /// вокселями не строится, цвет вокселя уезжает в цвет вершины.
    /// </summary>
    /// <remarks>
    /// Базис граней и порядок обхода углов берутся из <see cref="ChunkFaces"/> — того же кода,
    /// которым мешируется мир. Своя копия таблицы направлений рано или поздно разъедется
    /// с мировой, и половина частей окажется вывернутой наизнанку.
    ///
    /// Greedy meshing здесь не нужен: часть тела — это сотни вокселей, а не тысячи.
    ///
    /// <b>Оси.</b> В <c>.vox</c> вверх смотрит Z, в Unity — Y, и системы координат разной
    /// хиральности. Перестановка Y и Z даёт при этом <b>не зеркало, а совпадение</b>:
    /// правая тройка (право, вглубь, вверх) переходит в левую (право, вверх, вглубь),
    /// то есть каждая ось остаётся тем же физическим направлением. Перестановка живёт
    /// в <see cref="ToUnityAxes"/> и <see cref="ToFileAxes"/>, руками её больше нигде не пишем.
    /// </remarks>
    public static class VoxMeshBuilder
    {
        private const int COORDINATE_LIMIT = 255;
        private const int Y_SHIFT = 8;
        private const int X_SHIFT = 16;

        private static readonly float3 CellCenter = new float3(0.5f, 0.5f, 0.5f);

        /// <summary>Габариты модели в осях Unity, в вокселях.</summary>
        public static int3 SizeInUnityAxes(VoxModel model)
        {
            return ToUnityAxes(model.Size);
        }

        /// <summary>
        /// Точка модели, которая станет нулём меша: в осях Unity, в вокселях <b>самой модели</b>.
        /// </summary>
        /// <remarks>
        /// Воксели тут собственные, а не базовые: модель двойной кратности мельче зерном,
        /// и её середина лежит на вдвое большем номере вокселя. <see cref="VoxPivot.BottomCenter"/>
        /// и <see cref="VoxPivot.Center"/> считаются от габаритов и подстраиваются сами,
        /// а <see cref="VoxPivot.Custom"/> набирается руками — его числа при смене кратности
        /// надо пересчитать.
        /// </remarks>
        public static Vector3 PivotOf(VoxModel model, VoxPivot pivot, Vector3 customPivotVoxels)
        {
            int3 size = SizeInUnityAxes(model);

            switch (pivot)
            {
                case VoxPivot.Center:
                    return new Vector3(size.x * 0.5f, size.y * 0.5f, size.z * 0.5f);

                case VoxPivot.Custom:
                    return customPivotVoxels;

                default:
                    return new Vector3(size.x * 0.5f, 0f, size.z * 0.5f);
            }
        }

        /// <summary>
        /// Строит меш. <paramref name="pivotVoxels"/> задаётся в осях Unity и в вокселях:
        /// эта точка модели станет нулём меша.
        /// </summary>
        public static Mesh Build(VoxModel model, float voxelSize, Vector3 pivotVoxels, string name)
        {
            HashSet<int> filled = FilledCellsOf(model);

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Color32> colors = new List<Color32>();
            List<int> triangles = new List<int>();

            float3 pivot = pivotVoxels;

            foreach (VoxVoxel voxel in model.Voxels)
            {
                int3 cell = ToUnityAxes(new int3(voxel.X, voxel.Y, voxel.Z));
                Color32 color = model.Palette[voxel.ColorIndex];

                for (int direction = 0; direction < ChunkFaces.DIRECTION_COUNT; direction++)
                {
                    ChunkFaces.BasisOf(direction, out int3 normal, out int3 right, out int3 up);

                    if (IsFilled(filled, cell + normal))
                        continue;

                    float3 faceCenter = cell + CellCenter + (float3)normal * 0.5f - pivot;
                    int firstVertex = vertices.Count;

                    for (int corner = 0; corner < ChunkFaces.CORNER_COUNT; corner++)
                    {
                        float rightStep = ChunkFaces.RightStepOf(corner) - 0.5f;
                        float upStep = ChunkFaces.UpStepOf(corner) - 0.5f;
                        float3 position = (faceCenter + (float3)right * rightStep + (float3)up * upStep) * voxelSize;

                        vertices.Add(position);
                        normals.Add((float3)normal);
                        colors.Add(color);
                    }

                    triangles.Add(firstVertex);
                    triangles.Add(firstVertex + 1);
                    triangles.Add(firstVertex + 2);
                    triangles.Add(firstVertex);
                    triangles.Add(firstVertex + 2);
                    triangles.Add(firstVertex + 3);
                }
            }

            Mesh mesh = new Mesh { name = name };

            if (vertices.Count > ushort.MaxValue)
                mesh.indexFormat = IndexFormat.UInt32;

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            return mesh;
        }

        /// <summary>Перекладывает координату из осей файла (вверх — Z) в оси Unity (вверх — Y).</summary>
        public static int3 ToUnityAxes(int3 fileCoordinate)
        {
            return new int3(fileCoordinate.x, fileCoordinate.z, fileCoordinate.y);
        }

        /// <summary>Обратная перекладка. Совпадает с прямой — это та же перестановка двух осей.</summary>
        public static int3 ToFileAxes(int3 unityCoordinate)
        {
            return new int3(unityCoordinate.x, unityCoordinate.z, unityCoordinate.y);
        }

        private static HashSet<int> FilledCellsOf(VoxModel model)
        {
            HashSet<int> filled = new HashSet<int>();

            foreach (VoxVoxel voxel in model.Voxels)
                filled.Add(KeyOf(new int3(voxel.X, voxel.Y, voxel.Z)));

            return filled;
        }

        private static bool IsFilled(HashSet<int> filled, int3 unityCell)
        {
            int3 fileCell = ToFileAxes(unityCell);

            if (math.any(fileCell < 0) || math.any(fileCell > COORDINATE_LIMIT))
                return false;

            return filled.Contains(KeyOf(fileCell));
        }

        /// <summary>Упаковывает координату вокселя в один int: в файле каждая ось не больше байта.</summary>
        private static int KeyOf(int3 fileCell)
        {
            return (fileCell.x << X_SHIFT) | (fileCell.y << Y_SHIFT) | fileCell.z;
        }
    }
}
