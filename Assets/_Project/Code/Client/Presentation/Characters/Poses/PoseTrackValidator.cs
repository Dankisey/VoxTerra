using System.Collections.Generic;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Находит в дорожке то, что слой не сможет сыграть однозначно.</summary>
    /// <remarks>Статика — проверка без состояния, общая для теста ассетов и инструментов редактора.</remarks>
    public static class PoseTrackValidator
    {
        public static void AddProblemsOf(PoseTrack track, List<string> problems)
        {
            if (track.PhaseCount == 0)
            {
                problems.Add($"{track.name}: no phases");

                return;
            }

            for (int index = 0; index < track.PhaseCount; index++)
            {
                if (track.TryGetPhase(index, out PoseTrackPhase phase) == false)
                {
                    problems.Add($"{track.name}: phase {index} is empty");

                    continue;
                }

                AddProblemsOf(phase, $"{track.name}: phase {index} '{phase.Name}'", problems);
            }
        }

        private static void AddProblemsOf(PoseTrackPhase phase, string where, List<string> problems)
        {
            HashSet<PosePart> parts = new HashSet<PosePart>();
            bool hasHandBySide = false;
            bool hasHandByRole = false;

            foreach (PosePartMotion motion in phase.Parts)
            {
                if (motion == null || motion.From == null || motion.To == null)
                {
                    problems.Add($"{where}: a part without keys");

                    continue;
                }

                if (parts.Add(motion.Part) == false)
                    problems.Add($"{where}: {motion.Part} is listed twice");

                if (IsSpaceAllowed(motion.Part, motion.Space) == false)
                    problems.Add($"{where}: {motion.Part} cannot be placed from {motion.Space}");

                if (motion.KeepsWalkerStance && IsFoot(motion.Part) == false)
                    problems.Add($"{where}: only a foot can keep the walker stance, not {motion.Part}");

                hasHandBySide |= motion.Part == PosePart.LeftHand || motion.Part == PosePart.RightHand;
                hasHandByRole |= motion.Part == PosePart.WeaponHand || motion.Part == PosePart.FreeHand;
            }

            if (hasHandBySide && hasHandByRole)
                problems.Add($"{where}: hands are named both by side and by role, one hand may get two keys");
        }

        private static bool IsSpaceAllowed(PosePart part, PoseSpace space)
        {
            switch (space)
            {
                case PoseSpace.Body:
                    return true;

                case PoseSpace.Ground:
                    return HasPoint(part);

                case PoseSpace.StanceFoot:
                    return IsFoot(part);

                case PoseSpace.Look:
                    return part == PosePart.Head;

                case PoseSpace.Aim:
                    return part != PosePart.Head;

                default:
                    return false;
            }
        }

        private static bool IsFoot(PosePart part)
        {
            return part == PosePart.LeftFoot || part == PosePart.RightFoot;
        }

        private static bool HasPoint(PosePart part)
        {
            return part != PosePart.Torso && part != PosePart.Head;
        }
    }
}
