using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Gameplay.Features.Movement;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    /// <summary>Часы перехода по показанному положению тела, а не по линейной доле игрового тика.</summary>
    /// <remarks>Чистая выборка геометрии и долей; общая для владельца позы и её предпросмотра.</remarks>
    internal static class ClimbPoseProgress
    {
        private const float FULL_SHARE = 1f;

        public static PoseCycleTime Of(in ClimbPoseFrame frame)
        {
            if (frame.Climb.Mode == ClimbMode.Mantling)
                return new PoseCycleTime(RiseOf(frame), ForwardOf(frame));

            bool isGoingUp = frame.Climb.TransitionTo.y >= frame.Climb.TransitionFrom.y;
            float past = isGoingUp ? frame.ShownProgress : FULL_SHARE - frame.ShownProgress;
            float secondary = frame.Climb.Mode == ClimbMode.PassingOverhang ? past : 0f;

            return new PoseCycleTime(frame.ShownProgress, secondary);
        }

        private static float RiseOf(in ClimbPoseFrame frame)
        {
            return Mathf.InverseLerp(frame.Climb.TransitionFrom.y, frame.Climb.TransitionTo.y, frame.Root.y);
        }

        private static float ForwardOf(in ClimbPoseFrame frame)
        {
            Vector3 from = frame.Climb.TransitionFrom;
            Vector3 to = frame.Climb.TransitionTo;
            Vector2 flatFrom = new Vector2(from.x, from.z);
            Vector2 flatTo = new Vector2(to.x, to.z);
            Vector2 flatRoot = new Vector2(frame.Root.x, frame.Root.z);

            return Mathf.InverseLerp(0f, Vector2.Distance(flatFrom, flatTo), Vector2.Distance(flatFrom, flatRoot));
        }
    }
}
