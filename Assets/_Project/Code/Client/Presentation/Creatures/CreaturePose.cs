using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Creatures.Poses;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Client.Presentation.Creatures
{
    public sealed class CreaturePose
    {
        private readonly CreatureBody _body;
        private readonly PoseComposer _composer;
        private readonly CreatureBodyLayer _bodyLayer;
        private readonly CreatureTailLayer _tailLayer;
        private readonly CreatureActionLayer _actionLayer;
        private readonly CreatureIdleLayer _idleLayer;
        private readonly CreatureStaggerHeadLayer _headLayer;
        private readonly CreatureStepperLayer _stepperLayer;
        private readonly CreatureSwimLayer _swimLayer;
        private readonly OverlayPoseLayer _flightLayer;
        private readonly CreatureWingsLayer _wingLayer;
        private readonly OverlayPoseLayer _flyingStaggerLayer;
        private readonly OverlayPoseLayer _groundClearanceLayer;
        private readonly OverlayPoseLayer _groundSupportLayer;
        private readonly OverlayPoseLayer _transitionClearanceLayer;
        private readonly FrozenCreaturePoseLayer _frozenPose = new FrozenCreaturePoseLayer();
        private readonly IPoseLayer[] _frozenLayers;
        private readonly IPoseLayer[] _wingLayers;
        private readonly IPoseLayer[] _restLayers = new IPoseLayer[0];
        private readonly PoseLayerKind[] _requiredLayerOrder;
        private IPoseLayer[] _layers;
        private PoseLayerKind[] _appliedLayerOrder;
        private PoseFrame _lastFrame;
        private bool _hasFrame;
        private readonly BoneBlender _boneBlender;
        private readonly BonePlacement _bonePlacement;
        private readonly CreatureLayerOrderFactory _creatureLayerOrderFactory;
        private readonly FootMotionMath _footMotionMath;
        private readonly GenericPoseLayerOrder _genericPoseLayerOrder;
        private readonly MovementStep _movementStep;
        private readonly WallPawPlacement _wallPawPlacement;

        public CreaturePose(CreatureBody body,
            BoneBlender boneBlenderDependency,
            BonePlacement bonePlacementDependency,
            CreatureLayerOrderFactory creatureLayerOrderFactoryDependency,
            FootMotionMath footMotionMathDependency,
            GenericPoseLayerOrder genericPoseLayerOrderDependency,
            MovementStep movementStepDependency,
            WallPawPlacement wallPawPlacementDependency
        )
        {
            _boneBlender = boneBlenderDependency;
            _bonePlacement = bonePlacementDependency;
            _creatureLayerOrderFactory = creatureLayerOrderFactoryDependency;
            _footMotionMath = footMotionMathDependency;
            _genericPoseLayerOrder = genericPoseLayerOrderDependency;
            _movementStep = movementStepDependency;
            _wallPawPlacement = wallPawPlacementDependency;
            _composer = new PoseComposer(boneBlenderDependency: _boneBlender);
            _body = body;
            _bodyLayer = new CreatureBodyLayer(body, footMotionMathDependency: _footMotionMath);
            _tailLayer = new CreatureTailLayer(body);
            _actionLayer = new CreatureActionLayer(body);
            _idleLayer = new CreatureIdleLayer(body.Idle);
            _headLayer = new CreatureStaggerHeadLayer(body.HeadStagger);
            _stepperLayer = new CreatureStepperLayer(body, bonePlacementDependency: _bonePlacement, wallPawPlacementDependency: _wallPawPlacement);
            _swimLayer = new CreatureSwimLayer(body, bonePlacementDependency: _bonePlacement);
            _flightLayer = new OverlayPoseLayer(PoseLayerKind.Flight, new CreatureFlightPose(body)).WithParentAxes();
            _wingLayer = new CreatureWingsLayer(body);
            _flyingStaggerLayer = new OverlayPoseLayer(PoseLayerKind.FlyingStagger, new CreatureFlyingStaggerPose(body)).WithParentAxes();
            _groundClearanceLayer = new OverlayPoseLayer(PoseLayerKind.GroundClearance, new CreatureGroundClearancePose(body, false)).WithParentAxes();
            _groundSupportLayer = new OverlayPoseLayer(PoseLayerKind.GroundSupport, new CreatureGroundSupportPose(body)).WithParentAxes();
            _transitionClearanceLayer = new OverlayPoseLayer(PoseLayerKind.TransitionClearance, new CreatureGroundClearancePose(body, true)).WithParentAxes();
            _frozenLayers = new IPoseLayer[] { _frozenPose };
            _wingLayers = new IPoseLayer[] { _wingLayer };
            _requiredLayerOrder = HasWingDefinition() ? _creatureLayerOrderFactory.DefaultWingLayerOrder() : _creatureLayerOrderFactory.DefaultLayerOrder();
            RefreshLayers();
        }

        public IReadOnlyList<IPoseLayer> Layers => _layers;

        public bool IsGrounded { get; private set; }

        public void Drive(bool isGrounded, in PoseClock clock, IWorld world, bool isStaggered, StaggerHeadSettings headSettings, bool isSwimming)
        {
            RefreshLayers();
            float deltaTime = clock.DeltaTime;
            Transform root = _body.Rig.transform;
            IsGrounded = isGrounded && isSwimming == false;
            _body.Swim.Advance(isSwimming, root.position, deltaTime, _body.Species.Swim);
            _body.Feet.Update(root.position, root.rotation, _body.Pairs, IsGrounded, deltaTime, world, _body.Species.Animation);
            AdvanceIdle(IsGrounded, isStaggered, deltaTime);
            _bodyLayer.Advance(IsGrounded, deltaTime);
            AdvanceFlight(isStaggered, deltaTime);

            if (_body.HasTail)
                _body.Tail.Advance(_body, deltaTime);

            _body.Idle.PreparePose(_body);

            if (headSettings != null)
                _body.HeadStagger.Advance(isStaggered, deltaTime, headSettings);
            else
                _body.HeadStagger.Reset();

            PoseFrame frame = new PoseFrame(rig: _body.Rig, world: world, clock: clock, movementStepDependency: _movementStep);
            _composer.Compose(_layers, frame);
            _bodyLayer.RememberAfterComposition();
            _lastFrame = frame;
            _hasFrame = true;
            _body.FitTorso();
        }

        public void ResetStaggerHead()
        {
            _body.HeadStagger.Reset();

            if (_hasFrame)
                _composer.ComposeSingleBone(CreatureBone.Head, _layers, _lastFrame);
        }

        public void ResetStaggerPose()
        {
            if (_body.HasWings == false)
            {
                ResetStaggerHead();

                return;
            }

            CreatureRigView rig = _body.Rig;
            _frozenPose.Clear();
            Transform hips = rig.BoneOf(rig.Definition.RootBone);
            Transform head = rig.BoneOf(CreatureBone.Head);

            if (hips != null)
            {
                Vector3 position = hips.localPosition - _body.FlyingStagger.OffsetInParent;
                Quaternion rotation = hips.localRotation * Quaternion.Inverse(_body.FlyingStagger.TurnInBone);
                _frozenPose.Set(rig.Definition.RootBone,
                    new BoneTarget(position, true, rotation, true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true));
            }

            if (head != null)
            {
                Quaternion rotation = head.localRotation;

                if (_body.HeadStagger.TryGetTurn(rig, out Quaternion turn))
                    rotation *= Quaternion.Inverse(turn);

                _frozenPose.Set(CreatureBone.Head,
                    new BoneTarget(head.localPosition, true, rotation, true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true));
            }

            _body.HeadStagger.Reset();
            _body.FlyingStagger.Reset();
            PoseFrame frame = _hasFrame ? _lastFrame : new PoseFrame(rig: rig, world: null, clock: default(PoseClock), movementStepDependency: _movementStep);
            _composer.ComposeSingleBone(rig.Definition.RootBone, _frozenLayers, frame);
            _composer.ComposeSingleBone(CreatureBone.Head, _frozenLayers, frame);

            for (int index = 0; index < _body.FootBones.Length; index++)
                _composer.ComposeSingleBone(_body.FootBones[index], _restLayers, frame);

            foreach (CreatureLimb limb in rig.Definition.Limbs)
            {
                if (limb.Kind != CreatureLimbKind.Wing)
                    continue;

                for (int index = 0; index < limb.Bones.Length; index++)
                    _composer.ComposeSingleBone(limb.Bones[index], _wingLayers, frame);
            }
        }

        private void AdvanceFlight(bool isStaggered, float deltaTime)
        {
            if (_body.HasWings == false)
                return;

            bool shouldFold = isStaggered || (IsGrounded && _body.IsFlightRequested == false);
            _body.Flight.Measure(_body.Rig.transform, deltaTime);
            _body.Wings.Advance(_body.Flight.Speed, shouldFold, deltaTime);
            _body.FlyingStagger.Advance(isStaggered, IsGrounded, deltaTime, _body.Species.FlyingStagger);
            _body.FlyingStagger.RememberGround(_body.Root.transform.position.y, _body.IsFlightRequested);
        }

        private void AdvanceIdle(bool isGrounded, bool isStaggered, float deltaTime)
        {
            float3 velocity = _body.Feet.BodyVelocity;
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            float breathSeconds = _body.Species.BreathSeconds;
            _body.BreathSeconds = (_body.BreathSeconds + deltaTime) % breathSeconds;
            _body.Idle.Advance(_body.Species.Idle, speed, isGrounded, _body.IsPerformingAction, isStaggered, deltaTime);
        }

        private bool HasWingDefinition()
        {
            if (_body.Species.Wings == null)
                return false;

            foreach (CreatureLimb limb in _body.Rig.Definition.Limbs)
            {
                if (limb.Kind == CreatureLimbKind.Wing)
                    return true;
            }

            return false;
        }

        private void RefreshLayers()
        {
            PoseLayerKind[] order = _body.Species.LayerOrder;

            if (_layers != null && HasSameOrder(order))
                return;

            _appliedLayerOrder = order == null ? null : (PoseLayerKind[])order.Clone();

            if (_genericPoseLayerOrder.IsComplete(order, _requiredLayerOrder) == false)
            {
                Debug.LogError("CreatureSpecies: pose layer order must list each creature layer exactly once; using the default order.");
                order = _requiredLayerOrder;
            }

            IPoseLayer[] layers = new IPoseLayer[order.Length];

            for (int index = 0; index < order.Length; index++)
                layers[index] = LayerOf(order[index]);

            _layers = layers;
        }

        private bool HasSameOrder(PoseLayerKind[] order)
        {
            if (order == null || _appliedLayerOrder == null)
                return order == _appliedLayerOrder;

            if (order.Length != _appliedLayerOrder.Length)
                return false;

            for (int index = 0; index < order.Length; index++)
            {
                if (order[index] != _appliedLayerOrder[index])
                    return false;
            }

            return true;
        }

        private IPoseLayer LayerOf(PoseLayerKind kind)
        {
            return kind switch
            {
                PoseLayerKind.BodyMotion => _bodyLayer,
                PoseLayerKind.Tail => _tailLayer,
                PoseLayerKind.Strike => _actionLayer,
                PoseLayerKind.Idle => _idleLayer,
                PoseLayerKind.StaggerHead => _headLayer,
                PoseLayerKind.Stepper => _stepperLayer,
                PoseLayerKind.Swim => _swimLayer,
                PoseLayerKind.Flight => _flightLayer,
                PoseLayerKind.Wings => _wingLayer,
                PoseLayerKind.FlyingStagger => _flyingStaggerLayer,
                PoseLayerKind.GroundClearance => _groundClearanceLayer,
                PoseLayerKind.GroundSupport => _groundSupportLayer,
                PoseLayerKind.TransitionClearance => _transitionClearanceLayer,
                _ => throw new System.ArgumentOutOfRangeException(nameof(kind), kind, "Unknown creature pose layer.")
            };
        }
    }
}
