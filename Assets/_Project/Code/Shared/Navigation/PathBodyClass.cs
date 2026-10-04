using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Телосложение для кэша проходимости: ширина и высота тела в целых блоках.</summary>
    /// <remarks>
    /// Тело в клетке пути стоит ровно по сетке (<see cref="PathFootprint"/>), поэтому какие блоки задевает
    /// его коробка, зависит только от ширины и высоты в блоках, а не от точного радиуса. Виды с одним
    /// телосложением делят один кэш.
    ///
    /// Не <c>readonly struct</c>: массив таких структур с [ReadOnly] в задании Burst ломается — см. грабли
    /// determinism.md, «Burst и readonly struct».
    /// </remarks>
    public struct PathBodyClass : IEquatable<PathBodyClass>
    {
        public readonly byte Width;
        public readonly byte HeightBlocks;

        public PathBodyClass(int width, int heightBlocks)
        {
            Width = (byte)width;
            HeightBlocks = (byte)heightBlocks;
        }

        /// <remarks>Высота в блоках — сколько блоков задевает коробка тела над ступнями на целой высоте, как у <c>VoxelBox</c>.</remarks>
        public static PathBodyClass Of(PathAgent agent)
        {
            int heightBlocks = math.max(1, (int)math.ceil(agent.Height));

            return new PathBodyClass(agent.Width, heightBlocks);
        }

        /// <summary>Телосложения этих тел без повторов.</summary>
        public static List<PathBodyClass> DistinctOf(IEnumerable<PathAgent> agents)
        {
            List<PathBodyClass> classes = new List<PathBodyClass>();

            foreach (PathAgent agent in agents)
            {
                PathBodyClass bodyClass = Of(agent);

                if (classes.Contains(bodyClass) == false)
                    classes.Add(bodyClass);
            }

            return classes;
        }

        public bool Equals(PathBodyClass other)
        {
            return Width == other.Width && HeightBlocks == other.HeightBlocks;
        }

        public override int GetHashCode()
        {
            return Width * 256 + HeightBlocks;
        }
    }
}
