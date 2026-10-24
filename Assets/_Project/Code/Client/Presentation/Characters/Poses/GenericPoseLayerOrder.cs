using System;
using System.Collections.Generic;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class GenericPoseLayerOrder
    {
        public bool IsComplete(IReadOnlyList<PoseLayerKind> order, IReadOnlyList<PoseLayerKind> required)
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

        private bool AppearsOnce(PoseLayerKind kind, IReadOnlyList<PoseLayerKind> kinds)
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
