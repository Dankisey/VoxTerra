using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    internal static class HumanoidPoseComparison
    {
        public static string FirstDifferenceFrom(IReadOnlyList<RecordedPoseFrame> actual, IReadOnlyList<RecordedPoseFrame> expected)
        {
            if (actual.Count != expected.Count)
                return $"recorded {actual.Count} frames, reference has {expected.Count}";

            for (int frame = 0; frame < actual.Count; frame++)
            {
                string difference = FirstFrameDifferenceFrom(actual[frame], expected[frame]);

                if (difference != null)
                    return difference;
            }

            return null;
        }

        public static bool HaveSamePaths(List<string> paths, List<string> otherPaths)
        {
            if (paths.Count != otherPaths.Count)
                return false;

            for (int index = 0; index < paths.Count; index++)
            {
                if (paths[index] != otherPaths[index])
                    return false;
            }

            return true;
        }

        private static string FirstFrameDifferenceFrom(RecordedPoseFrame actual, RecordedPoseFrame expected)
        {
            if (actual.Index != expected.Index)
                return $"frame {actual.Index} recorded where reference has frame {expected.Index}";

            if (HaveSamePaths(actual.Paths, expected.Paths) == false)
                return $"frame {actual.Index}: rig objects differ; {actual.Paths.Count} versus {expected.Paths.Count} in reference";

            for (int index = 0; index < actual.Positions.Count; index++)
            {
                float shift = Vector3.Distance(actual.Positions[index], expected.Positions[index]);
                double turn = AngleDegrees(actual.Rotations[index], expected.Rotations[index]);
                bool isSame = shift <= HumanoidPoseRecording.POSITION_TOLERANCE && turn <= HumanoidPoseRecording.ROTATION_TOLERANCE_DEGREES;

                if (isSame == false)
                    return $"frame {actual.Index}, {actual.Paths[index]}: shift {shift:F6} m, turn {turn:F4}°";
            }

            return null;
        }

        // Quaternion.Angle rounds away differences smaller than this test tolerance.
        private static double AngleDegrees(Quaternion actual, Quaternion expected)
        {
            Quaternion difference = Quaternion.Inverse(expected) * actual;
            double vectorLength = Math.Sqrt(
                (double)difference.x * difference.x
                + (double)difference.y * difference.y
                + (double)difference.z * difference.z
            );
            double halfAngle = Math.Atan2(vectorLength, Math.Abs((double)difference.w));

            return 2.0 * halfAngle * (180.0 / Math.PI);
        }
    }
}
