using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal sealed class FootPlacementConstraints
    {
        private const int LEFT = 0;

        private const int RIGHT = 1;

        private const int LEGS_PER_PAIR = 2;

        private const float EVEN_SHARE = 0.5f;

        private const float MOVES_ALONE = 1f;

        private const float STANDS_STILL = 0f;

        private readonly FootPlacementMemory _memory;
        private readonly FootLegIndices _footLegIndices;
        private readonly FootMotion _footMotion;
        private readonly FootReach _footReach;
        private readonly FootReachLimit _footReachLimit;
        private readonly FootStepper _footStepper;
        private readonly FootTurnRules _footTurnRules;

        public FootPlacementConstraints(FootPlacementMemory memory,
            FootLegIndices footLegIndicesDependency,
            FootMotion footMotionDependency,
            FootReach footReachDependency,
            FootReachLimit footReachLimitDependency,
            FootStepper footStepperDependency,
            FootTurnRules footTurnRulesDependency
        )
        {
            _footLegIndices = footLegIndicesDependency;
            _footMotion = footMotionDependency;
            _footReach = footReachDependency;
            _footReachLimit = footReachLimitDependency;
            _footStepper = footStepperDependency;
            _footTurnRules = footTurnRulesDependency;
            _memory = memory;
        }

        public float3 ConstrainToHipReach(int leg, float3 point, in CharacterProportions body)
        {
            return _footReach.ConstrainedToJoint(
                point,
                _memory.Pairs[_footLegIndices.PairOf(leg)].Hip,
                _memory.Rotation,
                body.LegReach,
                body.FootClearance,
                body.StanceHalfWidth
            );
        }

        private float ReachOf(int leg, in CharacterProportions body, CharacterAnimationSettings settings)
        {
            FootState foot = _memory.StateOf(leg);
            bool isReachingForLedge = foot.Mode == FootMode.Stepping && foot.IsOverLedge;
            float bodyGround = _memory.Pairs[_footLegIndices.PairOf(leg)].Root.y;
            bool isPlanted = foot.Mode == FootMode.Planted;
            bool isStretched = isReachingForLedge || IsBelowTheBody(leg, body, settings);

            return isStretched ? _footReachLimit.StretchedReachOf(body, settings) : body.LegReach;
        }

        public void ApplyConstraints(LegPairLayout[] pairs, CharacterAnimationSettings settings)
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                CharacterProportions body = pairs[_footLegIndices.PairOf(leg)].Body;

                _memory.StateOf(leg).Rendered = _footReach.ConstrainedToJoint(
                    _memory.StateOf(leg).Rendered,
                    _memory.Pairs[_footLegIndices.PairOf(leg)].Hip,
                    _memory.Rotation,
                    ReachOf(leg, body, settings),
                    body.FootClearance,
                    body.StanceHalfWidth
                );
            }

            for (int pair = 0; pair < _memory.PairCount; pair++)
                SeparateFeet(pair, pairs[pair].Body);

            for (int pair = 1; pair < _memory.PairCount; pair++)
            {
                SeparateAlongBody(_footLegIndices.FirstLegOf(pair) + LEFT, pairs[pair].Body);
                SeparateAlongBody(_footLegIndices.FirstLegOf(pair) + RIGHT, pairs[pair].Body);
            }
        }

        public void RememberTakeoffLegs(LegPairLayout[] pairs)
        {
            _memory.SecondsSinceTakeoff = 0f;
            float3 forward = math.mul(_memory.Rotation, math.forward());

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                CharacterProportions body = pairs[_footLegIndices.PairOf(leg)].Body;
                ref FootState foot = ref _memory.StateOf(leg);
                float legLength = math.distance(foot.Rendered, _memory.Pairs[_footLegIndices.PairOf(leg)].Hip);

                foot.TakeoffStretch = math.max(legLength - body.LegDrop, 0f);
                foot.TakeoffForward = math.dot(foot.Rendered - _memory.Pairs[_footLegIndices.PairOf(leg)].Hip, forward);
            }
        }

        public void KeepWithinStandingLegs(LegPairLayout[] pairs, CharacterAnimationSettings settings)
        {
            float takeoffShare = math.saturate(_memory.SecondsSinceTakeoff / settings.Legs.TakeoffStretchSeconds);
            float remainingStretchShare = 1f - math.smoothstep(0f, 1f, takeoffShare);

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                CharacterProportions body = pairs[_footLegIndices.PairOf(leg)].Body;
                ref FootState foot = ref _memory.StateOf(leg);
                float reach = body.LegDrop + foot.TakeoffStretch * remainingStretchShare;

                foot.Rendered = _footReach.ConstrainedToJoint(
                    foot.Rendered,
                    _memory.Pairs[_footLegIndices.PairOf(leg)].Hip,
                    _memory.Rotation,
                    reach,
                    body.FootClearance,
                    body.StanceHalfWidth
                );
            }
        }

        private void SeparateAlongBody(int hindLeg, in CharacterProportions body)
        {
            int frontLeg = hindLeg - LEGS_PER_PAIR;
            ref FootState front = ref _memory.StateOf(frontLeg);
            ref FootState hind = ref _memory.StateOf(hindLeg);
            bool areBothPlanted = front.Mode == FootMode.Planted && hind.Mode == FootMode.Planted;

            if (areBothPlanted)
                return;

            float3 forward = math.mul(_memory.Rotation, math.forward());
            float gap = math.dot(front.Rendered - hind.Rendered, forward);
            float shortage = body.MinFootSeparation - gap;

            if (shortage <= 0f)
                return;

            float frontShare = ShareOfSeparation(front, hind);

            front.Rendered += forward * (shortage * frontShare);
            hind.Rendered -= forward * (shortage * (MOVES_ALONE - frontShare));
        }

        public void KeepPawOrder(int leg, quaternion rotation, LegPairLayout[] pairs)
        {
            if (_memory.PairCount < 2)
                return;

            int pair = _footLegIndices.PairOf(leg);
            float gap = pairs[pair].Body.MinFootSeparation;
            float3 forward = math.mul(rotation, math.forward());
            ref FootState foot = ref _memory.StateOf(leg);
            float along = math.dot(foot.SwingTo, forward);

            if (pair + 1 < _memory.PairCount)
            {
                float hindAlong = math.dot(PlannedPointOf(leg + LEGS_PER_PAIR), forward);
                along = math.max(along, hindAlong + gap);
            }

            if (pair > 0)
            {
                float frontAlong = math.dot(PlannedPointOf(leg - LEGS_PER_PAIR), forward);
                along = math.min(along, frontAlong - gap);
            }

            foot.SwingTo += forward * (along - math.dot(foot.SwingTo, forward));
        }

        private float3 PlannedPointOf(int leg)
        {
            return _memory.StateOf(leg).Mode == FootMode.Stepping ? _memory.StateOf(leg).SwingTo : _memory.StateOf(leg).Position;
        }

        private void SeparateFeet(int pair, in CharacterProportions body)
        {
            ref FootState left = ref _memory.StateOf(_footLegIndices.FirstLegOf(pair) + LEFT);
            ref FootState right = ref _memory.StateOf(_footLegIndices.FirstLegOf(pair) + RIGHT);
            float3 hip = _memory.Pairs[pair].Hip;
            quaternion inverse = math.inverse(_memory.Rotation);
            float3 localLeft = math.mul(inverse, left.Rendered - hip);
            float3 localRight = math.mul(inverse, right.Rendered - hip);
            bool hasLateralMovement = _footStepper.IsSidewaysMovement(_memory.BodyVelocity, _memory.Rotation)
                || _footStepper.IsDiagonalMovement(_memory.BodyVelocity, _memory.Rotation);
            float leftShare = ShareOfSeparation(left, right);
            float rightShare = MOVES_ALONE - leftShare;

            bool areBothPlanted = left.Mode == FootMode.Planted && right.Mode == FootMode.Planted;
            bool areCrossed = hasLateralMovement == false && areBothPlanted == false && localLeft.x >= localRight.x;

            if (areCrossed)
            {
                float center = localLeft.x * rightShare + localRight.x * leftShare;

                localLeft.x = center - body.MinFootSeparation * leftShare;
                localRight.x = center + body.MinFootSeparation * rightShare;

                left.Rendered = hip + math.mul(_memory.Rotation, localLeft);
                right.Rendered = hip + math.mul(_memory.Rotation, localRight);
            }

            float3 offset = right.Rendered - left.Rendered;
            float3 flat = new float3(offset.x, 0f, offset.z);
            float distance = math.length(flat);

            if (distance >= body.MinFootSeparation)
                return;

            float3 axis = distance > math.EPSILON
                ? flat / distance
                : math.mul(_memory.Rotation, hasLateralMovement ? math.forward() : math.right());
            float push = body.MinFootSeparation - distance;

            left.Rendered -= axis * (push * leftShare);
            right.Rendered += axis * (push * rightShare);
        }

        private float ShareOfSeparation(in FootState left, in FootState right)
        {
            bool isLeftPlanted = left.Mode == FootMode.Planted;
            bool isRightPlanted = right.Mode == FootMode.Planted;

            if (isLeftPlanted == isRightPlanted)
                return EVEN_SHARE;

            return isLeftPlanted ? STANDS_STILL : MOVES_ALONE;
        }

        public bool IsPastSidewaysRoom(int leg, LegPairLayout[] pairs)
        {
            int pair = _footLegIndices.PairOf(leg);

            if (_footTurnRules.IsCarriedByTurn(pairs[pair], _memory.SteadyTurn.TurnRate, _memory.BodyVelocity) == false || _memory.StateOf(leg).Mode != FootMode.Planted)
                return false;

            CharacterProportions body = pairs[pair].Body;
            float3 local = math.mul(math.inverse(_memory.Rotation), _memory.StateOf(leg).Position - _memory.Pairs[pair].Root);
            float outward = local.x * _footLegIndices.SideSignOf(leg);
            bool isTooWide = outward > body.MaxFootSideways;
            bool isUnderPartner = outward < -body.MinFootSeparation * EVEN_SHARE;

            return isTooWide || isUnderPartner;
        }

        // A planted foot left on the ground below a body that has climbed a step.
        public bool IsBelowTheBody(int leg, in CharacterProportions body, CharacterAnimationSettings settings)
        {
            FootState foot = _memory.StateOf(leg);
            float bodyGround = _memory.Pairs[_footLegIndices.PairOf(leg)].Root.y;
            bool isPlanted = foot.Mode == FootMode.Planted;

            return isPlanted && foot.Position.y - body.AnkleHeight < bodyGround - settings.Legs.MaxFootRise;
        }

        public bool IsOutOfReach(int leg, in CharacterProportions body)
        {
            return _footMotion.IsOutOfReach(_memory.StateOf(leg), _memory.Pairs[_footLegIndices.PairOf(leg)].Hip, _memory.Rotation, body);
        }

        public bool IsOutOfRoom(int leg, LegPairLayout[] pairs)
        {
            return IsOutOfReach(leg, pairs[_footLegIndices.PairOf(leg)].Body) || IsPastSidewaysRoom(leg, pairs);
        }
    }
}
