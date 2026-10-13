using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures.Poses;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Состояние позы существа: часы, слои и единый сборщик от покоя.</summary>
    public sealed class CreaturePose
    {
        private readonly CreatureBody _body;
        private readonly PoseComposer _composer = new PoseComposer();
        private readonly CreatureBodyLayer _bodyLayer;
        private readonly CreatureTailLayer _tailLayer;
        private readonly CreatureActionLayer _actionLayer;
        private readonly CreatureIdleLayer _idleLayer;
        private readonly CreatureStaggerHeadLayer _headLayer;
        private readonly CreatureStepperLayer _stepperLayer;
        private readonly CreatureSwimLayer _swimLayer;
        private IPoseLayer[] _layers;
        private PoseLayerKind[] _appliedLayerOrder;
        private PoseFrame _lastFrame;
        private bool _hasFrame;

        public CreaturePose(CreatureBody body)
        {
            _body = body;
            _bodyLayer = new CreatureBodyLayer(body);
            _tailLayer = new CreatureTailLayer(body);
            _actionLayer = new CreatureActionLayer(body);
            _idleLayer = new CreatureIdleLayer(body.Idle);
            _headLayer = new CreatureStaggerHeadLayer(body.HeadStagger);
            _stepperLayer = new CreatureStepperLayer(body);
            _swimLayer = new CreatureSwimLayer(body);
            RefreshLayers();
        }

        public IReadOnlyList<IPoseLayer> Layers => _layers;

        public void Drive(bool isGrounded, in PoseClock clock, IWorld world, bool isStaggered, StaggerHeadSettings headSettings, bool isSwimming)
        {
            RefreshLayers();
            float deltaTime = clock.DeltaTime;
            Transform root = _body.Rig.transform;
            isGrounded = isGrounded && isSwimming == false;
            _body.Swim.Advance(isSwimming, root.position, deltaTime, _body.Species.Swim);
            _body.Feet.Update(root.position, root.rotation, _body.Pairs, isGrounded, deltaTime, world, _body.Species.Animation);
            AdvanceIdle(isGrounded, isStaggered, deltaTime);
            _bodyLayer.Advance(isGrounded, deltaTime);

            if (_body.HasTail)
                _body.Tail.Advance(_body, deltaTime);

            _body.Idle.PreparePose(_body);

            if (headSettings != null)
                _body.HeadStagger.Advance(isStaggered, deltaTime, headSettings);
            else
                _body.HeadStagger.Reset(_body.Rig);

            PoseFrame frame = new PoseFrame(_body.Rig, world, clock);
            _composer.Compose(_layers, frame);
            _bodyLayer.RememberAfterComposition();
            _lastFrame = frame;
            _hasFrame = true;
            _body.FitTorso();
        }

        /// <summary>Мёртвое тело сохраняет кадр; снимается только покачивание головы тем же сборщиком.</summary>
        public void ResetStaggerHead()
        {
            _body.HeadStagger.Reset(_body.Rig);

            if (_hasFrame)
                _composer.ComposeSingleBone(CreatureBone.Head, _layers, _lastFrame);
        }

        private void AdvanceIdle(bool isGrounded, bool isStaggered, float deltaTime)
        {
            float3 velocity = _body.Feet.BodyVelocity;
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            float breathSeconds = _body.Species.BreathSeconds;
            _body.BreathSeconds = (_body.BreathSeconds + deltaTime) % breathSeconds;
            _body.Idle.Advance(_body.Species.Idle, speed, isGrounded, _body.IsPerformingAction, isStaggered, deltaTime);
        }

        private void RefreshLayers()
        {
            PoseLayerKind[] order = _body.Species.LayerOrder;

            if (_layers != null && HasSameOrder(order))
                return;

            _appliedLayerOrder = order == null ? null : (PoseLayerKind[])order.Clone();

            if (GenericPoseLayerOrder.IsComplete(order, CreatureSpecies.DefaultLayerOrder()) == false)
            {
                Debug.LogError("CreatureSpecies: pose layer order must list each creature layer exactly once; using the default order.");
                order = CreatureSpecies.DefaultLayerOrder();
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
                _ => throw new System.ArgumentOutOfRangeException(nameof(kind), kind, "Unknown creature pose layer.")
            };
        }
    }
}
