using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Locomotion;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    public sealed class CharacterClimbPose : IPartialOverlayPose
    {
        private const float NO_WEIGHT = 0f;
        private const float FULL_WEIGHT = 1f;
        private const float HOLD_WEIGHT = 0.05f;
        private const float OPPOSITE_PHASE = 0.5f;
        private const float SAME_PHASE = 0f;
        private const float LEFT = -1f;
        private const float RIGHT = 1f;
        private const float MIN_MOTION_STEP = 0.0005f;

        private const float MOTION_TURN_SECONDS = 0.08f;
        private const float MIN_FEET_GAP = 0.3f;
        private const float MIN_HANDS_GAP = 0.35f;

        private const float PROGRESS_FOLLOW_SECONDS = 0.05f;

        private readonly ClimbHoldMemory _memory;
        private readonly ClimbLimbPlacement _limbs;
        private readonly MantlePosePlacer _mantle;
        private readonly OverhangPosePlacer _overhang;
        private readonly PoseTrackDraft _draft;
        private readonly PoseTrackAnchorPoints _anchors;

        private ClimbState _climb;
        private float _shownProgress;
        private float _fadeShare;
        private float _pathMeters;

        private Vector3 _motion = Vector3.up;

        private Vector3 _lastRoot;
        private bool _hasLastRoot;
        private CharacterClimbPoseSettings _settings;
        private float _phaseShare;
        private PoseCycleTime _clocks;
        private readonly ClimbHoldBlender _climbHoldBlender;
        private readonly ClimbHoldFinder _climbHoldFinder;
        private readonly ClimbHoldSeparator _climbHoldSeparator;
        private readonly ClimbLimbCycle _climbLimbCycle;
        private readonly ClimbPoseBones _climbPoseBones;
        private readonly ClimbPoseProgress _climbPoseProgress;
        private readonly ClimbTrackPhaseReader _climbTrackPhaseReader;
        private readonly ClimbTransition _climbTransition;
        private readonly MovementStep _movementStep;
        private readonly OverhangClearance _overhangClearance;
        private readonly PoseTrackSampler _poseTrackSampler;
        private readonly WallFinder _wallFinder;
        private readonly WallGrip _wallGrip;
        private readonly FootReach _footReach;
        private readonly PosePartGeometryFactory _posePartGeometryFactory;
        private readonly WallLimbReach _wallLimbReach;

        public CharacterClimbPose(
            ClimbHoldBlender climbHoldBlenderDependency,
            ClimbHoldFinder climbHoldFinderDependency,
            ClimbHoldSeparator climbHoldSeparatorDependency,
            ClimbLimbCycle climbLimbCycleDependency,
            ClimbPoseBones climbPoseBonesDependency,
            ClimbPoseProgress climbPoseProgressDependency,
            ClimbTrackPhaseReader climbTrackPhaseReaderDependency,
            ClimbTransition climbTransitionDependency,
            MovementStep movementStepDependency,
            OverhangClearance overhangClearanceDependency,
            PoseTrackSampler poseTrackSamplerDependency,
            WallFinder wallFinderDependency,
            WallGrip wallGripDependency,
            FootReach footReachDependency,
            PosePartGeometryFactory posePartGeometryFactoryDependency,
            WallLimbReach wallLimbReachDependency
        )
        {
            _footReach = footReachDependency;
            _posePartGeometryFactory = posePartGeometryFactoryDependency;
            _wallLimbReach = wallLimbReachDependency;
            _climbHoldBlender = climbHoldBlenderDependency;
            _climbHoldFinder = climbHoldFinderDependency;
            _climbHoldSeparator = climbHoldSeparatorDependency;
            _climbLimbCycle = climbLimbCycleDependency;
            _climbPoseBones = climbPoseBonesDependency;
            _climbPoseProgress = climbPoseProgressDependency;
            _climbTrackPhaseReader = climbTrackPhaseReaderDependency;
            _climbTransition = climbTransitionDependency;
            _movementStep = movementStepDependency;
            _overhangClearance = overhangClearanceDependency;
            _poseTrackSampler = poseTrackSamplerDependency;
            _wallFinder = wallFinderDependency;
            _wallGrip = wallGripDependency;
            _memory = new ClimbHoldMemory(climbHoldBlenderDependency: _climbHoldBlender);
            _draft = new PoseTrackDraft(
                footReachDependency: _footReach,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                poseTrackSamplerDependency: _poseTrackSampler,
                wallLimbReachDependency: _wallLimbReach
            );
            _anchors = new PoseTrackAnchorPoints(poseTrackSamplerDependency: _poseTrackSampler);
            _limbs = new ClimbLimbPlacement(_draft, _memory,
                climbHoldFinderDependency: _climbHoldFinder,
                climbLimbCycleDependency: _climbLimbCycle,
                climbPoseBonesDependency: _climbPoseBones,
                wallFinderDependency: _wallFinder
            );
            _mantle = new MantlePosePlacer(_draft, _anchors, wallGripDependency: _wallGrip);
            _overhang = new OverhangPosePlacer(_draft, _anchors, overhangClearanceDependency: _overhangClearance);
        }

        public IReadOnlyList<CreatureBone> PlacedBones => _draft.PlacedBones;

        public float Weight => math.smoothstep(NO_WEIGHT, FULL_WEIGHT, _fadeShare);
        public PoseTrack Track => _settings?.Track;

        public int PhaseIndex => _climbTrackPhaseReader.TrackPhaseOf(_climb.Mode);
        public float PhaseShare => _phaseShare;
        public PoseCycleTime Clocks => _clocks;

        public bool IsShown => Weight > NO_WEIGHT && _climb.Wall != ClimbWallSide.None;

        public bool IsHoldingWall => Weight > HOLD_WEIGHT;

        public void Advance(ClimbState climb, Vector3 rootPosition, Quaternion rootRotation, float deltaTime, CharacterClimbPoseSettings settings)
        {
            _settings = settings;
            bool isOnWall = climb.Mode != ClimbMode.None;
            bool isSameTransition = climb.Mode == _climb.Mode && _climbTransition.IsGoing(climb);
            float progressFollow = 1f - Mathf.Exp(-math.max(deltaTime, 0f) / PROGRESS_FOLLOW_SECONDS);

            _shownProgress = isSameTransition
                ? Mathf.Lerp(_shownProgress, climb.TransitionProgress, progressFollow)
                : climb.TransitionProgress;

            if (isOnWall)
                _climb = climb;

            bool isClimbing = isOnWall && climb.Mode != ClimbMode.Mantling;

            if (isClimbing && _hasLastRoot)
            {
                Vector3 step = rootPosition - _lastRoot;
                _pathMeters += step.magnitude;
                FollowMotion(step, FlatForwardOf(rootRotation, Vector3.forward), deltaTime);
            }

            if (isClimbing == false)
                _memory.Forget();

            if (isOnWall == false)
            {
                _pathMeters = 0f;
                _motion = Vector3.up;
            }

            _lastRoot = rootPosition;
            _hasLastRoot = true;

            float fadeSeconds = isOnWall ? settings.GrabSeconds : settings.ReleaseSeconds;
            float wantedShare = isOnWall ? FULL_WEIGHT : NO_WEIGHT;
            float fadeStep = math.max(deltaTime, 0f) / fadeSeconds;
            _fadeShare = Mathf.MoveTowards(_fadeShare, wantedShare, fadeStep);

            _memory.Tick(deltaTime);
        }

        public void PlaceOver(in PoseFrame frame)
        {
            PlaceTrack(frame, frame.Input.Shape, frame.Settings.Body.ClimbPose);
        }

        public void PlaceOver(
            CreatureRigView rig,
            in CharacterProportions body,
            MovementBody shape,
            CharacterClimbPoseSettings settings,
            IWorld world
        )
        {
            PoseFrame frame = new PoseFrame(
                input: default, rig: rig, body: body,
                stanceYaw: 0f,
                headPitchOffset: 0f,
                headBaseYaw: 0f, world: world,
                settings: null,
                movementStepDependency: _movementStep
            );
            PlaceTrack(frame, shape, settings);
        }

        public void Reset()
        {
            _fadeShare = NO_WEIGHT;
            _shownProgress = 0f;
            _pathMeters = 0f;
            _motion = Vector3.up;
            _hasLastRoot = false;
            _climb = default(ClimbState);
            _memory.Forget();
            _phaseShare = 0f;
            _clocks = default;
        }

        public bool TryGetPointSpace(PosePartMotion motion, out PoseAnchorSpace space)
        {
            return _draft.TryGetPointSpace(motion, out space);
        }

        public bool TryGetPointSpace(PosePartMotion motion, PoseTrackKey key, out PoseAnchorSpace space)
        {
            return _draft.TryGetPointSpace(motion, key, out space);
        }

        public bool IsPosed(CreatureBone bone)
        {
            return _draft.IsPosed(bone);
        }

        private Vector3 JointOf(CreatureRigView rig, CreatureBone bone, in ClimbPoseFrame frame)
        {
            Transform joint = rig.BoneOf(bone);

            return joint != null ? joint.position : frame.Root;
        }

        private Vector3 FlatForwardOf(Quaternion rotation, Vector3 fallback)
        {
            Vector3 forward = rotation * Vector3.forward;
            forward.y = 0f;

            return forward.sqrMagnitude > 0f ? forward.normalized : fallback;
        }

        private void PlaceTrack(in PoseFrame poseFrame, MovementBody shape, CharacterClimbPoseSettings settings)
        {
            _settings = settings;
            CreatureRigView rig = poseFrame.Rig;
            Vector3 wallDirection = _wallFinder.DirectionOf(_climb.Wall);
            bool isMantling = _climb.Mode == ClimbMode.Mantling;
            Vector3 facing = isMantling ? wallDirection : FlatForwardOf(rig.transform.rotation, wallDirection);
            ClimbPoseFrame frame = new ClimbPoseFrame(rig, poseFrame.Body, settings, _climb, _shownProgress, facing, shape, poseFrame.World);
            _clocks = _climbPoseProgress.Of(frame);
            _phaseShare = isMantling ? _clocks.Main : frame.ShownProgress;
            PrepareAnchors(frame);

            if (isMantling)
                _mantle.FindAnchors(frame);

            PoseTrackDraftContext context = new PoseTrackDraftContext
            {
                Track = settings.Track,
                FirstPhase = PhaseIndex,
                SecondPhase = PhaseIndex,
                PhaseShare = _phaseShare,
                Clocks = _clocks,
                Frame = poseFrame,
                PoseRotation = frame.Rotation,
                AnchorPoints = _anchors,
                HandReach = frame.HandReach,
                BodyWeight = Weight,
                LegsWeight = Weight
            };
            _draft.Prepare(context);

            if (isMantling)
            {
                _draft.PlaceBody(default);
                _draft.PlaceHead();
                _mantle.CheckFootholds(frame, settings.Track, PhaseIndex);
                _draft.PlaceLimbs();
            }
            else
            {
                PlaceClimbing(frame);
            }
        }

        private void PrepareAnchors(in ClimbPoseFrame frame)
        {
            _anchors.Clear();
            PoseAnchorPoint hips = new PoseAnchorPoint(frame.Root + Vector3.up * frame.Body.HipHeight, frame.Facing);
            _anchors.Set(PosePart.Hips, PoseTrackKey.From, hips);
            _anchors.Set(PosePart.Hips, PoseTrackKey.To, hips);
            SetLimbAnchor(PosePart.LeftHand, new ClimbHold(frame.Root, frame.Facing));
            SetLimbAnchor(PosePart.RightHand, new ClimbHold(frame.Root, frame.Facing));
            SetLimbAnchor(PosePart.LeftFoot, new ClimbHold(frame.Root, frame.Facing));
            SetLimbAnchor(PosePart.RightFoot, new ClimbHold(frame.Root, frame.Facing));
        }

        private void PlaceClimbing(in ClimbPoseFrame frame)
        {
            CreatureRigView rig = frame.Rig;
            CharacterProportions body = frame.Body;
            CharacterClimbPoseSettings settings = frame.Settings;
            float stride = settings.Stride * body.Scale;
            float surgeOffset = _climbLimbCycle.SurgeOffset(_pathMeters, stride, settings.PlantShare, settings.SurgeHeight * body.Scale);
            Vector3 surge = _motion * surgeOffset;
            float lean = _draft.SampleOf(PosePart.Hips).LeanDegrees;
            float slipLift = SlipLiftOf(frame, lean);
            bool isPassingOverhang = _climb.Mode == ClimbMode.PassingOverhang;
            float firstLean = isPassingOverhang ? FirstLeanOf(settings.Track, PhaseIndex) : lean;

            // Place the body first so hold search and release measure reach from the same joints.
            _draft.PlaceBody(new PoseBodyCorrection { LeanDeltaDegrees = firstLean - lean, WorldOffset = surge + Vector3.up * slipLift });

            float handHeight = body.ShoulderHeight + settings.HandRaise * body.Scale + slipLift;
            float footHeight = settings.FootRaise * body.Scale + slipLift;
            Vector3 leftShoulder = JointOf(rig, CreatureBone.LeftUpperArm, frame);
            Vector3 rightShoulder = JointOf(rig, CreatureBone.RightUpperArm, frame);
            Vector3 hips = JointOf(rig, CreatureBone.Hips, frame);

            ClimbHold leftHand = AimLimb(frame, ClimbPoseBones.LEFT_HAND, LEFT * settings.HandSide, handHeight, SAME_PHASE, leftShoulder);
            ClimbHold rightHand = AimLimb(frame, ClimbPoseBones.RIGHT_HAND, RIGHT * settings.HandSide, handHeight, OPPOSITE_PHASE, rightShoulder);
            ClimbHold leftFoot = AimLimb(frame, ClimbPoseBones.LEFT_FOOT, LEFT * settings.FootSide, footHeight, OPPOSITE_PHASE, hips);
            ClimbHold rightFoot = AimLimb(frame, ClimbPoseBones.RIGHT_FOOT, RIGHT * settings.FootSide, footHeight, SAME_PHASE, hips);
            _climbHoldSeparator.KeepApart(ref leftHand, ref rightHand, MIN_HANDS_GAP * body.Scale, frame);
            _climbHoldSeparator.KeepApart(ref leftFoot, ref rightFoot, MIN_FEET_GAP * body.Scale, frame);
            SetLimbAnchor(PosePart.LeftHand, leftHand);
            SetLimbAnchor(PosePart.RightHand, rightHand);
            SetLimbAnchor(PosePart.LeftFoot, leftFoot);
            SetLimbAnchor(PosePart.RightFoot, rightFoot);

            if (isPassingOverhang)
            {
                _overhang.FindLipAnchors(frame);
                float lipOutShare = _overhangClearance.LipOutShareOf(frame);
                Vector3 lift = Vector3.up * _overhang.LiftToReach(frame, lipOutShare);
                _overhang.PlaceTorsoKeepingHands(firstLean, surge + lift);
            }

            _draft.PlaceHead();
            _overhangClearance.KeepHeadUnderCeiling(frame);
            _limbs.ReleaseUnreachableHolds();
            _draft.PlaceLimbs();
        }

        private void SetLimbAnchor(PosePart part, ClimbHold hold)
        {
            PoseAnchorPoint point = new PoseAnchorPoint(hold.Point, hold.ToSurface);
            _anchors.Set(part, PoseTrackKey.From, point);
            _anchors.Set(part, PoseTrackKey.To, point);
        }

        private float SlipLiftOf(in ClimbPoseFrame frame, float lean)
        {
            if (_draft.TryGetPointTarget(PosePart.Hips, out PosePointTarget hips) == false)
                return 0f;

            return _overhangClearance.SlipLiftOf(frame, -lean, hips.RequestedPoint);
        }

        private float FirstLeanOf(PoseTrack track, int phaseIndex)
        {
            if (track == null || track.TryGetPhase(phaseIndex, out PoseTrackPhase phase) == false)
                return 0f;

            foreach (PosePartMotion motion in phase.Parts)
            {
                if (motion.Part == PosePart.Hips)
                    return motion.From.LeanDegrees;
            }

            return 0f;
        }

        private ClimbHold AimLimb(in ClimbPoseFrame frame, int index, float side, float height, float phaseShift, Vector3 joint)
        {
            return _limbs.Aim(frame, index, side, height, phaseShift, joint, _pathMeters, _motion);
        }

        private void FollowMotion(Vector3 step, Vector3 facing, float deltaTime)
        {
            Vector3 stepOnWall = step - facing * Vector3.Dot(step, facing);

            if (stepOnWall.magnitude < MIN_MOTION_STEP)
                return;

            float follow = 1f - Mathf.Exp(-math.max(deltaTime, 0f) / MOTION_TURN_SECONDS);
            Vector3 blended = Vector3.Lerp(_motion, stepOnWall.normalized, follow);

            if (blended.sqrMagnitude > 0f)
                _motion = blended.normalized;
        }
    }
}
