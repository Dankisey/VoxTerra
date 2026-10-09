using System;
using _Project.Code.Editor.Vox;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Vox
{
    /// <summary>
    /// Разбор файла <c>.vox</c>: габариты, воксели, палитра и отказ на чужих байтах.
    /// </summary>
    /// <remarks>
    /// Главное здесь — смещение индекса цвета на единицу. Ошибка в нём не роняет ничего:
    /// модель импортируется, просто вся красится соседними цветами палитры, и объяснение
    /// «художник выбрал не тот цвет» звучит правдоподобно ровно до тех пор, пока кто-нибудь
    /// не сравнит с MagicaVoxel вручную.
    /// </remarks>
    [TestFixture]
    public sealed class VoxParserTests
    {
        // Места целых в файле VoxTestFile.Build: заголовок 8 байт, MAIN 12, затем SIZE (12 + 12) и XYZI.
        private const int MAIN_CONTENT_SIZE_OFFSET = 12;
        private const int SIZE_CONTENT_SIZE_OFFSET = 24;
        private const int SIZE_CHILDREN_SIZE_OFFSET = 28;
        private const int VOXEL_COUNT_OFFSET = 56;

        private static readonly int3 Size = new int3(4, 5, 6);

        [Test]
        public void Parse_ReadsSizeAndVoxels()
        {
            VoxVoxel[] voxels =
            {
                new VoxVoxel(0, 0, 0, 1),
                new VoxVoxel(3, 4, 5, 2)
            };

            byte[] bytes = VoxTestFile.Build(Size, voxels);

            Assert.IsTrue(VoxParser.TryParse(bytes, out VoxModel model, out string error), error);
            Assert.AreEqual(Size, model.Size);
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
            byte[] bytes = VoxTestFile.Build(Size, voxels, VoxTestFile.PaletteWith(COLOR_INDEX, expected));

            Assert.IsTrue(VoxParser.TryParse(bytes, out VoxModel model, out string error), error);
            Assert.IsTrue(model.HasPalette);
            Assert.AreEqual(expected, model.Palette[COLOR_INDEX]);
        }

        [Test]
        public void Parse_WithoutPaletteChunk_FillsWhite()
        {
            VoxVoxel[] voxels = { new VoxVoxel(0, 0, 0, 7) };
            byte[] bytes = VoxTestFile.Build(Size, voxels);

            Assert.IsTrue(VoxParser.TryParse(bytes, out VoxModel model, out string error), error);
            Assert.IsFalse(model.HasPalette);
            Assert.AreEqual(new Color32(255, 255, 255, 255), model.Palette[7]);
        }

        [Test]
        public void Parse_ForeignBytes_Fails()
        {
            byte[] bytes = new byte[64];

            Assert.IsFalse(VoxParser.TryParse(bytes, out VoxModel model, out string error));
            Assert.IsNull(model);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Parse_TruncatedFile_Fails()
        {
            VoxVoxel[] voxels = { new VoxVoxel(0, 0, 0, 1) };
            byte[] bytes = VoxTestFile.Build(Size, voxels);
            byte[] truncated = new byte[bytes.Length - 4];

            Array.Copy(bytes, truncated, truncated.Length);

            Assert.IsFalse(VoxParser.TryParse(truncated, out VoxModel model, out string error));
            Assert.IsNull(model);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Parse_ChunkWithHugeContentSize_FailsWithoutException()
        {
            AssertRejected(SIZE_CONTENT_SIZE_OFFSET, int.MaxValue);
        }

        /// <remarks>Длина детей чанка тоже обязана помещаться в файл, иначе следующий чанк читается за его концом.</remarks>
        [Test]
        public void Parse_ChunkWithHugeChildrenSize_FailsWithoutException()
        {
            AssertRejected(SIZE_CHILDREN_SIZE_OFFSET, int.MaxValue);
        }

        /// <remarks>Счётчик × 4 байта переполнялся до маленького числа, проверка длины проходила, и парсер выделял миллиард вокселей.</remarks>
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

        /// <summary>Портит одно целое в правильном файле и требует отказа с причиной, а не исключения.</summary>
        private static void AssertRejected(int offset, int value)
        {
            VoxVoxel[] voxels = { new VoxVoxel(0, 0, 0, 1) };
            byte[] bytes = VoxTestFile.Build(Size, voxels);
            BitConverter.GetBytes(value).CopyTo(bytes, offset);

            bool isParsed = true;
            VoxModel model = null;
            string error = null;

            Assert.DoesNotThrow(() => isParsed = VoxParser.TryParse(bytes, out model, out error));
            Assert.IsFalse(isParsed);
            Assert.IsNull(model);
            Assert.IsNotEmpty(error);
        }
    }
}
