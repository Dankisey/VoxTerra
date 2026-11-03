using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.World.Meshing;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Editor.Vox
{
    public sealed class VoxMeshBuilder
    {
        private const int COORDINATE_LIMIT = 255;
        private const int Y_SHIFT = 8;
        private const int X_SHIFT = 16;
        private const float HALF = 0.5f;
        private const int COLOR_GROUP_ROW_SIZE = 32;
        private const int COLORS_PER_RAMP_STEP = 8;
        private const int COLOR_GROUP_CHANNEL = 1;
        private const int FIRST_COLOR_INDEX = 1;
        private const CharacterColorGroup LAST_COLOR_GROUP = CharacterColorGroup.SkinHorn;

        private readonly float3 _cellCenter = new(HALF, HALF, HALF);

        public int3 SizeInUnityAxes(VoxModel model)
        {
            return ToUnityAxes(model.Size);
        }

        public Vector3 PivotOf(VoxModel model, VoxPivot pivot, Vector3 customPivotVoxels)
        {
            int3 size = SizeInUnityAxes(model);

            return pivot switch
            {
                VoxPivot.Center => new Vector3(size.x * HALF, size.y * HALF, size.z * HALF),

                VoxPivot.Custom => customPivotVoxels,

                _ => new Vector3(size.x * HALF, 0f, size.z * HALF)
            };
        }

        public Mesh Build(VoxModel model, float voxelSize, Vector3 pivotVoxels, string name, bool hasColorGroups)
        {
            HashSet<int> filled = FilledCellsOf(model);
            MeshLists lists = new() { HasColorGroups = hasColorGroups };

            foreach (VoxVoxel voxel in model.Voxels)
                AddVisibleFaces(voxel, model, filled, voxelSize, pivotVoxels, lists);

            return lists.ToMesh(name);
        }

        public CharacterColorGroup ColorGroupOf(int colorIndex)
        {
            int row = (colorIndex - FIRST_COLOR_INDEX) / COLOR_GROUP_ROW_SIZE;
            bool isKnownGroup = row >= 0 && row <= (int)LAST_COLOR_GROUP;

            return isKnownGroup ? (CharacterColorGroup)row : CharacterColorGroup.None;
        }

        public int RampStepOf(int colorIndex)
        {
            bool isGrouped = ColorGroupOf(colorIndex) != CharacterColorGroup.None;
            int placeInRow = (colorIndex - FIRST_COLOR_INDEX) % COLOR_GROUP_ROW_SIZE;

            return isGrouped ? placeInRow / COLORS_PER_RAMP_STEP : 0;
        }

        public int3 ToUnityAxes(int3 fileCoordinate)
        {
            return new int3(fileCoordinate.x, fileCoordinate.z, fileCoordinate.y);
        }

        public int3 ToFileAxes(int3 unityCoordinate)
        {
            return new int3(unityCoordinate.x, unityCoordinate.z, unityCoordinate.y);
        }

        private void AddVisibleFaces(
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
            float group = (float)ColorGroupOf(voxel.ColorIndex);
            float step = RampStepOf(voxel.ColorIndex);

            for (int direction = 0; direction < ChunkFaces.DIRECTION_COUNT; direction++)
            {
                default(ChunkFaces).BasisOf(direction, out int3 normal, out int3 right, out int3 up);
                bool isHidden = IsFilled(filled, cell + normal);

                if (isHidden == false)
                    AddFace(cell, normal, right, up, new FaceLook(color, group, step), voxelSize, pivot, lists);
            }
        }

        private void AddFace(
            int3 cell,
            int3 normal,
            int3 right,
            int3 up,
            FaceLook look,
            float voxelSize,
            float3 pivot,
            MeshLists lists
        )
        {
            float3 faceCenter = cell + _cellCenter + (float3)normal * HALF - pivot;
            int firstVertex = lists.Vertices.Count;

            for (int corner = 0; corner < ChunkFaces.CORNER_COUNT; corner++)
            {
                float rightStep = default(ChunkFaces).RightStepOf(corner) - HALF;
                float upStep = default(ChunkFaces).UpStepOf(corner) - HALF;
                float3 cornerOffset = (float3)right * rightStep + (float3)up * upStep;
                float3 position = (faceCenter + cornerOffset) * voxelSize;

                lists.Vertices.Add(position);
                lists.Normals.Add((float3)normal);
                lists.Colors.Add(look.Color);
                lists.ColorGroups.Add(new Vector2(look.ColorGroup, look.RampStep));
            }

            lists.AddQuad(firstVertex);
        }

        private HashSet<int> FilledCellsOf(VoxModel model)
        {
            HashSet<int> filled = new();

            foreach (VoxVoxel voxel in model.Voxels)
                filled.Add(KeyOf(new int3(voxel.X, voxel.Y, voxel.Z)));

            return filled;
        }

        private bool IsFilled(HashSet<int> filled, int3 unityCell)
        {
            int3 fileCell = ToFileAxes(unityCell);
            bool isOutsideFile = math.any(fileCell < 0) || math.any(fileCell > COORDINATE_LIMIT);

            return isOutsideFile == false && filled.Contains(KeyOf(fileCell));
        }

        private int KeyOf(int3 fileCell)
        {
            return (fileCell.x << X_SHIFT) | (fileCell.y << Y_SHIFT) | fileCell.z;
        }

        private readonly struct FaceLook
        {
            public readonly Color32 Color;
            public readonly float ColorGroup;
            public readonly float RampStep;

            public FaceLook(Color32 color, float colorGroup, float rampStep)
            {
                Color = color;
                ColorGroup = colorGroup;
                RampStep = rampStep;
            }
        }

        private sealed class MeshLists
        {
            public readonly List<Vector3> Vertices = new();
            public readonly List<Vector3> Normals = new();
            public readonly List<Color32> Colors = new();
            public readonly List<Vector2> ColorGroups = new();
            public readonly List<int> Triangles = new();

            public bool HasColorGroups;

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

                if (HasColorGroups)
                    mesh.SetUVs(COLOR_GROUP_CHANNEL, ColorGroups);

                mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateBounds();

                return mesh;
            }
        }
    }
}
