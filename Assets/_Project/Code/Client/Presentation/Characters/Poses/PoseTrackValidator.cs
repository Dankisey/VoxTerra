using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class PoseTrackValidator
    {
        private readonly PosePartGeometryFactory _posePartGeometryFactory;

        public PoseTrackValidator(PosePartGeometryFactory posePartGeometryFactoryDependency)
        {
            _posePartGeometryFactory = posePartGeometryFactoryDependency;
        }

        public void AddProblemsOf(PoseTrack track, List<string> problems)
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

        public void AddBlendProblemsOf(PoseTrack track, int firstIndex, int secondIndex, List<string> problems)
        {
            if (track.TryGetPhase(firstIndex, out PoseTrackPhase first) == false || track.TryGetPhase(secondIndex, out PoseTrackPhase second) == false)
            {
                problems.Add(track.name + ": missing blend phase");

                return;
            }

            foreach (PosePartMotion from in first.Parts)
            {
                if (from == null)
                    continue;

                foreach (PosePartMotion to in second.Parts)
                {
                    if (to == null || to.Part != from.Part)
                        continue;

                    bool compatible = _posePartGeometryFactory.Of(from).CanBlendWith(_posePartGeometryFactory.Of(to))
                        && from.Space == to.Space && from.HasReachLimit == to.HasReachLimit && from.KeepsWalkerStance == to.KeepsWalkerStance;

                    if (compatible == false)
                        problems.Add(track.name + ": " + from.Part + " has incompatible blend spaces or reach rules");
                }
            }
        }

        private void AddProblemsOf(PoseTrackPhase phase, string where, List<string> problems)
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

                AddCycleProblems(motion, where, problems);
                AddProgressProblems(motion.PointProgress, where + ": point of " + motion.Part, problems);
                AddProgressProblems(motion.AngleProgress, where + ": angles of " + motion.Part, problems);

                hasHandBySide |= motion.Part == PosePart.LeftHand || motion.Part == PosePart.RightHand;
                hasHandByRole |= motion.Part == PosePart.WeaponHand || motion.Part == PosePart.FreeHand;
            }

            if (hasHandBySide && hasHandByRole)
                problems.Add($"{where}: hands are named both by side and by role, one hand may get two keys");
        }

        private void AddCycleProblems(PosePartMotion motion, string where, List<string> problems)
        {
            foreach (PosePointCycle cycle in motion.PointCycles)
            {
                bool valid = cycle != null && IsClockValid(cycle.Clock, cycle.Wave, cycle.Frequency, cycle.Offset, cycle.PulseShare, cycle.FirstHalfShare)
                    && Enum.IsDefined(typeof(PoseCycleWeight), cycle.Weight)
                    && math.all(math.isfinite((float3)cycle.PositiveAmplitude)) && math.all(math.isfinite((float3)cycle.NegativeAmplitude));

                if (valid == false)
                    problems.Add(where + ": invalid point cycle of " + motion.Part);
            }

            foreach (PoseAngleCycle cycle in motion.AngleCycles)
            {
                bool valid = cycle != null && IsClockValid(cycle.Clock, cycle.Wave, cycle.Frequency, cycle.Offset, cycle.PulseShare, cycle.FirstHalfShare)
                    && Enum.IsDefined(typeof(PoseAngleChannel), cycle.Channel)
                    && math.isfinite(cycle.PositiveAmplitude) && math.isfinite(cycle.NegativeAmplitude);

                if (valid == false)
                    problems.Add(where + ": invalid angle cycle of " + motion.Part);
            }

            bool geometryValid = Enum.IsDefined(typeof(PoseAnchor), motion.Anchor)
                && Enum.IsDefined(typeof(PosePointFrame), motion.PointFrame)
                && Enum.IsDefined(typeof(PosePointFrame), motion.RotationFrame)
                && Enum.IsDefined(typeof(PosePointScale), motion.PointScale)
                && Enum.IsDefined(typeof(PoseReachMode), motion.ReachMode)
                && Enum.IsDefined(typeof(PosePointPivot), motion.Pivot)
                && Enum.IsDefined(typeof(PoseAnchor), motion.ToAnchor)
                && Enum.IsDefined(typeof(PosePointFallback), motion.FromFallback)
                && Enum.IsDefined(typeof(PoseHeadMode), motion.HeadMode)
                && math.isfinite(motion.LeanInputShare) && math.all(math.isfinite((float3)motion.AxisY))
                && math.isfinite(motion.GravityY) && math.isfinite(motion.ReachDistance) && motion.ReachDistance >= 0f
                && math.isfinite(motion.AnkleBack) && motion.AnkleBack >= 0f;

            if (geometryValid == false)
                problems.Add(where + ": invalid placement of " + motion.Part);

            if (motion.PointScale == PosePointScale.Leg && math.lengthsq((float3)motion.AxisY) == 0f && motion.GravityY == 0f)
                problems.Add(where + ": " + motion.Part + " has no leg point frame axis");
        }

        private void AddProgressProblems(PoseProgress progress, string where, List<string> problems)
        {
            if (progress == null)
                return;

            bool valid = Enum.IsDefined(typeof(PoseProgressSource), progress.Source)
                && Enum.IsDefined(typeof(PoseProgressCurve), progress.Curve)
                && math.isfinite(progress.Start) && math.isfinite(progress.End) && progress.End > progress.Start;

            if (valid == false)
                problems.Add(where + " has an invalid progress source or range");
        }

        private bool IsClockValid(PoseCycleClock clock, PoseCycleWave wave, float frequency, float offset, float pulseShare, float firstHalfShare)
        {
            bool isPulseValid = wave != PoseCycleWave.Pulse
                || (math.isfinite(pulseShare) && pulseShare >= PoseTrackSampler.MIN_PULSE_SHARE && pulseShare <= 1f);
            bool isHalfShareValid = wave == PoseCycleWave.Pulse
                || (firstHalfShare >= PoseTrackSampler.MIN_FIRST_HALF_SHARE && firstHalfShare <= PoseTrackSampler.MAX_FIRST_HALF_SHARE);

            return Enum.IsDefined(typeof(PoseCycleClock), clock) && Enum.IsDefined(typeof(PoseCycleWave), wave)
                && math.isfinite(frequency) && frequency >= 0f && math.isfinite(offset) && isPulseValid && isHalfShareValid;
        }

        private bool IsSpaceAllowed(PosePart part, PoseSpace space)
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

        private bool IsFoot(PosePart part)
        {
            return part == PosePart.LeftFoot || part == PosePart.RightFoot;
        }

        private bool HasPoint(PosePart part)
        {
            return part != PosePart.Torso && part != PosePart.Head;
        }
    }
}
