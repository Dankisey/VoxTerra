using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Mobs;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Creatures
{
    [TestFixture]
    public sealed class GoblinPresentationTests
    {
        private const ushort ACTION_ID = 302;
        private const ushort BOW_WEAPON_ID = 2;
        private const uint START_TICK = 100u;
        private const int PHASE_TICKS = 20;
        private const float HEIGHT = 1.65f;
        private const float SPEED = 30f;
        private const float GRAVITY = -16f;
        private const float EPSILON = 0.0001f;

        private readonly List<Object> _created = new List<Object>();
        private CombatCatalog _combat;
        private ActionPresentationCatalog _presentation;
        private ProjectileDefinition _arrow;
        private CharacterAnimationSettings _animation;
        private readonly BowAim _bowAim;
        private readonly BowAnimationFactory _bowAnimationFactory;
        private readonly BowMotion _bowMotion;
        private readonly CharacterAnimationSettingsFactory _characterAnimationSettingsFactory;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly CreatureSpeciesValidator _creatureSpeciesValidator;
        private readonly MobActionInputReader _mobActionInputReader;
        private readonly PoseTrackFactory _poseTrackFactory;
        private readonly PoseTrackSampler _poseTrackSampler;
        private readonly ProjectileDefinition.ProjectileDefinitionCreator _projectileDefinitionCreator;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public GoblinPresentationTests()
        {
            _bowAim = _testComposition.Get<BowAim>();
            _bowAnimationFactory = _testComposition.Get<BowAnimationFactory>();
            _bowMotion = _testComposition.Get<BowMotion>();
            _characterAnimationSettingsFactory = _testComposition.Get<CharacterAnimationSettingsFactory>();
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _creatureSpeciesValidator = _testComposition.Get<CreatureSpeciesValidator>();
            _mobActionInputReader = _testComposition.Get<MobActionInputReader>();
            _poseTrackFactory = _testComposition.Get<PoseTrackFactory>();
            _poseTrackSampler = _testComposition.Get<PoseTrackSampler>();
            _projectileDefinitionCreator = _testComposition.Get<ProjectileDefinition.ProjectileDefinitionCreator>();
            _projectileLaunchCreator = _testComposition.Get<ProjectileLaunchCreator>();
            _projectileLaunchPoint = _testComposition.Get<ProjectileLaunchPoint>();
        }

        [SetUp]
        public void SetUp()
        {
            _arrow = Keep(_projectileDefinitionCreator.Create(1, SPEED, GRAVITY, 0.03f));
            ActionInstructionData instruction = new ActionInstructionData(null, new SelfCombatTargetingData(), new SpawnProjectileCombatEffectData(_arrow));
            CombatActionDefinition action = Keep(
                _combatActionDefinitionCreator.Create(ACTION_ID, instruction)
                .WithWindupTicks(PHASE_TICKS).WithActiveTicks(PHASE_TICKS).WithRecoveryTicks(PHASE_TICKS));
            _combat = Keep(ScriptableObject.CreateInstance<CombatCatalog>());
            _combat.ApplyDefinitionsForAuthoring(new CombatCatalogData().WithActions(action));
            _presentation = Keep(ScriptableObject.CreateInstance<ActionPresentationCatalog>());
            Vector3 bowHand = new Vector3(0.44f, 1.1f, 0.55f);
            Vector3 guard = new Vector3(0.4f, 1.1f, 0.45f);
            Vector3 drawn = new Vector3(0.4f, 1.1f, -0.05f);
            Vector3 released = new Vector3(0.4f, 1.1f, 0.6f);
            PoseTrack track = Keep(
                _poseTrackFactory.Create(
                BowPhase(bowHand, guard, drawn),
                BowPhase(bowHand, drawn, drawn),
                BowPhase(bowHand, drawn, released),
                BowPhase(bowHand, released, guard)
            ));
            BowAnimation bow = Keep(_bowAnimationFactory.Create(track));
            _presentation.ApplyPoseForAuthoring(action, bow);
            _animation = Keep(_characterAnimationSettingsFactory.CreateDefault());
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        [Test]
        public void Windup_DrawsTheString_AndActiveReleasesIt()
        {
            BowSample drawStart = Sample(CombatActionPhase.Windup, START_TICK, out CombatActionPhase drawPhase);
            BowSample drawEnd = Sample(CombatActionPhase.Windup, START_TICK + PHASE_TICKS, out CombatActionPhase _);
            BowSample releaseStart = Sample(CombatActionPhase.Active, START_TICK, out CombatActionPhase releasePhase);
            BowSample releaseEnd = Sample(CombatActionPhase.Active, START_TICK + PHASE_TICKS, out CombatActionPhase _);

            Assert.That(drawPhase, Is.EqualTo(CombatActionPhase.Draw));
            Assert.That(releasePhase, Is.EqualTo(CombatActionPhase.Release));
            Assert.That(_bowMotion.DrawLength(drawEnd), Is.GreaterThan(_bowMotion.DrawLength(drawStart) + 0.4f));
            Assert.That(_bowMotion.DrawLength(releaseEnd), Is.LessThan(_bowMotion.DrawLength(releaseStart) - 0.4f));
        }

        [Test]
        public void StaggerAndUnknownActions_HaveNoDrawnBowPose()
        {
            CombatActionState stagger = State(CombatActionPhase.Stagger);
            CombatActionState unknown = State(CombatActionPhase.Windup);
            unknown.DefinitionId = 999;

            Assert.That(TrySample(stagger, START_TICK, 0f, out BowSample _), Is.False);
            Assert.That(TrySample(unknown, START_TICK, 0f, out BowSample _), Is.False);
        }

        [Test]
        public void LatePhaseStart_ClampsPoseToTheStart_AndUsesTheActionProjectile()
        {
            CombatActionState action = State(CombatActionPhase.Windup);
            bool hasPose = TrySample(action, START_TICK - 1, 0.9f, out BowSample early);
            ProjectileDefinition projectile = _mobActionInputReader.ProjectileOf(_combat.Definitions.ActionById(ACTION_ID));
            BowSample start = Sample(CombatActionPhase.Windup, START_TICK, out CombatActionPhase _);

            Assert.That(hasPose, Is.True);
            Assert.That(math.distance(early.StringHand, start.StringHand), Is.LessThan(EPSILON));
            Assert.That(projectile, Is.SameAs(_arrow));
        }

        [TestCase(-4f)]
        [TestCase(1.1f)]
        [TestCase(10f)]
        public void BowPitch_MatchesTheActualServerLaunch(float targetHeight)
        {
            const float DISTANCE = 14f;
            float3 point = new float3(0f, targetHeight, DISTANCE);
            EmptyWorld world = new EmptyWorld();
            float pitch = _bowAim.PitchOf(_bowAim.LaunchDirectionOf(world, float3.zero, HEIGHT, point, math.forward(), _arrow));
            float3 chest = _projectileLaunchPoint.AtChestOf(float3.zero, HEIGHT);
            ProjectileLaunch launch = _projectileLaunchCreator.FromBody(world, _arrow, float3.zero, HEIGHT, point, point - chest, _arrow.Speed);
            float wanted = -math.atan2(launch.Velocity.y, math.length(launch.Velocity.xz));

            Assert.That(pitch, Is.EqualTo(wanted).Within(EPSILON));
        }

        [TestCase(0f, 0f, 1f)]
        [TestCase(90f, -89.999f, 1f)]
        [TestCase(-135f, 89.999f, 1f)]
        [TestCase(180f, -90f, 0f)]
        [TestCase(-90f, 90f, 0f)]
        public void BowAndArrow_AlignWithLaunchEvenAtVerticalAim(float yawDegrees, float pitchDegrees, float draw)
        {
            BowSample sample = Sample(CombatActionPhase.Windup, START_TICK + (uint)(PHASE_TICKS * draw), out CombatActionPhase _);
            const float SCALE = 0.85f;
            BowSample scaled = new BowSample(sample.BowHand * SCALE, sample.StringHand * SCALE,
                sample.BowUp, sample.BowRoll, sample.Lean, sample.Twist, sample.HeadPitch);
            float yaw = math.radians(yawDegrees);
            float pitch = math.radians(pitchDegrees);
            Quaternion rotation = _bowAim.AimRotationOf(scaled, yaw, pitch);
            Vector3 expected = (Quaternion)math.mul(quaternion.RotateY(yaw), quaternion.RotateX(pitch)) * Vector3.forward;
            Vector3 actual = rotation * (Vector3)_bowMotion.AimDirection(scaled);
            Vector3 up = rotation * (Vector3)scaled.BowUp;
            Quaternion weapon = rotation * (Quaternion)_bowMotion.WeaponRotation(scaled);

            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(EPSILON));
            Assert.That(Vector3.Distance(weapon * Vector3.forward, expected), Is.LessThan(EPSILON));
            Assert.That(math.abs(Vector3.Dot(actual, up)), Is.LessThan(EPSILON));
        }

        [Test]
        public void GoblinBody_IsLow_HasSeparateBootsOnTheGround_AndOneCompleteTorso()
        {
            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(GoblinContentBuilder.SPECIES_PATH);
            Assert.That(species, Is.Not.Null, "Build GoblinContentBuilder.Create before checking its content.");
            List<string> errors = new List<string>();
            Assert.That(_creatureSpeciesValidator.TryValidate(species, errors), Is.True, string.Join("; ", errors));

            using (GameObjectFactory objects = new GameObjectFactory(new PreloadedAssetsLoader()))
            {
                CreatureBody body = new CreatureAssembler(null, objects,
                    bonePlacementDependency: _testComposition.Get<BonePlacement>(),
                    creatureLayerOrderFactoryDependency: _testComposition.Get<CreatureLayerOrderFactory>(),
                    creatureLegLayoutDependency: _testComposition.Get<CreatureLegLayout>(),
                    creatureWingFinderDependency: _testComposition.Get<CreatureWingFinder>(),
                    footCadenceDependency: _testComposition.Get<FootCadence>(),
                    footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(),
                    footLegIndicesDependency: _testComposition.Get<FootLegIndices>(),
                    footMotionDependency: _testComposition.Get<FootMotion>(),
                    footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                    footPairTargetsDependency: _testComposition.Get<FootPairTargets>(),
                    footReachDependency: _testComposition.Get<FootReach>(),
                    footReachLimitDependency: _testComposition.Get<FootReachLimit>(),
                    footStepperDependency: _testComposition.Get<FootStepper>(),
                    footTurnRulesDependency: _testComposition.Get<FootTurnRules>(),
                    genericPoseLayerOrderDependency: _testComposition.Get<GenericPoseLayerOrder>(),
                    groundWingSupportPoseDependency: _testComposition.Get<GroundWingSupportPose>(),
                    humanRestSizeReaderDependency: _testComposition.Get<HumanRestSizeReader>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(),
                    stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(),
                    wallPawPlacementDependency: _testComposition.Get<WallPawPlacement>(),
                    boneBlenderDependency: _testComposition.Get<BoneBlender>(),
                    dodgePoseDependency: _dodgePose,
                    container: new AuthoringComposition().Container
                ).Assemble(species, Vector3.zero, Quaternion.identity);

                try
                {
                    MeshRenderer head = body.Renderers[0];
                    Assert.That(head.bounds.max.y, Is.InRange(1.42f, 1.56f));
                    Assert.That(body.Renderers.Count, Is.EqualTo(CharacterCatalogLimits.MAIN_SLOT_COUNT));
                    Assert.That(head.bounds.size.x, Is.GreaterThan(body.Renderers[1].bounds.size.x));
                    Assert.That(body.Renderers[1].transform.parent, Is.SameAs(body.Rig.transform));
                    Assert.That(body.Renderers[4].bounds.min.y, Is.EqualTo(0f).Within(EPSILON));
                    Assert.That(body.Renderers[5].bounds.min.y, Is.EqualTo(0f).Within(EPSILON));
                    Bounds left = body.Renderers[4].bounds;
                    Bounds right = body.Renderers[5].bounds;
                    float gap = Mathf.Max(left.min.x, right.min.x) - Mathf.Min(left.max.x, right.max.x);
                    Assert.That(gap, Is.GreaterThan(0.07f), "Both feet need a visible gap in the standing pose.");
                    Assert.That(body.Root.GetComponentsInChildren<Animator>(true), Is.Empty);
                    Assert.That(body.Feet.LegCount, Is.EqualTo(2));
                }
                finally
                {
                    body.Destroy();
                }
            }
        }

        private BowSample Sample(CombatActionPhase phase, uint tick, out CombatActionPhase bowPhase)
        {
            bowPhase = _mobActionInputReader.ActionInputOf(State(phase), BOW_WEAPON_ID, isBow: true).VisiblePhase;
            bool hasPose = TrySample(State(phase), tick, 0f, out BowSample sample);
            Assert.That(hasPose, Is.True);

            return sample;
        }

        private bool TrySample(in CombatActionState state, uint tick, float alpha, out BowSample sample)
        {
            ActionPoseSampler sampler = new ActionPoseSampler(_combat, _presentation, _animation,
                actionMotionFinderDependency: _testComposition.Get<ActionMotionFinder>(),
                actionPoseTimingDependency: _testComposition.Get<ActionPoseTiming>()
            );
            bool hasMoment = sampler.TryGetBowMoment(
                _mobActionInputReader.ActionInputOf(state, BOW_WEAPON_ID, isBow: true), tick, alpha, out PoseTrackMoment moment, out float _);
            sample = default(BowSample);

            if (hasMoment == false)
                return false;

            PosePartSample[] parts = new PosePartSample[_poseTrackSampler.PartCount];
            Assert.That(moment.Track.TryGetPhase(moment.PhaseIndex, out PoseTrackPhase phase), Is.True);
            _poseTrackSampler.Sample(phase, moment.PhaseShare, parts);
            sample = new BowSample(
                parts[(int)PosePart.WeaponHand],
                parts[(int)PosePart.FreeHand],
                parts[(int)PosePart.Torso],
                parts[(int)PosePart.Head]
            );

            return true;
        }

        private PoseTrackPhase BowPhase(Vector3 bowHand, Vector3 stringFrom, Vector3 stringTo)
        {
            PosePartKey bow = new PosePartKey(bowHand).WithWeapon(Vector3.up, 0f);

            return new PoseTrackPhase(
                "Bow",
                new PosePartMotion(PosePart.WeaponHand, bow, bow).WithSpace(PoseSpace.Aim),
                new PosePartMotion(PosePart.FreeHand, new PosePartKey(stringFrom), new PosePartKey(stringTo)).WithSpace(PoseSpace.Aim)
            );
        }

        private CombatActionState State(CombatActionPhase phase)
        {
            return new CombatActionState
            {
                ActionId = (ushort)CombatActionId.CreatureAttack,
                DefinitionId = ACTION_ID,
                PhaseIndex = (byte)phase,
                PhaseStartedAtTick = START_TICK,
                PhaseEndsAtTick = START_TICK + PHASE_TICKS
            };
        }

        private T Keep<T>(T value) where T : Object
        {
            _created.Add(value);

            return value;
        }

        private sealed class EmptyWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition)
            {
                return BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return false;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
