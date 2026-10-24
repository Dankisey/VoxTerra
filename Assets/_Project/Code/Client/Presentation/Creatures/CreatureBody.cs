using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Client.Presentation.Creatures
{
    public sealed class CreatureBody
    {
        private Renderer[] _modelRenderers;
        private GameObjectLease _model;
        private HumanoidTorsoBinding _torso;
        private readonly BonePlacement _bonePlacement;
        private readonly CreatureLayerOrderFactory _creatureLayerOrderFactory;
        private readonly FootMotionMath _footMotionMath;
        private readonly GenericPoseLayerOrder _genericPoseLayerOrder;
        private readonly GroundWingSupportPose _groundWingSupportPose;
        private readonly MovementStep _movementStep;
        private readonly WallPawPlacement _wallPawPlacement;
        private readonly BoneBlender _boneBlender;

        public CreatureBody(
            CreatureSpecies species,
            GameObject root,
            CreatureRigView rig,
            FootPlacement feet,
            LegPairLayout[] pairs,
            CreatureBone[] footBones,
            Vector3 rearJointRest,
            IReadOnlyList<MeshRenderer> renderers,
            BonePlacement bonePlacementDependency,
            CreatureLayerOrderFactory creatureLayerOrderFactoryDependency,
            FootMotionMath footMotionMathDependency,
            GenericPoseLayerOrder genericPoseLayerOrderDependency,
            GroundWingSupportPose groundWingSupportPoseDependency,
            MovementStep movementStepDependency,
            WallPawPlacement wallPawPlacementDependency,
            BoneBlender boneBlenderDependency,
            CombatantRenderParts renderParts = null
        )
        {
            _boneBlender = boneBlenderDependency;
            _bonePlacement = bonePlacementDependency;
            _creatureLayerOrderFactory = creatureLayerOrderFactoryDependency;
            _footMotionMath = footMotionMathDependency;
            _genericPoseLayerOrder = genericPoseLayerOrderDependency;
            _groundWingSupportPose = groundWingSupportPoseDependency;
            _movementStep = movementStepDependency;
            _wallPawPlacement = wallPawPlacementDependency;
            FlyingStagger = new FlyingCreatureStaggerPose(groundWingSupportPoseDependency: _groundWingSupportPose);
            RenderParts = renderParts ?? new CombatantRenderParts();
            Species = species;
            Root = root;
            Rig = rig;
            Feet = feet;
            Pairs = pairs;
            FootBones = footBones;
            RearJointRest = rearJointRest;
            Renderers = renderers;
            Pose = new CreaturePose(this,
                boneBlenderDependency: _boneBlender,
                bonePlacementDependency: _bonePlacement,
                creatureLayerOrderFactoryDependency: _creatureLayerOrderFactory,
                footMotionMathDependency: _footMotionMath,
                genericPoseLayerOrderDependency: _genericPoseLayerOrder,
                movementStepDependency: _movementStep,
                wallPawPlacementDependency: _wallPawPlacement
            );
        }

        public CreatureSpecies Species { get; }

        public CombatantRenderParts RenderParts { get; }

        public GameObject Root { get; }

        public CreatureRigView Rig { get; }
        public FootPlacement Feet { get; }

        public LegPairLayout[] Pairs { get; }

        public CreatureBone[] FootBones { get; }

        public Vector3 RearJointRest { get; }

        public IReadOnlyList<MeshRenderer> Renderers { get; }

        public CreaturePose Pose { get; }

        public float WaveWeight { get; set; } = 1f;

        public CreatureActionPose ActionPose { get; set; } = default(CreatureActionPose);

        public float BreathSeconds { get; set; }

        public bool IsPerformingAction { get; set; }

        public CreatureIdleMotion Idle { get; } = new CreatureIdleMotion();

        public CreatureSwimPose Swim { get; } = new CreatureSwimPose();

        public StaggerHeadMotion HeadStagger { get; } = new StaggerHeadMotion();

        public bool HasJaw => Rig.BoneOf(CreatureBone.Jaw) != null;

        public WingMotion Wings { get; private set; }

        public FlightAttitude Flight { get; private set; }

        public bool HasWings => Wings != null;

        public FlyingCreatureStaggerPose FlyingStagger { get; }
        public bool IsFlightRequested { get; set; }

        public GroundWingSupportPose GroundWings { get; } = new GroundWingSupportPose();

        public TailMotion Tail { get; private set; }

        public bool HasTail => Tail != null;

        public CreatureBody WithModel(GameObjectLease model, Renderer[] modelRenderers)
        {
            if (_model != null)
                throw new InvalidOperationException("The creature already owns a model instance.");

            _model = model ?? throw new ArgumentNullException(nameof(model));
            _modelRenderers = modelRenderers;

            foreach (Renderer renderer in _modelRenderers)
                RenderParts.Add(renderer, RenderPartKind.Model);

            return this;
        }

        public CreatureBody WithTorso(HumanoidTorsoBinding torso)
        {
            _torso = torso;

            return this;
        }

        public void FitTorso()
        {
            _torso?.Fit();
        }

        public CreatureBody WithWings(WingMotion wings, FlightAttitude flight)
        {
            Wings = wings;
            Flight = flight;

            return this;
        }

        public CreatureBody WithTail(TailMotion tail)
        {
            Tail = tail;

            return this;
        }

        public void ResetStaggerPose()
        {
            Pose.ResetStaggerPose();
        }

        public void Destroy()
        {
            foreach (MeshRenderer renderer in Renderers)
                RenderParts.Remove(renderer);

            if (_modelRenderers != null)
            {
                foreach (Renderer renderer in _modelRenderers)
                    RenderParts.Remove(renderer);

                _modelRenderers = null;
            }

            _model?.Dispose();
            _model = null;

            if (Root == null)
                return;

            if (Application.isPlaying)
                Object.Destroy(Root);
            else
                Object.DestroyImmediate(Root);
        }
    }
}
