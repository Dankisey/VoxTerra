using UnityEngine;

namespace _Project.Code.Shared.World
{

    public static class BlockProperties
    {

        public const int TYPE_COUNT = 7;

        public static readonly bool[] IsSolid =
        {
            false,
            true,
            true,
            true,
            true,
            false,
            false
        };

        public static readonly bool[] IsOpaque =
        {
            false,
            true,
            true,
            true,
            true,
            false,
            false
        };

        public static readonly Color32[] Colors =
        {
            new Color32(0, 0, 0, 0),
            new Color32(120, 120, 120, 0),
            new Color32(110, 80, 50, 0),
            new Color32(90, 150, 60, 0),
            new Color32(200, 190, 140, 0),
            new Color32(60, 110, 200, 0),
            new Color32(0, 0, 0, 0)
        };
    }
}
