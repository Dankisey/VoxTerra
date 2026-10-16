using System.Collections.Generic;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Plays
{
    public enum PoseClimbCourseKind
    {
        Mantle = 0,
        OverhangUp = 1,
        OverhangDown = 2,
        Slip = 3
    }

    /// <summary>Воксели стенда лазания: один набор прямоугольников читают симуляция, контакты позы и отображение.</summary>
    public sealed class PoseClimbCourse : IWorld
    {
        public const int WALL_Z = 2;
        public const int LEDGE_HEIGHT = 3;

        private const int HALF_WIDTH = 4;
        private const int WALL_DEPTH = 12;
        private const int TALL_HEIGHT = 25;
        private const int LIP_HEIGHT = 4;
        private const int DEEP_LIP = 2;
        private const int SHALLOW_LIP = 1;

        private readonly List<BoundsInt> _boxes = new List<BoundsInt>();

        public PoseClimbCourse(PoseClimbCourseKind kind)
        {
            Kind = kind;
            int height = kind == PoseClimbCourseKind.Mantle ? LEDGE_HEIGHT : TALL_HEIGHT;
            _boxes.Add(new BoundsInt(-HALF_WIDTH, 0, WALL_Z, HALF_WIDTH * 2 + 1, height, WALL_DEPTH));

            if (kind != PoseClimbCourseKind.Mantle)
            {
                int depth = kind == PoseClimbCourseKind.Slip ? DEEP_LIP : SHALLOW_LIP;
                _boxes.Add(new BoundsInt(-HALF_WIDTH, LIP_HEIGHT, WALL_Z - depth, HALF_WIDTH * 2 + 1, 1, depth));
            }
        }

        public PoseClimbCourseKind Kind { get; }

        public IReadOnlyList<BoundsInt> Boxes => _boxes;

        public bool IsResident(int3 chunkCoordinate)
        {
            return true;
        }

        public BlockType GetBlock(int3 position)
        {
            return IsSolid(position) ? BlockType.Stone : BlockType.Air;
        }

        public bool IsSolid(int3 position)
        {
            if (position.y < 0)
                return true;

            Vector3Int point = new Vector3Int(position.x, position.y, position.z);

            foreach (BoundsInt box in _boxes)
            {
                if (box.Contains(point))
                    return true;
            }

            return false;
        }
    }
}
