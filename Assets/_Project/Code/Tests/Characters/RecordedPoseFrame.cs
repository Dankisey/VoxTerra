using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    internal sealed class RecordedPoseFrame
    {
        public RecordedPoseFrame(int index, List<string> paths)
        {
            Index = index;
            Paths = paths;
        }

        public int Index { get; }
        public List<string> Paths { get; private set; }
        public List<Vector3> Positions { get; } = new List<Vector3>();
        public List<Quaternion> Rotations { get; } = new List<Quaternion>();

        public void Add(string path, Vector3 position, Quaternion rotation)
        {
            Paths.Add(path);
            Add(position, rotation);
        }

        public void Add(Vector3 position, Quaternion rotation)
        {
            Positions.Add(position);
            Rotations.Add(rotation);
        }

        public void SharePathsIfSame(RecordedPoseFrame previous)
        {
            if (HumanoidPoseComparison.HaveSamePaths(Paths, previous.Paths))
                Paths = previous.Paths;
        }
    }
}
