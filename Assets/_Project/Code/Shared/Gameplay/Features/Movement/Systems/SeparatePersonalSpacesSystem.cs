using System;
using System.Collections.Generic;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Entitas;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    public sealed class SeparatePersonalSpacesSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const int MIN_PAIR_COUNT = 2;
        private const float SEPARATION_SPEED = 1.5f;
        private const float HALF = 0.5f;
        private const float DISTANCE_TOLERANCE = 0.000001f;

        private readonly List<GameEntity> _spaceBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _bodyBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<float> _distanceLeft = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly IWorld _world;
        private readonly MovementSettings _settings;
        private readonly IGroup<GameEntity> _spaces;
        private readonly IGroup<GameEntity> _bodies;
        private readonly BodySeparation _bodySeparation;
        private readonly MovementStep _movementStep;

        public SeparatePersonalSpacesSystem(Contexts contexts, IWorld world, MovementSettings settings,
            BodySeparation bodySeparationDependency,
            MovementStep movementStepDependency
        )
        {
            _bodySeparation = bodySeparationDependency;
            _movementStep = movementStepDependency;
            _world = world;
            _settings = settings;
            _spaces = contexts.game.GetGroup(GameMatcher.AllOf(
                GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.PersonalSpace, GameMatcher.Alive
            ).NoneOf(GameMatcher.HeldBody, GameMatcher.ThrownBody));
            _bodies = contexts.game.GetGroup(GameMatcher.AllOf(
                GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Alive
            ).NoneOf(GameMatcher.HeldBody, GameMatcher.ThrownBody));
        }

        public void Execute()
        {
            List<GameEntity> spaces = _spaces.GetEntities(_spaceBuffer);

            if (spaces.Count < MIN_PAIR_COUNT)
                return;

            spaces.Sort(_byNetworkId);
            _bodies.GetEntities(_bodyBuffer);
            _distanceLeft.Clear();
            float maxDistance = SEPARATION_SPEED * SimulationTime.TICK_DELTA;

            foreach (GameEntity space in spaces)
                _distanceLeft.Add(maxDistance);

            for (int left = 0; left < spaces.Count - 1; left++)
            {
                for (int right = left + 1; right < spaces.Count; right++)
                    SeparatePair(left, right);
            }
        }

        private void SeparatePair(int leftIndex, int rightIndex)
        {
            GameEntity left = _spaceBuffer[leftIndex];
            GameEntity right = _spaceBuffer[rightIndex];
            bool hasSpaces = left.personalSpace.Value > 0f && right.personalSpace.Value > 0f;

            if (hasSpaces == false || IsAtTheSameHeight(left.position.Value, left, right) == false)
                return;

            float2 offset = right.position.Value.xz - left.position.Value.xz;
            float wantedDistance = left.personalSpace.Value + right.personalSpace.Value;
            float distanceSquared = math.lengthsq(offset);

            if (distanceSquared >= wantedDistance * wantedDistance)
                return;

            float distance = math.sqrt(distanceSquared);
            float2 direction = _bodySeparation.DirectionApart(offset, distance);
            float halfDistance = (wantedDistance - distance) * HALF;
            MoveIfFree(leftIndex, -direction, halfDistance);
            MoveIfFree(rightIndex, direction, halfDistance);
        }

        private void MoveIfFree(int index, float2 direction, float distance)
        {
            float wantedDistance = math.min(distance, _distanceLeft[index]);

            if (wantedDistance <= MovementConstants.MIN_SEPARATION_DISTANCE)
                return;

            GameEntity body = _spaceBuffer[index];
            float3 start = body.position.Value;
            bool isInsideBlocks = default(VoxelBox).IsBlocked(_world, start, body.capsuleShape.Radius, body.capsuleShape.Height, out _, out _);

            if (isInsideBlocks)
                return;

            float3 position = start;
            float3 correctionSpeed = new float3(direction.x, 0f, direction.y) * (wantedDistance / SimulationTime.TICK_DELTA);
            _movementStep.MoveThroughVoxels(_world, _settings, body.capsuleShape.Radius, body.capsuleShape.Height, ref position, ref correctionSpeed);
            float movedDistance = math.distance(start, position);
            bool hasMoved = movedDistance > 0f && movedDistance <= _distanceLeft[index] + DISTANCE_TOLERANCE;

            if (hasMoved == false || CanMoveWithoutOverlap(body, start, position) == false)
                return;

            body.ReplacePosition(position);
            _distanceLeft[index] = math.max(0f, _distanceLeft[index] - movedDistance);
        }

        private bool CanMoveWithoutOverlap(GameEntity body, float3 start, float3 end)
        {
            // Check both axis segments because voxel movement resolves X before Z.
            float3 corner = new(end.x, start.y, start.z);

            foreach (GameEntity other in _bodyBuffer)
            {
                if (body == other || IsAtTheSameHeight(start, body, other) == false)
                    continue;

                float minDistance = body.capsuleShape.Radius + other.capsuleShape.Radius - MovementConstants.MIN_RESOLVED_OVERLAP;
                bool canPass = IsOutsideBody(start.xz, corner.xz, other.position.Value.xz, minDistance)
                    && IsOutsideBody(corner.xz, end.xz, other.position.Value.xz, minDistance);

                if (canPass == false)
                    return false;
            }

            return true;
        }

        private bool IsOutsideBody(float2 start, float2 end, float2 center, float radius)
        {
            float2 segment = end - start;
            float lengthSquared = math.lengthsq(segment);
            float share = lengthSquared > 0f ? math.saturate(math.dot(center - start, segment) / lengthSquared) : 0f;
            float2 nearest = start + segment * share;

            return math.distancesq(nearest, center) >= radius * radius;
        }

        private bool IsAtTheSameHeight(float3 position, GameEntity body, GameEntity other)
        {
            return _bodySeparation.AreOverlappingVertically(position.y, body.capsuleShape.Height, other.position.Value.y, other.capsuleShape.Height);
        }
    }
}
