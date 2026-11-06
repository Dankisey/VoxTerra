using _Project.Code.Shared.EntitasCore;
using System;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal sealed class FootPlacementMemory
    {
        private const int LEFT = 0;

        private const int LEGS_PER_PAIR = 2;

        private const int NO_LEG = -1;

        private readonly float[] _bipedPhases = { 0f, 0.5f };

        public readonly GaitSet Gaits;
        public readonly LegPairState[] Pairs;
        public readonly CreatureBone[] FootBones;
        public readonly SteadyTurnTracker SteadyTurn;
        public float3 PreviousRoot;
        public float PreviousBodyYaw;
        public float GaitPhase;
        public float StepPhaseProgress;
        public float3 BodyVelocity;
        public float HeadingCatchUpTurn;
        public bool HasOwnHeading;
        public float WalkingShare;
        public quaternion Rotation = quaternion.identity;
        public int NextLeg;
        public int LastLeg = NO_LEG;
        public float LastLiftPhase;
        public int GaitIndex;

        public float RunShare;
        public int TimingPair;
        public bool IsInitialized;
        public bool HasStepSequence;
        public bool IsStoppingRecovery;
        public bool IsStartingUp;
        public int StartupLifts;
        public float StartupPhase;
        public bool WasAirborne;
        public float SecondsSinceTakeoff;
        public float StoppingSwingSeconds;
        public int LeadingLedgeLeg = NO_LEG;
        public float3 StepUpDirection;
        public bool HasTrailingLegStartedOnLedge;
        private readonly FootLegIndices _footLegIndices;
        private readonly FootMotionMath _footMotionMath;

        public FootPlacementMemory(GaitSet gaits, int pairCount, CreatureBone[] footBones,
            FootLegIndices footLegIndicesDependency,
            FootMotionMath footMotionMathDependency
        )
        {
            _footLegIndices = footLegIndicesDependency;
            _footMotionMath = footMotionMathDependency;
            SteadyTurn = new SteadyTurnTracker(footMotionMathDependency: _footMotionMath);
            Gaits = gaits;
            Pairs = new LegPairState[pairCount];
            FootBones = new CreatureBone[LegCount];

            if (footBones == null)
            {
                FootBones[0] = CreatureBone.LeftFoot;
                FootBones[1] = CreatureBone.RightFoot;
            }
            else
            {
                if (footBones.Length != LegCount)
                    throw new ArgumentException("Foot bones must match the walker's legs.", nameof(footBones));

                Array.Copy(footBones, FootBones, LegCount);
            }
        }

        public int PairCount => Pairs.Length;
        public int LegCount => PairCount * LEGS_PER_PAIR;

        public int LegOf(CreatureBone bone)
        {
            if (bone == CreatureBone.None)
                return NO_LEG;

            for (int leg = 0; leg < FootBones.Length; leg++)
            {
                if (FootBones[leg] == bone)
                    return leg;
            }

            return NO_LEG;
        }

        public ref FootState StateOf(int leg)
        {
            CheckLeg(leg);
            ref LegPairState pair = ref Pairs[_footLegIndices.PairOf(leg)];

            if (leg % LEGS_PER_PAIR == LEFT)
                return ref pair.LeftFoot;

            return ref pair.RightFoot;
        }

        public ref float3 HomeOf(int leg)
        {
            CheckLeg(leg);
            ref LegPairState pair = ref Pairs[_footLegIndices.PairOf(leg)];

            if (leg % LEGS_PER_PAIR == LEFT)
                return ref pair.LeftHome;

            return ref pair.RightHome;
        }

        public FootPitchFrame PitchFrameOf(int leg, in FootPlacementFrame frame)
        {
            int pair = _footLegIndices.PairOf(leg);
            float3 forward = math.mul(frame.Rotation, math.forward());

            return new FootPitchFrame(Pairs[pair].Hip, forward, RunShare, frame.Pairs[pair].Body.LegReach);
        }

        public ref bool OutOfTurnOf(int leg)
        {
            CheckLeg(leg);
            ref LegPairState pair = ref Pairs[_footLegIndices.PairOf(leg)];

            if (leg % LEGS_PER_PAIR == LEFT)
                return ref pair.IsLeftSteppedOutOfTurn;

            return ref pair.IsRightSteppedOutOfTurn;
        }

        private void CheckLeg(int leg)
        {
            bool isOutside = (uint)leg >= (uint)LegCount;

            if (isOutside)
                throw new IndexOutOfRangeException("Leg index is outside the walker.");
        }

        public int CountStepping()
        {
            int count = 0;

            for (int leg = 0; leg < LegCount; leg++)
            {
                if (StateOf(leg).Mode == FootMode.Stepping)
                    count++;
            }

            return count;
        }

        public float PhaseOf(int leg)
        {
            return Gaits == null ? _bipedPhases[leg] : Gaits[GaitIndex].Phases[leg];
        }

        public float SwingShareOf(CharacterAnimationSettings settings)
        {
            LegAnimationSettings legs = settings.Legs;

            return Gaits == null ? math.lerp(legs.SwingShare, legs.RunSwingShare, RunShare) : Gaits[GaitIndex].SwingShare;
        }

        public StrideShape StrideShapeOf(CharacterAnimationSettings settings)
        {
            LegAnimationSettings legs = settings.Legs;
            bool isBiped = Gaits == null;
            float longestTicks = isBiped ? math.lerp(legs.MaxSwingTicks, legs.RunMaxSwingTicks, RunShare) : legs.MaxSwingTicks;
            float relativeStepLength = isBiped ? math.lerp(legs.RelativeStepLength, legs.RunRelativeStepLength, RunShare) : legs.RelativeStepLength;

            return new StrideShape(SwingShareOf(settings), longestTicks * SimulationTime.TICK_DELTA, relativeStepLength);
        }

        public float SwingArcHeightOf(CharacterAnimationSettings settings)
        {
            LegAnimationSettings legs = settings.Legs;

            return Gaits == null ? math.lerp(legs.SwingArcHeight, legs.RunSwingArcHeight, RunShare) : legs.SwingArcHeight;
        }

        public int MaxLegsInAir()
        {
            return Gaits == null ? LegCount : Gaits[GaitIndex].MaxLegsInAir;
        }

        public bool IsPastTheAirLimitAllowed()
        {
            return IsStartingUp || IsAnyPairHoppingOrLanding();
        }

        public bool IsAnyPairHoppingOrLanding()
        {
            for (int pair = 0; pair < PairCount; pair++)
            {
                if (Pairs[pair].IsHopping)
                    return true;
            }

            for (int leg = 0; leg < LegCount; leg++)
            {
                if (StateOf(leg).IsLanding && StateOf(leg).Mode == FootMode.Stepping)
                    return true;
            }

            return false;
        }

        public bool HasLandingFeet()
        {
            for (int leg = 0; leg < LegCount; leg++)
            {
                bool isLanding = StateOf(leg).IsLanding && StateOf(leg).Mode == FootMode.Stepping;

                if (isLanding)
                    return true;
            }

            for (int pair = 0; pair < PairCount; pair++)
            {
                if (Pairs[pair].IsLanding)
                    return true;
            }

            return false;
        }
    }
}
