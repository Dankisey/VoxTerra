using System.Collections.Generic;
using _Project.Code.Shared.World.Chunks;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.World
{
    /// <summary>
    /// Перечисление соседей чанка: их ровно 26, все разные и все на расстоянии одного шага.
    /// </summary>
    /// <remarks>
    /// Смещения считаются арифметикой из индекса, а не лежат таблицей, поэтому ошибка
    /// здесь молчалива: пропущенный сосед означает, что конвейер меширует чанк раньше
    /// времени, а найдётся это потом как лишняя тень на одном кваде.
    /// </remarks>
    [TestFixture]
    public sealed class ChunkNeighboursTests
    {
        [Test]
        public void Offsets_AreAllDistinct()
        {
            HashSet<int3> offsets = new HashSet<int3>();

            for (int index = 0; index < ChunkNeighbours.COUNT; index++)
                Assert.That(offsets.Add(ChunkNeighbours.OffsetOf(index)), Is.True, "Индекс " + index);

            Assert.That(offsets.Count, Is.EqualTo(ChunkNeighbours.COUNT));
        }

        [Test]
        public void Offsets_StayWithinOneStepAndSkipTheChunkItself()
        {
            for (int index = 0; index < ChunkNeighbours.COUNT; index++)
            {
                int3 offset = ChunkNeighbours.OffsetOf(index);

                Assert.That(math.all(math.abs(offset) <= 1), Is.True, "Индекс " + index);
                Assert.That(math.all(offset == int3.zero), Is.False, "Индекс " + index);
            }
        }

        [Test]
        public void Offsets_ContainAllSixFaceNeighbours()
        {
            HashSet<int3> offsets = new HashSet<int3>();

            for (int index = 0; index < ChunkNeighbours.COUNT; index++)
                offsets.Add(ChunkNeighbours.OffsetOf(index));

            Assert.That(offsets.Contains(new int3(1, 0, 0)), Is.True);
            Assert.That(offsets.Contains(new int3(-1, 0, 0)), Is.True);
            Assert.That(offsets.Contains(new int3(0, 1, 0)), Is.True);
            Assert.That(offsets.Contains(new int3(0, -1, 0)), Is.True);
            Assert.That(offsets.Contains(new int3(0, 0, 1)), Is.True);
            Assert.That(offsets.Contains(new int3(0, 0, -1)), Is.True);
        }
    }
}
