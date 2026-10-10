using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Creatures
{
    /// <summary>Настоящий лук гоблина после двух выстрелов возвращает тетиву к геометрии покоя.</summary>
    [TestFixture]
    public sealed class MobBowIdlePresentationTests
    {
        private const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Goblin/Goblin.asset";
        private const string BOW_PATH = "Assets/_Project/Settings/Creatures/Goblin/GoblinBowVisual.asset";
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string MATERIAL_PATH = "Assets/_Project/Art/Materials/Character.mat";
        private const ushort ACTION_ID = 302;
        private const uint FIRST_SHOT_TICK = 100u;
        private const uint SECOND_SHOT_TICK = 200u;
        private const float HEIGHT = 1.65f;
        private const float EPSILON = 0.0001f;

        private readonly IWorld _world = new GroundWorld();
        private GameObjectFactory _objects;
        private CreatureBody _body;
        private MobBowPose _pose;
        private CombatActionDefinition _action;
        private Transform _upperString;
        private Transform _lowerString;

        [SetUp]
        public void SetUp()
        {
            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);
            MobBowVisual bow = AssetDatabase.LoadAssetAtPath<MobBowVisual>(BOW_PATH);
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            ActionPresentationCatalog presentation = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_PATH);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
            Assert.That(species, Is.Not.Null);
            Assert.That(bow, Is.Not.Null);
            Assert.That(combat, Is.Not.Null);
            Assert.That(presentation, Is.Not.Null);
            Assert.That(material, Is.Not.Null);
            _objects = new GameObjectFactory(new PreloadedTestAssetsLoader());
            _body = new CreatureAssembler(material, _objects).Assemble(species, Vector3.zero, Quaternion.identity);
            _action = combat.Definitions.ActionById(ACTION_ID);
            MobAttackPoser attacks = new MobAttackPoser(combat, presentation, new FixedClock(), new MobAttackPoseSettings());
            _pose = new MobBowPose(_body, bow, attacks);
            _upperString = FindString("Upper String");
            _lowerString = FindString("Lower String");
        }

        [TearDown]
        public void TearDown()
        {
            // WeaponAssembly принадлежит костям: удаление всего тела безопасно и в EditMode.
            _body?.Destroy();
            _objects?.Dispose();
        }

        [TestCase(1)]
        [TestCase(60)]
        public void TwoShotsThenIdle_RestoresStraightStringInsteadOfFollowingTheFreeHand(int idleFrames)
        {
            Advance(default, FIRST_SHOT_TICK);
            Vector3 upperRest = NockOf(_upperString, false);
            Vector3 lowerRest = NockOf(_lowerString, true);

            ShootAt(FIRST_SHOT_TICK);
            ShootAt(SECOND_SHOT_TICK);

            for (int frame = 0; frame < idleFrames; frame++)
                Advance(default, SECOND_SHOT_TICK + (uint)frame + 100u);

            float upperOffset = Vector3.Distance(NockOf(_upperString, false), upperRest);
            float lowerOffset = Vector3.Distance(NockOf(_lowerString, true), lowerRest);
            TestContext.WriteLine("Idle frames: " + idleFrames + "; upper/lower nock offset: " + upperOffset + "/" + lowerOffset);
            Assert.That(upperOffset, Is.LessThan(EPSILON));
            Assert.That(lowerOffset, Is.LessThan(EPSILON));
        }

        [Test]
        public void DrawnBow_HeadLooksAtTheTarget_WhileTheBowFollowsTheLeadPoint()
        {
            // Цель сбоку, упреждение по курсу тела и выше: голова смотрит на цель, а не по курсу и вверх по дуге.
            float3 target = new float3(4f, 1.4f, 10f);
            float3 lead = new float3(0f, 3f, 12f);
            CombatActionState drawing = new CombatActionState
            {
                ActionId = (ushort)CombatActionId.CreatureAttack,
                DefinitionId = ACTION_ID,
                PhaseIndex = (byte)CombatActionPhase.Windup,
                PhaseStartedAtTick = FIRST_SHOT_TICK,
                PhaseEndsAtTick = FIRST_SHOT_TICK + (uint)_action.WindupTicks
            };

            for (int frame = 0; frame < _action.WindupTicks; frame++)
                Advance(drawing, FIRST_SHOT_TICK + (uint)frame, lead, target);

            Transform head = _body.Rig.BoneOf(CreatureBone.Head);
            Vector3 headForward = head.rotation * Quaternion.Inverse(_body.Rig.RestRotationOf(CreatureBone.Head)) * Vector3.forward;
            Vector3 toTarget = ((Vector3)target - head.position).normalized;
            Vector3 toLead = ((Vector3)lead - head.position).normalized;
            float targetAngle = Vector3.Angle(headForward, toTarget);
            float leadAngle = Vector3.Angle(headForward, toLead);
            TestContext.WriteLine("Head to target/lead: " + targetAngle + "/" + leadAngle + " degrees");
            Assert.That(targetAngle, Is.LessThan(leadAngle), "The head watches the enemy, not where the arrow will meet it.");
        }

        [Test]
        public void DrawnBow_WhileTheBodyFacesAway_TheHeadStillLooksAtTheTarget()
        {
            // Отход: корень тела смотрит прочь от цели, грудь с луком довёрнута к ней — голова не должна смотреть назад.
            float3 target = new float3(0f, 1.4f, 10f);
            _body.Rig.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            CombatActionState drawing = new CombatActionState
            {
                ActionId = (ushort)CombatActionId.CreatureAttack,
                DefinitionId = ACTION_ID,
                PhaseIndex = (byte)CombatActionPhase.Windup,
                PhaseStartedAtTick = FIRST_SHOT_TICK,
                PhaseEndsAtTick = FIRST_SHOT_TICK + (uint)_action.WindupTicks
            };

            for (int frame = 0; frame < _action.WindupTicks; frame++)
                Advance(drawing, FIRST_SHOT_TICK + (uint)frame, target, target);

            Transform head = _body.Rig.BoneOf(CreatureBone.Head);
            Vector3 headForward = head.rotation * Quaternion.Inverse(_body.Rig.RestRotationOf(CreatureBone.Head)) * Vector3.forward;
            Vector3 toTarget = ((Vector3)target - head.position).normalized;
            float angle = Vector3.Angle(Vector3.ProjectOnPlane(headForward, Vector3.up), Vector3.ProjectOnPlane(toTarget, Vector3.up));
            TestContext.WriteLine("Head to target while facing away: " + angle + " degrees");
            Assert.That(angle, Is.LessThan(20f));
        }

        [Test]
        public void SwimmingGoblin_StrokesItsHandsAndLiesAlongItsMovement()
        {
            for (int frame = 0; frame < 30; frame++)
                AdvanceInWater(default(CombatActionState), FIRST_SHOT_TICK + (uint)frame);

            Vector3 hand = _body.Rig.BoneOf(CreatureBone.LeftHand).position - _body.Rig.transform.position;

            for (int frame = 0; frame < 8; frame++)
                AdvanceInWater(default(CombatActionState), FIRST_SHOT_TICK + 30u + (uint)frame);

            Vector3 movedHand = _body.Rig.BoneOf(CreatureBone.LeftHand).position - _body.Rig.transform.position;
            Transform hips = _body.Rig.BoneOf(CreatureBone.Hips);
            Vector3 bodyUp = hips.rotation * Quaternion.Inverse(_body.Rig.RestRotationOf(CreatureBone.Hips)) * Vector3.up;
            Vector3 foot = _body.Rig.BoneOf(CreatureBone.LeftFoot).position;

            Assert.That(Vector3.Distance(hand, movedHand), Is.GreaterThan(0.05f), "кисть гребёт, а не держит свободный лук");
            Assert.That(Vector3.Dot(bodyUp, Vector3.up), Is.LessThan(0.7f), "движущийся пловец ложится вдоль поверхности");
            Assert.That(foot.y, Is.GreaterThan(_body.Rig.transform.position.y + 0.05f), "стопа не ищет дно шагателем");
        }

        [Test]
        public void SwimmingGoblin_DrawsItsBowUprightAndReturnsToSwimming()
        {
            for (int frame = 0; frame < 30; frame++)
                AdvanceInWater(default(CombatActionState), FIRST_SHOT_TICK + (uint)frame);

            CombatActionState draw = new CombatActionState
            {
                ActionId = (ushort)CombatActionId.CreatureAttack,
                DefinitionId = ACTION_ID,
                PhaseIndex = (byte)CombatActionPhase.Windup,
                PhaseStartedAtTick = SECOND_SHOT_TICK,
                PhaseEndsAtTick = SECOND_SHOT_TICK + (uint)_action.WindupTicks
            };

            for (int frame = 0; frame <= _action.WindupTicks; frame++)
                AdvanceInWater(draw, SECOND_SHOT_TICK + (uint)frame);

            Transform hips = _body.Rig.BoneOf(CreatureBone.Hips);
            Vector3 bodyUp = hips.rotation * Quaternion.Inverse(_body.Rig.RestRotationOf(CreatureBone.Hips)) * Vector3.up;
            float drawnString = math.abs(NockOf(_upperString, false).z);
            Assert.That(Vector3.Dot(bodyUp, Vector3.up), Is.GreaterThan(0.8f), "стрелок выпрямляется и освобождает руки");
            Assert.That(drawnString, Is.GreaterThan(0.05f), "настоящая тетива натянута");

            for (int frame = 0; frame < 30; frame++)
                AdvanceInWater(default(CombatActionState), SECOND_SHOT_TICK + 100u + (uint)frame);

            bodyUp = hips.rotation * Quaternion.Inverse(_body.Rig.RestRotationOf(CreatureBone.Hips)) * Vector3.up;
            Assert.That(Vector3.Dot(bodyUp, Vector3.up), Is.LessThan(0.7f), "после выстрела снова плывёт");
        }

        [Test]
        public void ClimbingGoblin_KeepsBothHandsOnTheWallDuringItsClimbCycle()
        {
            MovementBody shape = new MovementBody { Radius = 0.28f, Height = 1.32f };
            ClimbState climb = new ClimbState { Mode = ClimbMode.Climbing, Wall = ClimbWallSide.PositiveZ };
            IWorld wall = new WallWorld();
            _body.Root.transform.position = new Vector3(0.5f, 1f, 1f - shape.Radius);

            for (int frame = 0; frame < 90; frame++)
            {
                _body.Root.transform.position += Vector3.up * 2f * SimulationTime.TICK_DELTA;
                float3 aim = (float3)_body.Root.transform.position + new float3(0f, 1f, 10f);
                _pose.Advance(default(CombatActionState), aim, aim, shape, false, false, float3.zero,
                    false, climb, FIRST_SHOT_TICK + (uint)frame, 0f, SimulationTime.TICK_DELTA, wall);

                if (frame < 30)
                    continue;

                Assert.That(_body.Rig.BoneOf(CreatureBone.LeftHand).position.z, Is.EqualTo(1f).Within(0.12f),
                    "левая кисть маленького гоблина держит стену, кадр " + frame);
                Assert.That(_body.Rig.BoneOf(CreatureBone.RightHand).position.z, Is.EqualTo(1f).Within(0.12f),
                    "правая кисть маленького гоблина держит стену, кадр " + frame);
            }
        }

        private void AdvanceInWater(in CombatActionState action, uint tick)
        {
            const float SPEED = 3f;
            _body.Root.transform.position += Vector3.forward * SPEED * SimulationTime.TICK_DELTA;
            MovementBody shape = new MovementBody { Radius = 0.28f, Height = 1.32f };
            float3 aim = (float3)_body.Root.transform.position + new float3(0f, 1f, 10f);
            _pose.Advance(action, aim, aim, shape, false, false, float3.zero, true, default(ClimbState),
                tick, 0f, SimulationTime.TICK_DELTA, _world);
        }

        private void ShootAt(uint start)
        {
            uint tick = AdvancePhase(CombatActionPhase.Windup, start, _action.WindupTicks);
            tick = AdvancePhase(CombatActionPhase.Active, tick, _action.ActiveTicks);
            AdvancePhase(CombatActionPhase.Recovery, tick, _action.RecoveryTicks);
        }

        private uint AdvancePhase(CombatActionPhase phase, uint start, int ticks)
        {
            CombatActionState action = new CombatActionState
            {
                ActionId = (ushort)CombatActionId.CreatureAttack,
                DefinitionId = ACTION_ID,
                PhaseIndex = (byte)phase,
                PhaseStartedAtTick = start,
                PhaseEndsAtTick = start + (uint)ticks
            };

            for (int index = 0; index <= ticks; index++)
                Advance(action, start + (uint)index);

            return start + (uint)ticks;
        }

        private void Advance(in CombatActionState action, uint tick)
        {
            Advance(action, tick, new float3(0f, 1f, 10f), new float3(0f, 1f, 10f));
        }

        private void Advance(in CombatActionState action, uint tick, float3 aimPoint, float3 lookPoint)
        {
            MovementBody shape = new MovementBody { Radius = 0.28f, Height = HEIGHT };
            _pose.Advance(action, aimPoint, lookPoint, shape, true, false,
                float3.zero, false, default(ClimbState), tick, 0f, SimulationTime.TICK_DELTA, _world);
        }

        private Transform FindString(string name)
        {
            foreach (Transform child in _body.Root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                    return child;
            }

            Assert.Fail("The real bow has no " + name + ".");

            return null;
        }

        private static Vector3 NockOf(Transform segment, bool isUpperEnd)
        {
            float sign = isUpperEnd ? 1f : -1f;

            return segment.localPosition + segment.localRotation * Vector3.up * (segment.localScale.y * 0.5f * sign);
        }

        private sealed class FixedClock : ISimulationClock
        {
            public uint Tick => FIRST_SHOT_TICK;
            public float Alpha => 0f;
        }

        private sealed class GroundWorld : IWorld
        {
            public bool IsResident(int3 chunkCoordinate) => true;
            public BlockType GetBlock(int3 position) => position.y < 0 ? BlockType.Stone : BlockType.Air;
            public bool IsSolid(int3 position) => position.y < 0;
        }

        private sealed class WallWorld : IWorld
        {
            public bool IsResident(int3 chunkCoordinate) => true;
            public BlockType GetBlock(int3 position) => IsSolid(position) ? BlockType.Stone : BlockType.Air;
            public bool IsSolid(int3 position) => position.y < 0 || position.z == 1;
        }
    }
}
