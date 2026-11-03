using System.Collections.Generic;
using _Project.Code.Editor.Vox;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Vox
{
    [TestFixture]
    public sealed class VoxMeshBuilderTests
    {
        private const float VOXEL_SIZE = 1f;
        private const int VERTICES_PER_FACE = 4;
        private const int INDICES_PER_FACE = 6;
        private const int FACES_PER_VOXEL = 6;
        private const float TOLERANCE = 0.0001f;

        private readonly int3 _size = new int3(2, 2, 2);
        private readonly Vector3 _zeroPivot = Vector3.zero;

        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly VoxMeshBuilder _voxMeshBuilder;
        private readonly VoxParser _voxParser;
        private readonly VoxSizeCalculator _voxSizeCalculator;
        private readonly VoxTestFile _voxTestFile;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public VoxMeshBuilderTests()
        {
            _voxMeshBuilder = _testComposition.Get<VoxMeshBuilder>();
            _voxParser = _testComposition.Get<VoxParser>();
            _voxSizeCalculator = _testComposition.Get<VoxSizeCalculator>();
            _voxTestFile = _testComposition.Get<VoxTestFile>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Mesh mesh in _meshes)
                Object.DestroyImmediate(mesh);

            _meshes.Clear();
        }

        [Test]
        public void Build_SingleVoxel_EmitsSixFaces()
        {
            Mesh mesh = Build(_zeroPivot, new VoxVoxel(0, 0, 0, 1));

            Assert.AreEqual(FACES_PER_VOXEL * VERTICES_PER_FACE, mesh.vertexCount);
            Assert.AreEqual(FACES_PER_VOXEL * INDICES_PER_FACE, mesh.triangles.Length);
        }

        [Test]
        public void Build_AdjacentVoxels_DropsSharedFaces()
        {
            const int SHARED_FACES = 2;

            Mesh mesh = Build(_zeroPivot, new VoxVoxel(0, 0, 0, 1), new VoxVoxel(0, 0, 1, 1));

            int expectedFaces = FACES_PER_VOXEL * 2 - SHARED_FACES;

            Assert.AreEqual(expectedFaces * VERTICES_PER_FACE, mesh.vertexCount);
        }

        [Test]
        public void Build_MapsFileUpAxisToUnityUp()
        {
            Mesh mesh = Build(_zeroPivot, new VoxVoxel(0, 0, 1, 1));

            Assert.AreEqual(1f, mesh.bounds.min.y, TOLERANCE);
            Assert.AreEqual(0f, mesh.bounds.min.z, TOLERANCE);
        }

        [Test]
        public void Build_MapsFileDepthAxisToUnityForward()
        {
            Mesh mesh = Build(_zeroPivot, new VoxVoxel(0, 1, 0, 1));

            Assert.AreEqual(1f, mesh.bounds.min.z, TOLERANCE);
            Assert.AreEqual(0f, mesh.bounds.min.y, TOLERANCE);
        }

        [Test]
        public void Build_BottomCenterPivot_PutsModelOnZeroAndCentersIt()
        {
            VoxVoxel[] voxels = FilledCube();
            byte[] bytes = _voxTestFile.Build(_size, voxels);

            Assert.IsTrue(_voxParser.TryParse(bytes, out VoxModel model, out string error), error);

            Vector3 pivot = _voxMeshBuilder.PivotOf(model, VoxPivot.BottomCenter, Vector3.zero);
            Mesh mesh = Track(_voxMeshBuilder.Build(model, VOXEL_SIZE, pivot, "cube", false));

            Assert.AreEqual(0f, mesh.bounds.min.y, TOLERANCE);
            Assert.AreEqual(0f, mesh.bounds.center.x, TOLERANCE);
            Assert.AreEqual(0f, mesh.bounds.center.z, TOLERANCE);
        }

        [Test]
        public void Build_ScalesByVoxelSize()
        {
            const float ART_VOXEL_SIZE = 0.0625f;

            byte[] bytes = _voxTestFile.Build(_size, new[] { new VoxVoxel(0, 0, 0, 1) });

            Assert.IsTrue(_voxParser.TryParse(bytes, out VoxModel model, out string error), error);

            Mesh mesh = Track(_voxMeshBuilder.Build(model, ART_VOXEL_SIZE, Vector3.zero, "voxel", false));

            Assert.AreEqual(ART_VOXEL_SIZE, mesh.bounds.size.x, TOLERANCE);
            Assert.AreEqual(ART_VOXEL_SIZE, mesh.bounds.size.y, TOLERANCE);
            Assert.AreEqual(ART_VOXEL_SIZE, mesh.bounds.size.z, TOLERANCE);
        }

        [Test]
        public void VoxelSizeOf_DividesArtVoxelByDetail()
        {
            Assert.AreEqual(CharacterCatalogLimits.ART_VOXEL_SIZE, _voxSizeCalculator.VoxelSizeOf(VoxDetail.Base), TOLERANCE);
            Assert.AreEqual(CharacterCatalogLimits.ART_VOXEL_SIZE / 2f, _voxSizeCalculator.VoxelSizeOf(VoxDetail.Double), TOLERANCE);
            Assert.AreEqual(CharacterCatalogLimits.ART_VOXEL_SIZE / 3f, _voxSizeCalculator.VoxelSizeOf(VoxDetail.Triple), TOLERANCE);
            Assert.AreEqual(CharacterCatalogLimits.ART_VOXEL_SIZE / 4f, _voxSizeCalculator.VoxelSizeOf(VoxDetail.Quadruple), TOLERANCE);
            Assert.AreEqual(CharacterCatalogLimits.ART_VOXEL_SIZE / 5f, _voxSizeCalculator.VoxelSizeOf(VoxDetail.Quintuple), TOLERANCE);
        }

        [Test]
        public void Build_DoubleDetail_KeepsPhysicalSizeAndPlacement()
        {
            Mesh single = BuildCube(new int3(2, 2, 2), VoxDetail.Base);
            Mesh doubled = BuildCube(new int3(4, 4, 4), VoxDetail.Double);

            Assert.AreEqual(single.bounds.size.x, doubled.bounds.size.x, TOLERANCE);
            Assert.AreEqual(single.bounds.size.y, doubled.bounds.size.y, TOLERANCE);
            Assert.AreEqual(single.bounds.size.z, doubled.bounds.size.z, TOLERANCE);
            Assert.AreEqual(single.bounds.center.x, doubled.bounds.center.x, TOLERANCE);
            Assert.AreEqual(single.bounds.center.y, doubled.bounds.center.y, TOLERANCE);
            Assert.AreEqual(single.bounds.center.z, doubled.bounds.center.z, TOLERANCE);
        }

        [Test]
        public void Build_OddDetail_KeepsPhysicalSize()
        {
            Mesh single = BuildCube(new int3(1, 1, 1), VoxDetail.Base);
            Mesh tripled = BuildCube(new int3(3, 3, 3), VoxDetail.Triple);
            Mesh quintupled = BuildCube(new int3(5, 5, 5), VoxDetail.Quintuple);

            Assert.AreEqual(single.bounds.size.x, tripled.bounds.size.x, TOLERANCE);
            Assert.AreEqual(single.bounds.size.y, tripled.bounds.size.y, TOLERANCE);
            Assert.AreEqual(single.bounds.size.z, tripled.bounds.size.z, TOLERANCE);
            Assert.AreEqual(single.bounds.size.x, quintupled.bounds.size.x, TOLERANCE);
            Assert.AreEqual(single.bounds.center.y, quintupled.bounds.center.y, TOLERANCE);
        }

        [Test]
        public void Build_PaintsVerticesWithVoxelColor()
        {
            const byte COLOR_INDEX = 3;

            Color32 expected = new Color32(200, 100, 50, 255);
            byte[] bytes = _voxTestFile.Build(_size, new[] { new VoxVoxel(0, 0, 0, COLOR_INDEX) }, _voxTestFile.PaletteWith(COLOR_INDEX, expected));

            Assert.IsTrue(_voxParser.TryParse(bytes, out VoxModel model, out string error), error);

            Mesh mesh = Track(_voxMeshBuilder.Build(model, VOXEL_SIZE, Vector3.zero, "colored", false));

            foreach (Color32 color in mesh.colors32)
                Assert.AreEqual(expected, color);
        }

        [TestCase(161, CharacterColorGroup.SkinLight)]
        [TestCase(193, CharacterColorGroup.SkinDark)]
        [TestCase(225, CharacterColorGroup.SkinHorn)]
        [TestCase(255, CharacterColorGroup.SkinHorn)]
        public void Build_DerivedSkinPaletteRows_ReachTheShader(byte colorIndex, CharacterColorGroup expectedGroup)
        {
            const int COLOR_GROUP_CHANNEL = 1;

            Color32 expectedColor = new Color32(255, 255, 255, 255);
            byte[] bytes = _voxTestFile.Build(_size, new[] { new VoxVoxel(0, 0, 0, colorIndex) }, _voxTestFile.PaletteWith(colorIndex, expectedColor));

            Assert.IsTrue(_voxParser.TryParse(bytes, out VoxModel model, out string error), error);

            Mesh mesh = Track(_voxMeshBuilder.Build(model, VOXEL_SIZE, Vector3.zero, "derived skin", true));
            List<Vector2> groups = new List<Vector2>();
            mesh.GetUVs(COLOR_GROUP_CHANNEL, groups);

            Assert.AreEqual(mesh.vertexCount, groups.Count);

            foreach (Vector2 group in groups)
                Assert.AreEqual((float)expectedGroup, group.x);

            foreach (Color32 color in mesh.colors32)
                Assert.AreEqual(expectedColor, color);
        }

        [TestCase(33, CharacterColorGroup.Skin, 0)]
        [TestCase(40, CharacterColorGroup.Skin, 0)]
        [TestCase(41, CharacterColorGroup.Skin, 1)]
        [TestCase(57, CharacterColorGroup.Skin, 3)]
        [TestCase(81, CharacterColorGroup.Hair, 2)]
        [TestCase(137, CharacterColorGroup.Clothing, 1)]
        [TestCase(153, CharacterColorGroup.Clothing, 3)]
        [TestCase(9, CharacterColorGroup.None, 0)]
        public void Build_PlaceInGroupRow_PicksTheRampStep(byte colorIndex, CharacterColorGroup expectedGroup, int expectedStep)
        {
            const int COLOR_GROUP_CHANNEL = 1;

            byte[] bytes = _voxTestFile.Build(_size, new[] { new VoxVoxel(0, 0, 0, colorIndex) }, _voxTestFile.PaletteWith(colorIndex, new Color32(255, 255, 255, 255)));

            Assert.IsTrue(_voxParser.TryParse(bytes, out VoxModel model, out string error), error);

            Mesh mesh = Track(_voxMeshBuilder.Build(model, VOXEL_SIZE, Vector3.zero, "ramp step", true));
            List<Vector2> groups = new List<Vector2>();
            mesh.GetUVs(COLOR_GROUP_CHANNEL, groups);

            foreach (Vector2 group in groups)
            {
                Assert.AreEqual((float)expectedGroup, group.x);
                Assert.AreEqual(expectedStep, group.y);
            }
        }

        [Test]
        public void Build_SingleVoxel_EmitsEveryFaceNormalOnce()
        {
            Mesh mesh = Build(_zeroPivot, new VoxVoxel(0, 0, 0, 1));

            HashSet<Vector3> normals = new HashSet<Vector3>(mesh.normals);

            Assert.AreEqual(FACES_PER_VOXEL, normals.Count);
        }

        private Mesh Build(Vector3 pivot, params VoxVoxel[] voxels)
        {
            byte[] bytes = _voxTestFile.Build(_size, voxels);

            Assert.IsTrue(_voxParser.TryParse(bytes, out VoxModel model, out string error), error);

            return Track(_voxMeshBuilder.Build(model, VOXEL_SIZE, pivot, "part", false));
        }

        private Mesh Track(Mesh mesh)
        {
            _meshes.Add(mesh);

            return mesh;
        }

        private Mesh BuildCube(int3 size, VoxDetail detail)
        {
            byte[] bytes = _voxTestFile.Build(size, FilledCube(size));

            Assert.IsTrue(_voxParser.TryParse(bytes, out VoxModel model, out string error), error);

            Vector3 pivot = _voxMeshBuilder.PivotOf(model, VoxPivot.BottomCenter, Vector3.zero);

            return Track(_voxMeshBuilder.Build(model, _voxSizeCalculator.VoxelSizeOf(detail), pivot, "cube", false));
        }

        private VoxVoxel[] FilledCube()
        {
            return FilledCube(_size);
        }

        private VoxVoxel[] FilledCube(int3 size)
        {
            List<VoxVoxel> voxels = new List<VoxVoxel>();

            for (byte x = 0; x < size.x; x++)
            {
                for (byte y = 0; y < size.y; y++)
                {
                    for (byte z = 0; z < size.z; z++)
                        voxels.Add(new VoxVoxel(x, y, z, 1));
                }
            }

            return voxels.ToArray();
        }
    }
}
