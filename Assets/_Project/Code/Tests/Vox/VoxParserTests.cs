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
    }
}
