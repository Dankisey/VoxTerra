using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Client.Presentation.Creatures
{
    public sealed class CreatureAssembler
    {
        private readonly Zenject.DiContainer _container;
        private const float NATURAL_SCALE = 1f;

        private readonly int _tintId = Shader.PropertyToID(ShaderPropertyNames.TINT);

        private readonly Material _material;
        private readonly GameObjectFactory _objects;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly BonePlacement _bonePlacement;
        private readonly DodgePose _dodgePose;
        private readonly CreatureLayerOrderFactory _creatureLayerOrderFactory;
        private readonly CreatureLegLayout _creatureLegLayout;
        private readonly CreatureWingFinder _creatureWingFinder;
        private readonly FootCadence _footCadence;
        private readonly FootGroundQuery _footGroundQuery;
        private readonly FootLegIndices _footLegIndices;
        private readonly FootMotion _footMotion;
        private readonly FootMotionMath _footMotionMath;
        private readonly FootPairTargets _footPairTargets;
        private readonly FootReach _footReach;
        private readonly FootReachLimit _footReachLimit;
        private readonly FootStepper _footStepper;
        private readonly FootTurnRules _footTurnRules;
        private readonly GenericPoseLayerOrder _genericPoseLayerOrder;
        private readonly GroundWingSupportPose _groundWingSupportPose;
        private readonly HumanRestSizeReader _humanRestSizeReader;
        private readonly MovementStep _movementStep;
        private readonly PairGroundProbe _pairGroundProbe;
        private readonly StepLayoutCalculator _stepLayoutCalculator;
        private readonly WallPawPlacement _wallPawPlacement;
        private readonly BoneBlender _boneBlender;

        public CreatureAssembler(Material material, GameObjectFactory objects,
            BonePlacement bonePlacementDependency,
            CreatureLayerOrderFactory creatureLayerOrderFactoryDependency,
            CreatureLegLayout creatureLegLayoutDependency,
            CreatureWingFinder creatureWingFinderDependency,
            FootCadence footCadenceDependency,
            FootGroundQuery footGroundQueryDependency,
            FootLegIndices footLegIndicesDependency,
            FootMotion footMotionDependency,
            FootMotionMath footMotionMathDependency,
            FootPairTargets footPairTargetsDependency,
            FootReach footReachDependency,
            FootReachLimit footReachLimitDependency,
            FootStepper footStepperDependency,
            FootTurnRules footTurnRulesDependency,
            GenericPoseLayerOrder genericPoseLayerOrderDependency,
            GroundWingSupportPose groundWingSupportPoseDependency,
            HumanRestSizeReader humanRestSizeReaderDependency,
            MovementStep movementStepDependency,
            PairGroundProbe pairGroundProbeDependency,
            StepLayoutCalculator stepLayoutCalculatorDependency,
            WallPawPlacement wallPawPlacementDependency,
            BoneBlender boneBlenderDependency,
            DodgePose dodgePoseDependency,
            Zenject.DiContainer container
        )
        {
            _container = container;
            _boneBlender = boneBlenderDependency;
            _bonePlacement = bonePlacementDependency;
            _dodgePose = dodgePoseDependency;
            _creatureLayerOrderFactory = creatureLayerOrderFactoryDependency;
            _creatureLegLayout = creatureLegLayoutDependency;
            _creatureWingFinder = creatureWingFinderDependency;
            _footCadence = footCadenceDependency;
            _footGroundQuery = footGroundQueryDependency;
            _footLegIndices = footLegIndicesDependency;
            _footMotion = footMotionDependency;
            _footMotionMath = footMotionMathDependency;
            _footPairTargets = footPairTargetsDependency;
            _footReach = footReachDependency;
            _footReachLimit = footReachLimitDependency;
            _footStepper = footStepperDependency;
            _footTurnRules = footTurnRulesDependency;
            _genericPoseLayerOrder = genericPoseLayerOrderDependency;
            _groundWingSupportPose = groundWingSupportPoseDependency;
            _humanRestSizeReader = humanRestSizeReaderDependency;
            _movementStep = movementStepDependency;
            _pairGroundProbe = pairGroundProbeDependency;
            _stepLayoutCalculator = stepLayoutCalculatorDependency;
            _wallPawPlacement = wallPawPlacementDependency;
            _material = material;
            _objects = objects ?? throw new ArgumentNullException(nameof(objects));
        }

        public CreatureBody Assemble(CreatureSpecies species, Vector3 feetPosition, Quaternion rotation, CombatantRenderParts renderParts = null)
        {
            renderParts ??= new CombatantRenderParts();
            GameObject root = new GameObject(species.SpeciesName);
            root.transform.SetPositionAndRotation(feetPosition, rotation);
            GameObjectLease model = null;

            try
            {
                model = _objects.Create(species.Model, root.transform);
                Renderer[] modelRenderers = model.Instance.GetComponentsInChildren<Renderer>(true);

                return AssembleBody(species, root, renderParts).WithModel(model, modelRenderers);
            }
            catch
            {
                renderParts.RemoveDescendantsOf(root.transform);
                model?.Dispose();

                if (Application.isPlaying)
                    Object.Destroy(root);
                else
                    Object.DestroyImmediate(root);

                throw;
            }
        }

        private CreatureBody AssembleBody(CreatureSpecies species, GameObject root, CombatantRenderParts renderParts)
        {
            CreatureRigView rig = root.AddComponent<CreatureRigView>();
            _container.Inject(rig);
            rig.Bind(species.Rig);

            List<MeshRenderer> renderers = new List<MeshRenderer>();
            Transform torso = null;

            foreach (CreaturePart part in species.Parts)
            {
                MeshRenderer renderer = CreatePart(rig, part, renderParts);

                if (renderer != null)
                {
                    renderers.Add(renderer);

                    if (part.Binding == CreaturePartBinding.FittedHumanoidTorso)
                        torso = renderer.transform;
                }
            }

            LegPairLayout[] pairs = _creatureLegLayout.PairsOf(
                rig,
                NATURAL_SCALE,
                species.Animation,
                species.BodyFront,
                species.BodyBack,
                species.BodyHalfWidth,
                out CreatureBone[] footBones
            );

            FootPlacement feet = new FootPlacement(species.Gaits, footBones,
                footCadenceDependency: _footCadence,
                footGroundQueryDependency: _footGroundQuery,
                footLegIndicesDependency: _footLegIndices,
                footMotionDependency: _footMotion,
                footMotionMathDependency: _footMotionMath,
                footPairTargetsDependency: _footPairTargets,
                footReachDependency: _footReach,
                footReachLimitDependency: _footReachLimit,
                footStepperDependency: _footStepper,
                footTurnRulesDependency: _footTurnRules,
                movementStepDependency: _movementStep,
                pairGroundProbeDependency: _pairGroundProbe,
                stepLayoutCalculatorDependency: _stepLayoutCalculator,
                bonePlacementDependency: _bonePlacement,
                dodgePoseDependency: _dodgePose
            );
            int rearPair = pairs.Length - 1;
            Vector3 rearJoint = _creatureLegLayout.JointRestOf(rig, rearPair);
            CreatureBody body = new CreatureBody(species: species,
                root: root, rig: rig,
                feet: feet, pairs: pairs, footBones: footBones,
                rearJointRest: rearJoint, renderers: renderers, renderParts: renderParts,
                bonePlacementDependency: _bonePlacement,
                creatureLayerOrderFactoryDependency: _creatureLayerOrderFactory,
                footMotionMathDependency: _footMotionMath,
                genericPoseLayerOrderDependency: _genericPoseLayerOrder,
                groundWingSupportPoseDependency: _groundWingSupportPose,
                movementStepDependency: _movementStep,
                wallPawPlacementDependency: _wallPawPlacement,
                boneBlenderDependency: _boneBlender
            );

            if (torso != null)
            {
                body.WithTorso(new HumanoidTorsoBinding(rig, torso, humanRestSizeReaderDependency: _humanRestSizeReader));
                body.FitTorso();
            }

            List<CreatureLimb> wings = _creatureWingFinder.WingsOf(species.Rig);
            bool hasTail = rig.BoneOf(CreatureBone.Tail) != null;

            if (hasTail)
                body.WithTail(new TailMotion(footMotionMathDependency: _footMotionMath, movementStepDependency: _movementStep));

            if (wings.Count == 0 || species.Wings == null)
                return body;

            WingMotion wingMotion = new WingMotion(species.Wings, wings, footMotionMathDependency: _footMotionMath);
            List<CreatureLimb> legs = _creatureLegLayout.LegsOf(species.Rig);
            FlightAttitude flight = new FlightAttitude(species.Wings, _creatureWingFinder.WingRootsMiddleOf(rig, wings), legs, footMotionMathDependency: _footMotionMath);

            return body.WithWings(wingMotion, flight);
        }

        private MeshRenderer CreatePart(CreatureRigView rig, CreaturePart part, CombatantRenderParts renderParts)
        {
            Transform bone = rig.BoneOf(part.Bone);

            if (bone == null)
                return null;

            GameObject partObject = new GameObject(part.Name);
            MeshRenderer renderer = partObject.AddComponent<MeshRenderer>();

            partObject.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            renderer.sharedMaterial = _material;

            _properties.Clear();
            _properties.SetColor(_tintId, part.Tint);
            renderer.SetPropertyBlock(_properties);

            if (part.Binding == CreaturePartBinding.FittedHumanoidTorso)
                partObject.transform.SetParent(rig.transform, false);
            else
                _bonePlacement.Apply(partObject.transform, bone, rig.RestRotationOf(part.Bone), part.Offset, part.Rotation);

            renderParts.Add(renderer, RenderPartKind.Body, part.Bone);

            return renderer;
        }
    }
}
