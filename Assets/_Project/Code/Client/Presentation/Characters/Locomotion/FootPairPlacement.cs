using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal sealed class FootPairPlacement
    {
        private const float NO_SHIFT = 0f;

        private const float HOP_SETTLED_HEIGHT = 0.02f;

        private const float NO_FORWARD_OFFSET = 0f;

        private const float HOP_LANDING_HEIGHT = 0.1f;

        private readonly FootPlacementMemory _memory;
        private readonly FootPlacementConstraints _constraints;
        private readonly FootGroundQuery _footGroundQuery;
        private readonly FootLegIndices _footLegIndices;
        private readonly FootMotion _footMotion;
        private readonly FootMotionMath _footMotionMath;
        private readonly FootPairTargets _footPairTargets;
        private readonly PairGroundProbe _pairGroundProbe;

        public FootPairPlacement(FootPlacementMemory memory, FootPlacementConstraints constraints,
            FootGroundQuery footGroundQueryDependency,
            FootLegIndices footLegIndicesDependency,
            FootMotion footMotionDependency,
            FootMotionMath footMotionMathDependency,
            FootPairTargets footPairTargetsDependency,
            PairGroundProbe pairGroundProbeDependency
        )
        {
            _footGroundQuery = footGroundQueryDependency;
            _footLegIndices = footLegIndicesDependency;
            _footMotion = footMotionDependency;
            _footMotionMath = footMotionMathDependency;
            _footPairTargets = footPairTargetsDependency;
            _pairGroundProbe = pairGroundProbeDependency;
            _memory = memory;
            _constraints = constraints;
        }

        public void UpdatePairs(
            float3 root,
            quaternion rotation,
            LegPairLayout[] pairs,
            bool isGrounded,
            bool isReset,
            float deltaTime,
            IWorld world,
            CharacterAnimationSettings settings
        )
        {
            for (int pair = 0; pair < _memory.PairCount; pair++)
            {
                _memory.Pairs[pair].PreviousRoot = _memory.Pairs[pair].Root;
                _memory.Pairs[pair].Root = PairRootOf(root, rotation, pairs[pair].ForwardOffset);
                _memory.Pairs[pair].Root.y = PairHeightOf(pair, root, rotation, _memory.Pairs[pair].Root, pairs[pair], isGrounded, isReset, deltaTime, world, settings);
                _memory.Pairs[pair].Hip = _memory.Pairs[pair].Root + new float3(0f, pairs[pair].Body.HipHeight, 0f);
            }
        }

        public void UpdateHomes(quaternion rotation, LegPairLayout[] pairs, bool isGrounded, IWorld world, CharacterAnimationSettings settings)
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                int pair = _footLegIndices.PairOf(leg);
                CharacterProportions body = pairs[pair].Body;
                float3 supportRoot = SupportRootOf(pair, rotation);
                float3 home = HomePointOf(supportRoot, rotation, _footLegIndices.SideSignOf(leg) * body.StanceHalfWidth, body, isGrounded, world, settings);

                _memory.HomeOf(leg) = _constraints.ConstrainToHipReach(leg, home, body);
            }
        }

        // Avoid rotating zero: signed zero would break the biped root identity.
        private float3 PairRootOf(float3 root, quaternion rotation, float forwardOffset)
        {
            if (forwardOffset == 0f)
                return root;

            return root + math.mul(rotation, new float3(0f, 0f, forwardOffset));
        }

        private float PairHeightOf(
            int pair,
            float3 root,
            quaternion rotation,
            float3 pairRoot,
            in LegPairLayout layout,
            bool isGrounded,
            bool isReset,
            float deltaTime,
            IWorld world,
            CharacterAnimationSettings settings
        )
        {
            _memory.Pairs[pair].IsLanding = false;

            if (layout.ForwardOffset == 0f)
                return pairRoot.y;

            LegAnimationSettings legs = settings.Legs;
            float desired = pairRoot.y;
            float local = pairRoot.y;

            if (isGrounded)
            {
                desired = _pairGroundProbe.SegmentGroundOf(root, rotation, layout, world, settings, pairRoot.y);

                if (_footGroundQuery.TryFindStandableGround(world, pairRoot, legs.GirdleProbeUp, legs.GroundProbeDown, out float ground))
                    local = ground;
            }

            bool isHanging = math.abs(local - desired) > legs.GirdleHopHeight;

            _memory.Pairs[pair].SupportShift = NO_SHIFT;

            if (isHanging && _pairGroundProbe.TryFindSupportShift(root, rotation, layout, desired, world, settings, out float shift))
            {
                _memory.Pairs[pair].SupportShift = shift;
                isHanging = false;
            }

            UpdatePairHop(pair, desired, isHanging, isGrounded, isReset, legs);

            float target = _memory.Pairs[pair].IsHopping
                ? math.max(desired, HighestGroundUnderFeet(pair, pairRoot.y + layout.Body.HipHeight, layout.Body, world, settings))
                : desired;

            _memory.Pairs[pair].Height = isReset
                ? desired
                : _footMotionMath.SmoothedScalar(_memory.Pairs[pair].Height, target, deltaTime, legs.GirdleHeightTimeConstant);

            bool hasLanded = _memory.Pairs[pair].IsHopping
                && isHanging == false
                && math.abs(desired - _memory.Pairs[pair].Height) < HOP_LANDING_HEIGHT
                && AreFeetAboveTheirHomes(pair);

            if (hasLanded)
            {
                _memory.Pairs[pair].IsHopping = false;
                _memory.Pairs[pair].IsLanding = true;
            }

            return _memory.Pairs[pair].Height;
        }

        private void UpdatePairHop(int pair, float desired, bool isHanging, bool isGrounded, bool isReset, LegAnimationSettings legs)
        {
            if (isReset || isGrounded == false)
            {
                _memory.Pairs[pair].IsHopping = false;

                return;
            }

            bool shouldHop = _memory.Pairs[pair].IsHopping == false
                && (isHanging || math.abs(desired - _memory.Pairs[pair].Height) > legs.GirdleHopHeight);

            if (shouldHop)
                _memory.Pairs[pair].IsHopping = true;
        }

        private float3 HopTargetOf(int leg, quaternion rotation, in CharacterProportions body, IWorld world, CharacterAnimationSettings settings)
        {
            float3 hip = _memory.Pairs[_footLegIndices.PairOf(leg)].Hip;
            float3 air = _footPairTargets.AirTargetOf(hip, rotation, _footLegIndices.SideSignOf(leg) * body.StanceHalfWidth, NO_FORWARD_OFFSET, body, settings);
            float3 current = _memory.StateOf(leg).Rendered;
            float probeDown = body.HipHeight + settings.Legs.GroundProbeDown;
            float targetGround = _pairGroundProbe.GroundBelow(world, new float3(air.x, hip.y, air.z), probeDown, air.y) + body.AnkleHeight;
            float currentGround = _pairGroundProbe.GroundBelow(world, new float3(current.x, hip.y, current.z), probeDown, current.y) + body.AnkleHeight;

            if (current.y < targetGround - HOP_SETTLED_HEIGHT)
                return new float3(current.x, math.max(air.y, targetGround), current.z);

            return new float3(air.x, math.max(air.y, currentGround), air.z);
        }

        private float3 SupportRootOf(int pair, quaternion rotation)
        {
            float shift = _memory.Pairs[pair].SupportShift;

            if (shift == NO_SHIFT)
                return _memory.Pairs[pair].Root;

            return _memory.Pairs[pair].Root + math.mul(rotation, new float3(0f, 0f, shift));
        }

        private float HighestGroundUnderFeet(int pair, float probeFrom, in CharacterProportions body, IWorld world, CharacterAnimationSettings settings)
        {
            float probeDown = body.HipHeight + settings.Legs.GroundProbeDown;
            float highest = float.MinValue;

            for (int leg = _footLegIndices.FirstLegOf(pair); leg < _footLegIndices.FirstLegOf(pair + 1); leg++)
            {
                float3 foot = _memory.StateOf(leg).Rendered;

                if (_footGroundQuery.TryFindGround(world, new float3(foot.x, probeFrom, foot.z), 0f, probeDown, out float ground))
                    highest = math.max(highest, ground);
            }

            return highest;
        }

        private bool AreFeetAboveTheirHomes(int pair)
        {
            for (int leg = _footLegIndices.FirstLegOf(pair); leg < _footLegIndices.FirstLegOf(pair + 1); leg++)
            {
                if (_memory.StateOf(leg).Rendered.y < _memory.HomeOf(leg).y - HOP_SETTLED_HEIGHT)
                    return false;
            }

            return true;
        }

        private float3 HomePointOf(
            float3 root,
            quaternion rotation,
            float sideOffset,
            in CharacterProportions body,
            bool isGrounded,
            IWorld world,
            CharacterAnimationSettings settings
        )
        {
            float3 home = root + math.mul(rotation, new float3(sideOffset, 0f, 0f));
            home.y = _footGroundQuery.SupportedGroundOf(world, root, home, isGrounded, settings) + body.AnkleHeight;

            return home;
        }

        public float3 PairVelocityOf(int pair, in LegPairLayout layout, float3 bodyVelocity, float deltaTime)
        {
            if (layout.ForwardOffset == 0f || deltaTime <= 0f)
                return bodyVelocity;

            float3 shift = _memory.Pairs[pair].Root - _memory.Pairs[pair].PreviousRoot;

            return new float3(shift.x / deltaTime, bodyVelocity.y, shift.z / deltaTime);
        }

        public void UpdateLandingTargets(in FootPlacementFrame frame)
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                if (_memory.Pairs[_footLegIndices.PairOf(leg)].IsLanding)
                    _footMotion.StartLanding(ref _memory.StateOf(leg), _memory.HomeOf(leg), frame.BodyYaw, frame.SwingSeconds);

                if (_memory.StateOf(leg).IsLanding)
                    _memory.StateOf(leg).SwingTo = _memory.HomeOf(leg);
            }
        }

        public void ChaseHoppingPairs(in FootPlacementFrame frame, float deltaTime)
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                if (_memory.Pairs[_footLegIndices.PairOf(leg)].IsHopping == false)
                    continue;

                float3 hopTarget = HopTargetOf(leg, frame.Rotation, frame.Pairs[_footLegIndices.PairOf(leg)].Body, frame.World, frame.Settings);
                _footMotion.Chase(ref _memory.StateOf(leg), hopTarget, frame.BodyYaw, deltaTime, frame.Settings.Legs.HopChaseTimeConstant);
            }
        }
    }
}
