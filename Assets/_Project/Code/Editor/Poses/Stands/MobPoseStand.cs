using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.CombatAction;

namespace _Project.Code.Editor.Poses.Stands
{
    public struct MobStandFrame
    {
        public CombatActionState Action;

        public float3 AimPoint;

        public float3 LookPoint;

        public bool IsGrounded;
        public bool IsStaggered;
        public float3 StepUpDirection;
        public bool IsSwimming;

        public bool IsAlert;

        public ClimbState Climb;
        public bool IsHeld;
        public bool IsThrown;

        public HandReach FreeHandReach;
    }

    public sealed class MobPoseStand : IDisposable
    {
        private readonly AuthoringComposition _composition = new AuthoringComposition();
        public const int FRAMES_PER_TICK = 2;
        public const float FRAME_SECONDS = 1f / 60f;

        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string MATERIAL_PATH = "Assets/_Project/Art/Materials/Character.mat";
        private const uint START_TICK = 1000u;

        private const float START_TIME = 10f;

        private readonly Scene _scene;
        private readonly GameObjectFactory _objects;
        private readonly CreatureBody _body;
        private readonly MobHumanoidPose _pose;
        private readonly IWorld _world;
        private readonly CharacterAnimationSettings _animation;
        private readonly MovementBody _shape;

        private MobStandFrame _frame = new MobStandFrame
        {
            IsAlert = true
        };
        private uint _tick = START_TICK;
        private int _frameIndex;
        private float _now = START_TIME;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        public MobPoseStand(IWorld world, MobStandBody mob)
        {
            _characterProportionCalculator = _composition.Get<CharacterProportionCalculator>();
            _scene = EditorSceneManager.NewPreviewScene();

            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(mob.SpeciesPath);
            _animation = species.Animation;
            _world = world;
            _shape = mob.Shape;
            MobWeaponVisual weapon = AssetDatabase.LoadAssetAtPath<MobWeaponVisual>(mob.WeaponPath);
            Presentation = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_PATH);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
            Combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);

            _objects = new GameObjectFactory(new PreloadedAssetsLoader());
            _body = new CreatureAssembler(material, _objects,
                bonePlacementDependency: _composition.Get<BonePlacement>(),
                creatureLayerOrderFactoryDependency: _composition.Get<CreatureLayerOrderFactory>(),
                creatureLegLayoutDependency: _composition.Get<CreatureLegLayout>(),
                creatureWingFinderDependency: _composition.Get<CreatureWingFinder>(),
                footCadenceDependency: _composition.Get<FootCadence>(),
                footGroundQueryDependency: _composition.Get<FootGroundQuery>(),
                footLegIndicesDependency: _composition.Get<FootLegIndices>(),
                footMotionDependency: _composition.Get<FootMotion>(),
                footMotionMathDependency: _composition.Get<FootMotionMath>(),
                footPairTargetsDependency: _composition.Get<FootPairTargets>(),
                footReachDependency: _composition.Get<FootReach>(),
                footReachLimitDependency: _composition.Get<FootReachLimit>(),
                footStepperDependency: _composition.Get<FootStepper>(),
                footTurnRulesDependency: _composition.Get<FootTurnRules>(),
                genericPoseLayerOrderDependency: _composition.Get<GenericPoseLayerOrder>(),
                groundWingSupportPoseDependency: _composition.Get<GroundWingSupportPose>(),
                humanRestSizeReaderDependency: _composition.Get<HumanRestSizeReader>(),
                movementStepDependency: _composition.Get<MovementStep>(),
                pairGroundProbeDependency: _composition.Get<PairGroundProbe>(),
                stepLayoutCalculatorDependency: _composition.Get<StepLayoutCalculator>(),
                wallPawPlacementDependency: _composition.Get<WallPawPlacement>(),
                boneBlenderDependency: new BoneBlender(bonePlacementDependency: new BonePlacement()),
                dodgePoseDependency: _dodgePose,
                container: new AuthoringComposition().Container
            ).Assemble(species, Vector3.zero, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(_body.Root, _scene);

            _pose = new MobHumanoidPose(_body, weapon, Combat, Presentation, world,
                actionMotionFinderDependency: _composition.Get<ActionMotionFinder>(),
                actionPoseTimingDependency: _composition.Get<ActionPoseTiming>(),
                bonePlacementDependency: _composition.Get<BonePlacement>(),
                bowAimDependency: _composition.Get<BowAim>(),
                bowMotionDependency: _composition.Get<BowMotion>(),
                bowStringVisualFactoryDependency: _composition.Get<BowStringVisualFactory>(),
                characterProportionCalculatorDependency: _characterProportionCalculator,
                climbHoldFinderDependency: _composition.Get<ClimbHoldFinder>(),
                climbHoldSeparatorDependency: _composition.Get<ClimbHoldSeparator>(),
                climbLimbCycleDependency: _composition.Get<ClimbLimbCycle>(),
                climbPoseBonesDependency: _composition.Get<ClimbPoseBones>(),
                climbPoseProgressDependency: _composition.Get<ClimbPoseProgress>(),
                climbTrackPhaseReaderDependency: _composition.Get<ClimbTrackPhaseReader>(),
                climbTransitionDependency: _composition.Get<ClimbTransition>(),
                combatActionStateMachineDependency: _composition.Get<CombatActionStateMachine>(),
                footMotionMathDependency: _composition.Get<FootMotionMath>(),
                footReachDependency: _composition.Get<FootReach>(),
                gripReachFactoryDependency: _composition.Get<GripReachFactory>(),
                handBonePickerDependency: _composition.Get<HandBonePicker>(),
                humanoidLayerOrderFactoryDependency: _composition.Get<HumanoidLayerOrderFactory>(),
                humanoidLayerOrderValidatorDependency: _composition.Get<HumanoidLayerOrderValidator>(),
                lookDirectionDependency: _composition.Get<LookDirection>(),
                mobActionInputReaderDependency: _composition.Get<MobActionInputReader>(),
                movementStepDependency: _composition.Get<MovementStep>(),
                overhangClearanceDependency: _composition.Get<OverhangClearance>(),
                partTurnDependency: _composition.Get<PartTurn>(),
                torsoTurnDependency: _composition.Get<TorsoTurn>(),
                wallFinderDependency: _composition.Get<WallFinder>(),
                wallGripDependency: _composition.Get<WallGrip>(),
                armReachLimiterDependency: new ArmReachLimiter(),
                boneBlenderDependency: new BoneBlender(bonePlacementDependency: new BonePlacement()),
                climbHoldBlenderDependency: new ClimbHoldBlender(),
                dodgePoseDependency: new DodgePose(footMotionMathDependency: new FootMotionMath()),
                footCadenceDependency: new FootCadence(footReachDependency: new FootReach()),
                footGroundQueryDependency: new FootGroundQuery(),
                footLegIndicesDependency: new FootLegIndices(),
                footMotionDependency: new FootMotion(
                    footGroundQueryDependency: new FootGroundQuery(),
                    footMotionMathDependency: new FootMotionMath(),
                    footReachDependency: new FootReach()
                ),
                footPairTargetsDependency: new FootPairTargets(),
                footReachLimitDependency: new FootReachLimit(),
                footStepperDependency: new FootStepper(footGroundQueryDependency: new FootGroundQuery(), footReachDependency: new FootReach()),
                footTurnRulesDependency: new FootTurnRules(),
                pairGroundProbeDependency: new PairGroundProbe(footGroundQueryDependency: new FootGroundQuery(), footReachDependency: new FootReach()),
                poseTrackSamplerDependency: new PoseTrackSampler(
                    motionCurveDependency: new MotionCurve(),
                    posePartGeometryBlenderDependency: new PosePartGeometryBlender(),
                    posePartGeometryFactoryDependency: new PosePartGeometryFactory()
                ),
                stepLayoutCalculatorDependency: new StepLayoutCalculator(
                    footCadenceDependency: new FootCadence(footReachDependency: new FootReach()),
                    footStepperDependency: new FootStepper(footGroundQueryDependency: new FootGroundQuery(), footReachDependency: new FootReach())
                ),
                posePartGeometryFactoryDependency: new PosePartGeometryFactory(),
                wallLimbReachDependency: new WallLimbReach(footReachDependency: new FootReach())
            );
        }

        public delegate void FrameChange(uint tick, ref MobStandFrame frame);

        public CombatCatalog Combat { get; }

        public Transform Root => _body.Root.transform;

        public ActionPresentationCatalog Presentation { get; }

        public uint Tick => _tick;

        public HumanoidPose Pose => _pose.Pose;

        public PoseFrame PreviewFrame => new PoseFrame(
            default(HumanoidPoseInput),
            _body.Rig,
            _characterProportionCalculator.Of(_body.Rig, _body.Rig.transform.lossyScale.y, _animation),
            0f,
            0f,
            0f,
            _world,
            _animation,
            dodgePoseShare: _pose.Pose.Body.DodgePoseShare,
            movementStepDependency: _composition.Get<MovementStep>()
        );

        public CreatureBody Body => _body;

        public void RunTicks(int ticks, FrameChange change, IPoseFrameWatcher watcher)
        {
            for (int index = 0; index < ticks * FRAMES_PER_TICK; index++)
                RunFrame(change, watcher);
        }

        public void RunFrame(FrameChange change, IPoseFrameWatcher watcher)
        {
            int frameInTick = _frameIndex % FRAMES_PER_TICK;

            if (frameInTick == 0)
            {
                _tick++;
                change(_tick, ref _frame);
            }

            DriveFrame(frameInTick, watcher);
        }

        public void Dispose()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
            _objects.Dispose();
        }

        private void DriveFrame(int frameInTick, IPoseFrameWatcher watcher)
        {
            float alpha = frameInTick / (float)FRAMES_PER_TICK;
            MobPoseFrame frame = new MobPoseFrame
            {
                Action = _frame.Action,
                AimPoint = _frame.AimPoint,
                LookPoint = _frame.LookPoint,
                Shape = _shape,
                IsGrounded = _frame.IsGrounded,
                IsStaggered = _frame.IsStaggered,
                StepUpDirection = _frame.StepUpDirection,
                IsSwimming = _frame.IsSwimming,
                IsAlert = _frame.IsAlert,
                Climb = _frame.Climb,
                IsHeld = _frame.IsHeld,
                IsThrown = _frame.IsThrown,
                FreeHandReach = _frame.FreeHandReach
            };

            _pose.Drive(frame, new PoseClock(_tick, alpha, FRAME_SECONDS, _now));
            _body.FitTorso();

            watcher?.CaptureIfDue(_frameIndex, _body.Root.transform);
            _frameIndex++;
            _now += FRAME_SECONDS;
        }
    }
}
