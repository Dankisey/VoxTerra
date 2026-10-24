using System;
using _Project.Code.Editor.Vox;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Vox
{

    [TestFixture]
    public sealed class VoxParserTests
    {

        private const int MAIN_CONTENT_SIZE_OFFSET = 12;
        private const int SIZE_CONTENT_SIZE_OFFSET = 24;
        private const int SIZE_CHILDREN_SIZE_OFFSET = 28;
        private const int VOXEL_COUNT_OFFSET = 56;

        private readonly int3 _size = new int3(4, 5, 6);
        private readonly VoxParser _voxParser;
        private readonly VoxTestFile _voxTestFile;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public VoxParserTests()
        {
            _voxParser = _testComposition.Get<VoxParser>();
            _voxTestFile = _testComposition.Get<VoxTestFile>();
        }

        [Test]
        public void Parse_ReadsSizeAndVoxels()
        {
            VoxVoxel[] voxels =
            {
                new VoxVoxel(0, 0, 0, 1),
                new VoxVoxel(3, 4, 5, 2)
            };

            byte[] bytes = _voxTestFile.Build(_size, voxels);

            Assert.IsTrue(_voxParser.TryParse(bytes, out VoxModel model, out string error), error);
            Assert.AreEqual(_size, model.Size);
            Assert.AreEqual(voxels.Length, model.Voxels.Length);
            Assert.AreEqual(3, model.Voxels[1].X);
            Assert.AreEqual(4, model.Voxels[1].Y);
            Assert.AreEqual(5, model.Voxels[1].Z);
            Assert.AreEqual(2, model.Voxels[1].ColorIndex);
            Assert.AreEqual(1, model.ModelCount);
        }

        [Test]
        public void Parse_TakesColorFromIndexShiftedByOne()
        {
            const byte COLOR_INDEX = 5;

            Color32 expected = new Color32(10, 20, 30, 255);
            VoxVoxel[] voxels = { new VoxVoxel(0, 0, 0, COLOR_INDEX) };
            byte[] bytes = _voxTestFile.Build(_size, voxels, _voxTestFile.PaletteWith(COLOR_INDEX, expected));

            Assert.IsTrue(_voxParser.TryParse(bytes, out VoxModel model, out string error), error);
            Assert.IsTrue(model.HasPalette);
            Assert.AreEqual(expected, model.Palette[COLOR_INDEX]);
        }

        [Test]
        public void Parse_WithoutPaletteChunk_FillsWhite()
        {
            VoxVoxel[] voxels = { new VoxVoxel(0, 0, 0, 7) };
            byte[] bytes = _voxTestFile.Build(_size, voxels);

            Assert.IsTrue(_voxParser.TryParse(bytes, out VoxModel model, out string error), error);
            Assert.IsFalse(model.HasPalette);
            Assert.AreEqual(new Color32(255, 255, 255, 255), model.Palette[7]);
        }

        [Test]
        public void Parse_ForeignBytes_Fails()
        {
            byte[] bytes = new byte[64];

            Assert.IsFalse(_voxParser.TryParse(bytes, out VoxModel model, out string error));
            Assert.IsNull(model);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Parse_TruncatedFile_Fails()
        {
            VoxVoxel[] voxels = { new VoxVoxel(0, 0, 0, 1) };
            byte[] bytes = _voxTestFile.Build(_size, voxels);
            byte[] truncated = new byte[bytes.Length - 4];

            Array.Copy(bytes, truncated, truncated.Length);

            Assert.IsFalse(_voxParser.TryParse(truncated, out VoxModel model, out string error));
            Assert.IsNull(model);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Parse_ChunkWithHugeContentSize_FailsWithoutException()
        {
            AssertRejected(SIZE_CONTENT_SIZE_OFFSET, int.MaxValue);
        }

        [Test]
        public void Parse_ChunkWithHugeChildrenSize_FailsWithoutException()
        {
            AssertRejected(SIZE_CHILDREN_SIZE_OFFSET, int.MaxValue);
        }

        [Test]
        public void Parse_VoxelCountThatOverflows_FailsWithoutException()
        {
            const int OVERFLOWING_COUNT = 0x40000001;

            AssertRejected(VOXEL_COUNT_OFFSET, OVERFLOWING_COUNT);
        }

        [Test]
        public void Parse_MainWithNegativeContentSize_FailsWithoutException()
        {
            const int NEGATIVE_SIZE = -20;

            AssertRejected(MAIN_CONTENT_SIZE_OFFSET, NEGATIVE_SIZE);
        }

        private void AssertRejected(int offset, int value)
        {
            VoxVoxel[] voxels = { new VoxVoxel(0, 0, 0, 1) };
            byte[] bytes = _testComposition.Get<VoxTestFile>().Build(_size, voxels);
            BitConverter.GetBytes(value).CopyTo(bytes, offset);

            bool isParsed = true;
            VoxModel model = null;
            string error = null;

            Assert.DoesNotThrow(() => isParsed = _testComposition.Get<VoxParser>().TryParse(bytes, out model, out error));
            Assert.IsFalse(isParsed);
            Assert.IsNull(model);
            Assert.IsNotEmpty(error);
        }
    }
}
