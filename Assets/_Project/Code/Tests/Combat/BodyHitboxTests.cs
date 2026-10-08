using System.Collections.Generic;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Коробки попадания: торс и голова по модели, поворот с телом, крылья мимо, лежащий игрок лежит.</summary>
    /// <remarks>
    /// Отзыв КП3 2026-10-05: узкая капсула движения не доставала до морды волколака. Отзыв 2026-10-07: одна капсула
    /// вокруг всего тела ловила попадания в пустоте у крыльев мыши, и застрявшая стрела висела рядом с моделью.
    /// </remarks>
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

        /// <summary>Допуск совпадения коробки с частью модели: воксельные срезы и кончики ушей.</summary>
        private const float PART_TOLERANCE = 0.1f;

        [Test]
        public void WolfSnout_IsHitOutsideTheMovementCapsule()
        {
            MobSpeciesDefinition wolf = Load<MobSpeciesDefinition>(WOLF_PATH);
            CombatHitShape strikeAtSnout = Sphere(new float3(0f, 0.9f, 1.25f), 0.1f);

            bool isHitByBody = IsHit(strikeAtSnout, wolf.Hitbox);
            bool isHitByMovementCapsule = IsHit(strikeAtSnout, BodyHitbox.Standing(wolf.Radius, wolf.Height));

            Assert.That(isHitByMovementCapsule, Is.False, "сценарий не воспроизводит отзыв: капсула движения и так достаёт до морды");
            Assert.That(isHitByBody, Is.True, "удар в морду проходит мимо");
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

            Assert.That(IsHit(arrowAtWingTip, bat.Hitbox), Is.False, "крыло больше не ловит стрелу в пустоте");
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

            using GameObjectFactory objects = new GameObjectFactory(new PreloadedTestAssetsLoader());
            CreatureBody assembled = new CreatureAssembler(null, objects).Assemble(body, Vector3.zero, Quaternion.identity);
            Bounds torso = TorsoBoundsOf(assembled, body);
            Bounds head = HeadBoundsOf(assembled, body);
            assembled.Destroy();

            AssertBoxCovers(species.Hitbox.Torso, torso, "торс");
            AssertBoxCovers(species.Hitbox.Head, head, "голова");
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
            AssertStanding(player.bodyHitbox.Value, "на суше стоит");

            player.isSwimming = true;
            system.Execute();
            AssertLying(player.bodyHitbox.Value, movement.Swim.LyingHitboxCenterHeight, "в воде лежит");

            player.isSwimming = false;
            player.AddGlide(new GlideState { IsOpen = true });
            system.Execute();
            AssertLying(player.bodyHitbox.Value, movement.Glide.LyingHitboxCenterHeight, "на планере лежит");

            player.ReplaceGlide(new GlideState { IsOpen = false });
            system.Execute();
            AssertStanding(player.bodyHitbox.Value, "сложив планер, снова стоит");
        }

        [Test]
        public void TurnedBox_IsHitByAVerticalCapsuleOnlyWithinItsRotatedFootprint()
        {
            BodyHitbox longBody = new BodyHitbox(new BodyBox(new float3(0f, 0.5f, 0f), new float3(0.4f, 1f, 2f)), default);
            quaternion facingRight = quaternion.RotateY(math.PI * 0.5f);
            CombatHitShape capsuleAtTheSide = CombatHitShape.Capsule(new float3(0.9f, 0f, 0f), 0.1f, 1f, ZONE, FULL);

            Assert.That(IsHit(capsuleAtTheSide, longBody, quaternion.identity), Is.False, "сбоку от узкого тела пусто");
            Assert.That(IsHit(capsuleAtTheSide, longBody, facingRight), Is.True, "повёрнутое тело вытянуто вбок");
        }

        [Test]
        public void Sector_HitsABoxCrossingItsEdge_WithNoCornerInside()
        {
            // Узкая доска справа вдоль курса: ближайшая точка под 90°, углы дальше радиуса — достаёт только луч края на 30°.
            BodyHitbox plank = new BodyHitbox(new BodyBox(new float3(1f, 0.5f, 1.5f), new float3(0.2f, 1f, 3f)), default);
            CombatHitShape narrowSector = new CombatHitShape(CombatHitShapeType.YawSector, float3.zero, 0f, 2f, 1f, math.radians(30f), ZONE, FULL);
            CombatHitShape sectorLookingAway = new CombatHitShape(CombatHitShapeType.YawSector, float3.zero, math.PI, 2f, 1f, math.radians(30f), ZONE, FULL);

            Assert.That(IsHit(narrowSector, plank, quaternion.identity), Is.True);
            Assert.That(IsHit(sectorLookingAway, plank, quaternion.identity), Is.False);
        }

        private static void AssertStanding(BodyHitbox hitbox, string message)
        {
            Assert.That(hitbox.Head.Center.y, Is.GreaterThan(hitbox.Torso.Center.y), message);
            Assert.That(hitbox.Torso.Size.y, Is.GreaterThan(hitbox.Torso.Size.z), message);
        }

        private static void AssertLying(BodyHitbox hitbox, float pivotHeight, string message)
        {
            Assert.That(hitbox.Torso.Size.z, Is.GreaterThan(hitbox.Torso.Size.y), message + ": торс вдоль курса");
            Assert.That(hitbox.Head.Center.z, Is.GreaterThan(hitbox.Torso.Center.z), message + ": голова впереди");
            Assert.That(hitbox.Torso.Center.y, Is.EqualTo(pivotHeight).Within(0.0001f), message + ": на высоте позы");
        }

        private static void AssertBoxCovers(BodyBox box, Bounds part, string name)
        {
            float3 minimum = box.Center - box.Size * 0.5f;
            float3 maximum = box.Center + box.Size * 0.5f;

            Assert.That(math.abs(minimum.y - part.min.y), Is.LessThanOrEqualTo(PART_TOLERANCE), name + ": низ");
            Assert.That(math.abs(maximum.y - part.max.y), Is.LessThanOrEqualTo(PART_TOLERANCE), name + ": верх");
            Assert.That(math.abs(minimum.z - part.min.z), Is.LessThanOrEqualTo(PART_TOLERANCE), name + ": зад");
            Assert.That(math.abs(maximum.z - part.max.z), Is.LessThanOrEqualTo(PART_TOLERANCE), name + ": перед");
            Assert.That(maximum.x, Is.LessThanOrEqualTo(part.max.x + PART_TOLERANCE), name + ": не шире части");
        }

        /// <remarks>Торс — часть с этим именем: хвост и перепонка на той же кости в коробку не входят.</remarks>
        private static Bounds TorsoBoundsOf(CreatureBody body, CreatureSpecies species)
        {
            return PartBoundsOf(body, species, part => part.Name.StartsWith("Torso"));
        }

        /// <remarks>Голова вместе с челюстью: укус открывает пасть ниже черепа.</remarks>
        private static Bounds HeadBoundsOf(CreatureBody body, CreatureSpecies species)
        {
            return PartBoundsOf(body, species, part => part.Bone == CreatureBone.Head || part.Bone == CreatureBone.Jaw);
        }

        private static Bounds PartBoundsOf(CreatureBody body, CreatureSpecies species, System.Func<CreaturePart, bool> isWanted)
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

            Assert.That(hasBounds, Is.True, "у модели нет нужной части");

            return bounds;
        }

        private static bool IsHit(CombatHitShape attack, BodyHitbox hitbox)
        {
            return IsHit(attack, hitbox, quaternion.identity);
        }

        private static bool IsHit(CombatHitShape attack, BodyHitbox hitbox, quaternion rotation)
        {
            return TryHit(attack, hitbox, rotation, out _);
        }

        private static byte ZoneOf(CombatHitShape attack, BodyHitbox hitbox)
        {
            Assert.That(TryHit(attack, hitbox, quaternion.identity, out CombatHitResult hit), Is.True);

            return hit.ZoneIndex;
        }

        private static bool TryHit(CombatHitShape attack, BodyHitbox hitbox, quaternion rotation, out CombatHitResult hit)
        {
            List<CombatHitShape> zones = new List<CombatHitShape>();
            hitbox.AddZonesTo(zones, float3.zero, rotation, ZONE, FULL);

            return CombatHitQuery.TryHit(attack, new HitboxPose(TARGET_ID, zones), out hit);
        }

        private static CombatHitShape Sphere(float3 center, float radius)
        {
            return new CombatHitShape(CombatHitShapeType.Sphere, center, 0f, radius, 0f, 0f, ZONE, FULL);
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(asset, Is.Not.Null, path);

            return asset;
        }
    }
}
