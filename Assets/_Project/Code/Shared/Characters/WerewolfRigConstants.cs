namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Числа головы волколака, заданные в <c>Tools/Blender/build_werewolf_rig.py</c>.
    /// </summary>
    /// <remarks>
    /// Ноги у волколака те же, что у четвероногого, и сверяются с <see cref="QuadrupedRigConstants"/>.
    /// Здесь только голова и челюсть: константы нужны тесту <c>WerewolfAssetTests</c>, который
    /// сверяет их с настоящим FBX, — части висят ровно в начале своих костей, и разъехавшийся
    /// шарнир челюсти увёл бы пасть с морды.
    /// </remarks>
    public static class WerewolfRigConstants
    {
        /// <summary>Затылок — начало кости головы, вперёд от корня, метры. 13 арт-вокселей.</summary>
        public const float HEAD_JOINT_FORWARD = 0.8125f;

        /// <summary>Высота затылка над ступнями. 15 арт-вокселей.</summary>
        public const float HEAD_JOINT_HEIGHT = 0.9375f;

        /// <summary>Шарнир нижней челюсти вперёд от корня. 14 арт-вокселей.</summary>
        public const float JAW_HINGE_FORWARD = 0.875f;

        /// <summary>Высота шарнира челюсти — ровно низ верхней части морды. 13 арт-вокселей.</summary>
        public const float JAW_HINGE_HEIGHT = 0.8125f;
    }
}
