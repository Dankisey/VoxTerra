using System;
using System.Collections.Generic;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Проверяет, что порядок содержит только нужные владельцу слои и каждый перечислен один раз.</summary>
    /// <remarks>Чистая проверка данных, общая для авторинга разных видов.</remarks>
    public static class GenericPoseLayerOrder
    {
        public static bool IsComplete(IReadOnlyList<PoseLayerKind> order, IReadOnlyList<PoseLayerKind> required)
        {
            bool hasMatchingCounts = order != null && required != null && order.Count == required.Count;

            if (hasMatchingCounts == false)
                return false;

            for (int index = 0; index < required.Count; index++)
            {
                PoseLayerKind kind = required[index];
                bool isKnown = Enum.IsDefined(typeof(PoseLayerKind), kind);

                if (isKnown == false || AppearsOnce(kind, required) == false || AppearsOnce(kind, order) == false)
                    return false;
            }

            return true;
        }

        private static bool AppearsOnce(PoseLayerKind kind, IReadOnlyList<PoseLayerKind> kinds)
        {
            int count = 0;

            for (int index = 0; index < kinds.Count; index++)
            {
                if (kinds[index] == kind)
                    count++;
            }

            return count == 1;
        }
    }
}
