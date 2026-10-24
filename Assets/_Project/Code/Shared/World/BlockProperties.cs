using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.World
{

    public sealed class BlockProperties
    {

        public const int TYPE_COUNT = 7;

        private readonly bool[] _isSolid =
        {
            false,
            true,
            true,
            true,
            true,
            false,
            false
        };
        private readonly bool[] _isOpaque =
        {
            false,
            true,
            true,
            true,
            true,
            false,
            false
        };
        private readonly Color32[] _colors =
        {
            new Color32(0, 0, 0, 0),
            new Color32(120, 120, 120, 0),
            new Color32(110, 80, 50, 0),
            new Color32(90, 150, 60, 0),
            new Color32(200, 190, 140, 0),
            new Color32(60, 110, 200, 0),
            new Color32(0, 0, 0, 0)
        };
        public BlockProperties()
        {
            IsSolid = Array.AsReadOnly(_isSolid);
            IsOpaque = Array.AsReadOnly(_isOpaque);
            Colors = Array.AsReadOnly(_colors);
        }

        public IReadOnlyList<bool> IsSolid { get; }
        public IReadOnlyList<bool> IsOpaque { get; }
        public IReadOnlyList<Color32> Colors { get; }
}
}
