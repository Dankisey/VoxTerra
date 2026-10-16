using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    /// <summary>Досягаемость и разведение стоп; опорные точки не сдвигаются.</summary>
    internal sealed class FootPlacementConstraints
    {
        /// <summary>Левые ноги чётные, правые нечётные.</summary>
        private const int LEFT = 0;

        private const int RIGHT = 1;

        private const int LEGS_PER_PAIR = 2;

        private const int NO_LEG = -1;

        private const float EVEN_SHARE = 0.5f;

        private const float MOVES_ALONE = 1f;

        private const float STANDS_STILL = 0f;

        private readonly FootPlacementMemory _memory;

        public FootPlacementConstraints(FootPlacementMemory memory)
        {
            _memory = memory;
        }

        public float3 ConstrainToHipReach(int leg, float3 point, in CharacterProportions body)
        {
            return FootStepper.ConstrainedToJoint(
                point,
                _memory.Pairs[FootLegIndices.PairOf(leg)].Hip,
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
            float bodyGround = _memory.Pairs[FootLegIndices.PairOf(leg)].Root.y;
            bool isPlanted = foot.Mode == FootMode.Planted;
            bool isLeftBelow = isPlanted && foot.Position.y - body.AnkleHeight < bodyGround - settings.Legs.MaxFootRise;
            bool isHoldingDuringStepUp = isPlanted && _memory.LeadingLedgeLeg != NO_LEG;
            bool isStretched = isReachingForLedge || isLeftBelow || isHoldingDuringStepUp;

            return isStretched ? StretchedReachOf(body, settings) : body.LegReach;
        }

        /// <remarks>Только на отрисовку: подтяжка точки постановки копилась бы, и опорная нога ехала бы и у стоящего.</remarks>
        public void ApplyConstraints(LegPairLayout[] pairs, CharacterAnimationSettings settings)
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                CharacterProportions body = pairs[FootLegIndices.PairOf(leg)].Body;

                _memory.StateOf(leg).Rendered = FootStepper.ConstrainedToJoint(
                    _memory.StateOf(leg).Rendered,
                    _memory.Pairs[FootLegIndices.PairOf(leg)].Hip,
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
                SeparateAlongBody(FootLegIndices.FirstLegOf(pair) + LEFT, pairs[pair].Body);
                SeparateAlongBody(FootLegIndices.FirstLegOf(pair) + RIGHT, pairs[pair].Body);
            }
        }

        /// <summary>Страховка «задняя лапа не впереди передней своей стороны» для отрисовки.</summary>
        /// <remarks>Опорную лапу не двигает: весь сдвиг берёт переносимая. Обе стоят — порядок вернёт следующий шаг.</remarks>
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

        /// <remarks>
        /// Задняя не впереди передней и не ближе разведения — по тому, где соседка будет стоять, и только вдоль курса.
        /// Зажатую с двух сторон держит запрет задней обгонять переднюю.
        /// </remarks>
        public void KeepPawOrder(int leg, quaternion rotation, LegPairLayout[] pairs)
        {
            if (_memory.PairCount < 2)
                return;

            int pair = FootLegIndices.PairOf(leg);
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

        /// <remarks>
        /// Страховка только для отрисовки. Опорную стопу не двигает — её сдвиг и есть проскальзывание. При боковом
        /// и диагональном движении порядок по локальной X не навязывается: там стопы разводятся поперёк траектории.
        /// </remarks>
        private void SeparateFeet(int pair, in CharacterProportions body)
        {
            ref FootState left = ref _memory.StateOf(FootLegIndices.FirstLegOf(pair) + LEFT);
            ref FootState right = ref _memory.StateOf(FootLegIndices.FirstLegOf(pair) + RIGHT);
            float3 hip = _memory.Pairs[pair].Hip;
            quaternion inverse = math.inverse(_memory.Rotation);
            float3 localLeft = math.mul(inverse, left.Rendered - hip);
            float3 localRight = math.mul(inverse, right.Rendered - hip);
            bool hasLateralMovement = FootStepper.IsSidewaysMovement(_memory.BodyVelocity, _memory.Rotation)
                || FootStepper.IsDiagonalMovement(_memory.BodyVelocity, _memory.Rotation);
            float leftShare = ShareOfSeparation(left, right);
            float rightShare = MOVES_ALONE - leftShare;

            // Обе стоят — порядок сдвигом не восстанавливается: его чинит шаг по углу разворота.
            bool areBothPlanted = left.Mode == FootMode.Planted && right.Mode == FootMode.Planted;
            bool areCrossed = hasLateralMovement == false && areBothPlanted == false && localLeft.x >= localRight.x;

            if (areCrossed)
            {
                // Разводим в текущих осях корпуса: вдоль мировой линии продольный разнос маскировал заступ.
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

        /// <summary>Какую долю разведения берёт левая стопа: ноль — она стоит, единица — стоит правая, поровну — обе в одном состоянии.</summary>
        private static float ShareOfSeparation(in FootState left, in FootState right)
        {
            bool isLeftPlanted = left.Mode == FootMode.Planted;
            bool isRightPlanted = right.Mode == FootMode.Planted;

            if (isLeftPlanted == isRightPlanted)
                return EVEN_SHARE;

            return isLeftPlanted ? STANDS_STILL : MOVES_ALONE;
        }

        public static float StretchedReachOf(in CharacterProportions body, CharacterAnimationSettings settings)
        {
            return math.max(body.LegReach, settings.Legs.StepUpLegReach * body.Scale);
        }

        /// <remarks>
        /// На развороте лапу уводит вбок и поворот осей корпуса. Нога при этом ещё достаёт, и правило длины молчит,
        /// а на экране — шпагат.
        /// </remarks>
        public bool IsPastSidewaysRoom(int leg, LegPairLayout[] pairs)
        {
            int pair = FootLegIndices.PairOf(leg);

            if (FootStepPlanner.IsCarriedByTurn(pairs[pair]) == false || _memory.StateOf(leg).Mode != FootMode.Planted)
                return false;

            CharacterProportions body = pairs[pair].Body;
            float3 local = math.mul(math.inverse(_memory.Rotation), _memory.StateOf(leg).Position - _memory.Pairs[pair].Root);
            float outward = local.x * FootLegIndices.SideSignOf(leg);
            bool isTooWide = outward > body.MaxFootSideways;
            bool isUnderPartner = outward < -body.MinFootSeparation * EVEN_SHARE;

            return isTooWide || isUnderPartner;
        }

        public bool IsOutOfReach(int leg, in CharacterProportions body)
        {
            return FootMotion.IsOutOfReach(_memory.StateOf(leg), _memory.Pairs[FootLegIndices.PairOf(leg)].Hip, _memory.Rotation, body);
        }

        public bool IsOutOfRoom(int leg, LegPairLayout[] pairs)
        {
            return IsOutOfReach(leg, pairs[FootLegIndices.PairOf(leg)].Body) || IsPastSidewaysRoom(leg, pairs);
        }
    }
}
