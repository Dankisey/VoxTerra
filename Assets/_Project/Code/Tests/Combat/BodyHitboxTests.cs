using System.Collections.Generic;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class BodyHitboxTests
    {
        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const string BAT_PATH = "Assets/_Project/Settings/Mobs/Species/Bat.asset";
        private const string GOBLIN_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const string VISUALS_PATH = "Assets/_Project/Settings/Mobs/MobVisualCatalog.asset";
        private const string MOVEMENT_PATH = "Assets/_Project/Settings/Movement/MovementSettings.asset";
        private const byte ZONE = 0;
        private const float FULL = 1f;
        private const uint TARGET_ID = 5u;

        private const float PART_TOLERANCE = 0.1f;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        [Test]
        public void WolfSnout_IsHitOutsideTheMovementCapsule()
        {
            MobSpeciesDefinition wolf = Load<MobSpeciesDefinition>(WOLF_PATH);
            CombatHitShape strikeAtSnout = Sphere(new float3(0f, 0.9f, 1.25f), 0.1f);

            bool isHitByBody = IsHit(strikeAtSnout, wolf.Hitbox);
            bool isHitByMovementCapsule = IsHit(strikeAtSnout, new BodyHitbox(wolf.Radius, wolf.Height));

            Assert.That(isHitByMovementCapsule, Is.False, "Scenario does not reproduce the issue: movement capsule already reaches the muzzle");
            Assert.That(isHitByBody, Is.True, "Hit misses the muzzle");
        }

        [Test]
        public void WolfHitbox_TurnsWithTheBody()
        {
            MobSpeciesDefinition wolf = Load<MobSpeciesDefinition>(WOLF_PATH);
            CombatHitShape strikeOnTheRight = Sphere(new float3(1.25f, 0.9f, 0f), 0.1f);
            quaternion facingRight = quaternion.RotateY(math.PI * 0.5f);

            Assert.That(IsHit(strikeOnTheRight, wolf.Hitbox, quaternion.identity), Is.False);
            Assert.That(IsHit(strikeOnTheRight, wolf.Hitbox, facingRight), Is.True);
        }

        [Test]
        public void BatWing_IsNotHit_ButItsBodyAndHeadAre()
        {
            MobSpeciesDefinition bat = Load<MobSpeciesDefinition>(BAT_PATH);
            CombatHitShape arrowAtWingTip = Sphere(new float3(1.2f, 0.35f, 0f), 0.05f);
            CombatHitShape arrowAtBody = Sphere(new float3(0f, 0.31f, -0.2f), 0.05f);
            CombatHitShape arrowAtHead = Sphere(new float3(0f, 0.4f, 0.45f), 0.05f);

            Assert.That(IsHit(arrowAtWingTip, bat.Hitbox), Is.False, "Wing no longer catches arrows in empty space");
            Assert.That(ZoneOf(arrowAtBody, bat.Hitbox), Is.EqualTo(BodyHitbox.TORSO_ZONE));
            Assert.That(ZoneOf(arrowAtHead, bat.Hitbox), Is.EqualTo(BodyHitbox.HEAD_ZONE));
        }

        [TestCase(WOLF_PATH, (ushort)1)]
        [TestCase(BAT_PATH, (ushort)2)]
        [TestCase(GOBLIN_PATH, (ushort)3)]
        public void SpeciesBoxes_MatchTheTorsoAndHeadOfTheModel(string speciesPath, ushort speciesId)
        {
            MobSpeciesDefinition species = Load<MobSpeciesDefinition>(speciesPath);
            MobVisualCatalog visuals = Load<MobVisualCatalog>(VISUALS_PATH);
            Assert.That(visuals.TryGetBody(speciesId, out CreatureSpecies body), Is.True);

            using GameObjectFactory objects = new GameObjectFactory(new PreloadedAssetsLoader());
            CreatureBody assembled = new CreatureAssembler(null, objects,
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
            ).Assemble(body, Vector3.zero, Quaternion.identity);
            Bounds torso = TorsoBoundsOf(assembled, body);
            Bounds head = HeadBoundsOf(assembled, body);
            assembled.Destroy();

            AssertBoxCovers(species.Hitbox.Torso, torso, "torso");
            AssertBoxCovers(species.Hitbox.Head, head, "head");
        }

        [Test]
        public void Player_LiesInWaterAndOnTheGlider_AndStandsOtherwise()
        {
            MovementSettings movement = Load<MovementSettings>(MOVEMENT_PATH);
            Contexts contexts = new Contexts();
            ResolvePlayerHitboxesSystem system = new ResolvePlayerHitboxesSystem(contexts, movement);
            GameEntity player = contexts.game.CreateEntity();
            player.isPlayer = true;
            player.AddCapsuleShape(0.4f, 1.9375f);

            system.Execute();
            AssertStanding(player.bodyHitbox.Value, "Standing on land");

            player.isSwimming = true;
            system.Execute();
            AssertLying(player.bodyHitbox.Value, movement.Swim.LyingHitboxCenterHeight, "Lying in water");

            player.isSwimming = false;
            player.AddGlide(new GlideState { IsOpen = true });
            system.Execute();
            AssertLying(player.bodyHitbox.Value, movement.Glide.LyingHitboxCenterHeight, "Lying on the glider");

            player.ReplaceGlide(new GlideState { IsOpen = false });
            system.Execute();
            AssertStanding(player.bodyHitbox.Value, "Standing after folding the glider");
        }

        [Test]
        public void TurnedBox_IsHitByAVerticalCapsuleOnlyWithinItsRotatedFootprint()
        {
            BodyHitbox longBody = new BodyHitbox(new BodyBox(new float3(0f, 0.5f, 0f), new float3(0.4f, 1f, 2f)), default);
            quaternion facingRight = quaternion.RotateY(math.PI * 0.5f);
            CombatHitShape capsuleAtTheSide = new CombatHitShape(new float3(0.9f, 0f, 0f), 0.1f, 1f, ZONE, FULL);

            Assert.That(IsHit(capsuleAtTheSide, longBody, quaternion.identity), Is.False, "Space beside the narrow body is empty");
            Assert.That(IsHit(capsuleAtTheSide, longBody, facingRight), Is.True, "Rotated body extends sideways");
        }

        [Test]
        public void Sector_HitsABoxCrossingItsEdge_WithNoCornerInside()
        {
            BodyHitbox plank = new BodyHitbox(new BodyBox(new float3(1f, 0.5f, 1.5f), new float3(0.2f, 1f, 3f)), default);
            CombatHitShape narrowSector = new CombatHitShape(CombatHitShapeType.YawSector, float3.zero, 0f, 2f, 1f, math.radians(30f), ZONE, FULL);
            CombatHitShape sectorLookingAway = new CombatHitShape(CombatHitShapeType.YawSector, float3.zero, math.PI, 2f, 1f, math.radians(30f), ZONE, FULL);

            Assert.That(IsHit(narrowSector, plank, quaternion.identity), Is.True);
            Assert.That(IsHit(sectorLookingAway, plank, quaternion.identity), Is.False);
        }

        private void AssertStanding(BodyHitbox hitbox, string message)
        {
            Assert.That(hitbox.Head.Center.y, Is.GreaterThan(hitbox.Torso.Center.y), message);
            Assert.That(hitbox.Torso.Size.y, Is.GreaterThan(hitbox.Torso.Size.z), message);
        }

        private void AssertLying(BodyHitbox hitbox, float pivotHeight, string message)
        {
            Assert.That(hitbox.Torso.Size.z, Is.GreaterThan(hitbox.Torso.Size.y), message + ": torso follows heading");
            Assert.That(hitbox.Head.Center.z, Is.GreaterThan(hitbox.Torso.Center.z), message + ": head is forward");
            Assert.That(hitbox.Torso.Center.y, Is.EqualTo(pivotHeight).Within(0.0001f), message + ": at pose height");
        }

        private void AssertBoxCovers(BodyBox box, Bounds part, string name)
        {
            float3 minimum = box.Center - box.Size * 0.5f;
            float3 maximum = box.Center + box.Size * 0.5f;

            Assert.That(math.abs(minimum.y - part.min.y), Is.LessThanOrEqualTo(PART_TOLERANCE), name + ": bottom");
            Assert.That(math.abs(maximum.y - part.max.y), Is.LessThanOrEqualTo(PART_TOLERANCE), name + ": top");
            Assert.That(math.abs(minimum.z - part.min.z), Is.LessThanOrEqualTo(PART_TOLERANCE), name + ": back");
            Assert.That(math.abs(maximum.z - part.max.z), Is.LessThanOrEqualTo(PART_TOLERANCE), name + ": front");
            Assert.That(maximum.x, Is.LessThanOrEqualTo(part.max.x + PART_TOLERANCE), name + ": no wider than the part");
        }

        private Bounds TorsoBoundsOf(CreatureBody body, CreatureSpecies species)
        {
            return PartBoundsOf(body, species, part => part.Name.StartsWith("Torso"));
        }

        private Bounds HeadBoundsOf(CreatureBody body, CreatureSpecies species)
        {
            return PartBoundsOf(body, species, part => part.Bone == CreatureBone.Head || part.Bone == CreatureBone.Jaw);
        }

        private Bounds PartBoundsOf(CreatureBody body, CreatureSpecies species, System.Func<CreaturePart, bool> isWanted)
        {
            bool hasBounds = false;
            Bounds bounds = default;

            for (int index = 0; index < species.Parts.Count; index++)
            {
                if (isWanted(species.Parts[index]) == false)
                    continue;

                Bounds part = body.Renderers[index].bounds;

                if (hasBounds)
                    bounds.Encapsulate(part);
                else
                    bounds = part;

                hasBounds = true;
            }

            Assert.That(hasBounds, Is.True, "Model lacks the required part");

            return bounds;
        }

        private bool IsHit(CombatHitShape attack, BodyHitbox hitbox)
        {
            return IsHit(attack, hitbox, quaternion.identity);
        }

        private bool IsHit(CombatHitShape attack, BodyHitbox hitbox, quaternion rotation)
        {
            return TryHit(attack, hitbox, rotation, out _);
        }

        private byte ZoneOf(CombatHitShape attack, BodyHitbox hitbox)
        {
            Assert.That(TryHit(attack, hitbox, quaternion.identity, out CombatHitResult hit), Is.True);

            return hit.ZoneIndex;
        }

        private bool TryHit(CombatHitShape attack, BodyHitbox hitbox, quaternion rotation, out CombatHitResult hit)
        {
            List<CombatHitShape> zones = new List<CombatHitShape>();
            hitbox.AddZonesTo(zones, float3.zero, rotation, ZONE, FULL);

            return _testComposition.Get<CombatHitQuery>().TryHit(attack, new HitboxPose(TARGET_ID, zones), out hit);
        }

        private CombatHitShape Sphere(float3 center, float radius)
        {
            return new CombatHitShape(CombatHitShapeType.Sphere, center, 0f, radius, 0f, 0f, ZONE, FULL);
        }

        private T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(asset, Is.Not.Null, path);

            return asset;
        }
    }
}
