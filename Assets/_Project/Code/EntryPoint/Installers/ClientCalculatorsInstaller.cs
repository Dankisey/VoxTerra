#if !UNITY_SERVER
using Zenject;
using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Death;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Client.Presentation.Combat.Scatter;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Client.Presentation.Combat.Zones;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using _Project.Code.Client.Presentation.WorldDebug;
#endif
using _Project.Code.Client.UI.CombatDebug;
using _Project.Code.Client.UI.Crosshair;
using _Project.Code.Client.UI.DebugOverlay;
using _Project.Code.Client.UI.Vitals;
using _Project.Code.Client.World;

namespace _Project.Code.EntryPoint.Installers
{
    public sealed class ClientCalculatorsInstaller : Installer<ClientCalculatorsInstaller>
    {
        public override void InstallBindings()
        {
            Container.Bind<ActionMotionFinder>().AsSingle();
            Container.Bind<ActionPoseTiming>().AsSingle();
            Container.Bind<ActionVisualPhaseReader>().AsSingle();
            Container.Bind<AreaMesh>().AsSingle();
            Container.Bind<ArmReachLimiter>().AsSingle();
            Container.Bind<BodyRestPlacer>().AsSingle();
            Container.Bind<BodyZoneMeshes>().AsSingle();
            Container.Bind<BoneBlender>().AsSingle();
            Container.Bind<BonePlacement>().AsSingle();
            Container.Bind<BowAim>().AsSingle();
            Container.Bind<BowAnimationFactory>().AsSingle();
            Container.Bind<BowDrawRule>().AsSingle();
            Container.Bind<BowMotion>().AsSingle();
            Container.Bind<BowStringVisualFactory>().AsSingle();
            Container.Bind<CharacterAnimationSettingsFactory>().AsSingle();
            Container.Bind<CharacterBodyVolume>().AsSingle();
            Container.Bind<CharacterProportionCalculator>().AsSingle();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Container.Bind<ChunkBoundaryViewFactory>().AsSingle();
#endif
            Container.Bind<ChunkMeshBuilder>().AsSingle();
            Container.Bind<ClimbHoldBlender>().AsSingle();
            Container.Bind<ClimbHoldFinder>().AsSingle();
            Container.Bind<ClimbHoldSeparator>().AsSingle();
            Container.Bind<ClimbLimbCycle>().AsSingle();
            Container.Bind<ClimbPoseBones>().AsSingle();
            Container.Bind<ClimbPoseProgress>().AsSingle();
            Container.Bind<ClimbTrackPhaseReader>().AsSingle();
            Container.Bind<CombatCameraTickInterpolator>().AsSingle();
            Container.Bind<CombatDebugText>().AsSingle();
            Container.Bind<CombatantBodyLookReader>().AsSingle();
            Container.Bind<CombatantDeathRules>().AsSingle();
            Container.Bind<CombatantHeadTop>().AsSingle();
            Container.Bind<CombatantOutlinePicker>().AsSingle();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Container.Bind<CombatantShapeViewFactory>().AsSingle();
#endif
            Container.Bind<CombatantTorsoBone>().AsSingle();
            Container.Bind<CreatureActionPoseBlender>().AsSingle();
            Container.Bind<CreatureBiteMotion>().AsSingle();
            Container.Bind<CreatureLayerOrderFactory>().AsSingle();
            Container.Bind<CreatureLegLayout>().AsSingle();
            Container.Bind<CreaturePoser>().AsSingle();
            Container.Bind<CreatureSpeciesValidator>().AsSingle();
            Container.Bind<CreatureWingFinder>().AsSingle();
            Container.Bind<ColorGroupPainter>().AsSingle();
            Container.Bind<CrosshairViewFactory>().AsSingle();
            Container.Bind<DamageFlashPainter>().AsSingle();
            Container.Bind<DebugNumberFormatter>().AsSingle();
            Container.Bind<DebugOverlayFactory>().AsSingle();
            Container.Bind<DesktopKeyBindings>().AsSingle();
            Container.Bind<DodgePose>().AsSingle();
            Container.Bind<FootCadence>().AsSingle();
            Container.Bind<FootGroundQuery>().AsSingle();
            Container.Bind<FootLegIndices>().AsSingle();
            Container.Bind<FootMotion>().AsSingle();
            Container.Bind<FootMotionMath>().AsSingle();
            Container.Bind<FootPairTargets>().AsSingle();
            Container.Bind<FootReach>().AsSingle();
            Container.Bind<FootReachLimit>().AsSingle();
            Container.Bind<FootStepper>().AsSingle();
            Container.Bind<FootTurnRules>().AsSingle();
            Container.Bind<GenericPoseLayerOrder>().AsSingle();
            Container.Bind<GripReachFactory>().AsSingle();
            Container.Bind<GroundWingSupportPose>().AsSingle();
            Container.Bind<HandBonePicker>().AsSingle();
            Container.Bind<HealthBarRules>().AsSingle();
            Container.Bind<HeldBodyReach>().AsSingle();
            Container.Bind<HumanRestSizeReader>().AsSingle();
            Container.Bind<HumanoidLayerOrderFactory>().AsSingle();
            Container.Bind<HumanoidLayerOrderValidator>().AsSingle();
            Container.Bind<MobActionInputReader>().AsSingle();
            Container.Bind<MotionCurve>().AsSingle();
            Container.Bind<OverhangClearance>().AsSingle();
            Container.Bind<OwnedNetworkObjects>().AsSingle();
            Container.Bind<PairGroundProbe>().AsSingle();
            Container.Bind<PartTurn>().AsSingle();
            Container.Bind<PlayerVitalsViewFactory>().AsSingle();
            Container.Bind<PoseBoneOrderBuilder>().AsSingle();
            Container.Bind<PosePartGeometryBlender>().AsSingle();
            Container.Bind<PosePartGeometryFactory>().AsSingle();
            Container.Bind<PoseTrackFactory>().AsSingle();
            Container.Bind<PoseTrackSampler>().AsSingle();
            Container.Bind<PoseTrackValidator>().AsSingle();
            Container.Bind<PredictedHitDamage>().AsSingle();
            Container.Bind<ScatterLaunch>().AsSingle();
            Container.Bind<SeededFraction>().AsSingle();
            Container.Bind<SparkMesh>().AsSingle();
            Container.Bind<StaggerPresentationRules>().AsSingle();
            Container.Bind<StaggerStarMesh>().AsSingle();
            Container.Bind<StepLayoutCalculator>().AsSingle();
            Container.Bind<StrikeAnimationFactory>().AsSingle();
            Container.Bind<StrikeMarkerTiming>().AsSingle();
            Container.Bind<TorsoTurn>().AsSingle();
            Container.Bind<VisibleActionDefinitionFinder>().AsSingle();
            Container.Bind<WallGrip>().AsSingle();
            Container.Bind<WallLimbReach>().AsSingle();
            Container.Bind<WallPawPlacement>().AsSingle();
            Container.Bind<WeaponVisualCatalogValidator>().AsSingle();
        }
    }
}
#endif

