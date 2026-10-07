using System.Collections.Generic;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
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
    /// <summary>Форма попадания по телу и позе: морда зверя попадается, крылья мыши тоже, лежащий игрок лежит.</summary>
    /// <remarks>
    /// Отзыв КП3 2026-10-05: попадание считалось по узкой стоячей капсуле движения — морда и зад волколака торчали
    /// из неё, а игрок в воде и на планере лежал поверх стоящей капсулы.
    /// </remarks>
    [TestFixture]
    public sealed class BodyHitboxTests
    {
        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const string BAT_PATH = "Assets/_Project/Settings/Mobs/Species/Bat.asset";
        private const string VISUALS_PATH = "Assets/_Project/Settings/Mobs/MobVisualCatalog.asset";
        private const string MOVEMENT_PATH = "Assets/_Project/Settings/Movement/MovementSettings.asset";
        private const byte ZONE = 0;
        private const float FULL = 1f;
        private const uint TARGET_ID = 5u;

        /// <summary>На сколько модель может выступать за форму попадания: кончик носа и хвоста, перепонка.</summary>
        private const float MODEL_OVERHANG = 0.2f;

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

        [TestCase(WOLF_PATH, (ushort)1)]
        [TestCase(BAT_PATH, (ushort)2)]
        public void SpeciesHitbox_CoversItsModel(string speciesPath, ushort speciesId)
        {
            MobSpeciesDefinition species = Load<MobSpeciesDefinition>(speciesPath);
            MobVisualCatalog visuals = Load<MobVisualCatalog>(VISUALS_PATH);
            Assert.That(visuals.TryGetBody(speciesId, out CreatureSpecies body), Is.True);

            using GameObjectFactory objects = new GameObjectFactory(new PreloadedTestAssetsLoader());
            CreatureBody assembled = new CreatureAssembler(null, objects).Assemble(body, Vector3.zero, Quaternion.identity);
            Bounds model = ModelBoundsOf(assembled.Root);
            assembled.Destroy();
            species.Hitbox.BoundsOf(float3.zero, quaternion.identity, out float3 minimum, out float3 maximum);

            Assert.That(minimum.x, Is.LessThanOrEqualTo(model.min.x + MODEL_OVERHANG), "левый край модели вне формы");
            Assert.That(maximum.x, Is.GreaterThanOrEqualTo(model.max.x - MODEL_OVERHANG), "правый край модели вне формы");
            Assert.That(minimum.z, Is.LessThanOrEqualTo(model.min.z + MODEL_OVERHANG), "зад модели вне формы");
            Assert.That(maximum.z, Is.GreaterThanOrEqualTo(model.max.z - MODEL_OVERHANG), "перед модели вне формы");
            Assert.That(maximum.y, Is.GreaterThanOrEqualTo(model.max.y - MODEL_OVERHANG), "верх модели вне формы");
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
            Assert.That(player.bodyHitbox.Value.IsLying, Is.False, "на суше стоит");

            player.isSwimming = true;
            system.Execute();
            Assert.That(player.bodyHitbox.Value.IsLying, Is.True, "в воде лежит");
            Assert.That(player.bodyHitbox.Value.CenterHeight, Is.EqualTo(movement.Swim.LyingHitboxCenterHeight));

            player.isSwimming = false;
            player.AddGlide(new GlideState { IsOpen = true });
            system.Execute();
            Assert.That(player.bodyHitbox.Value.IsLying, Is.True, "на планере лежит");

            player.ReplaceGlide(new GlideState { IsOpen = false });
            system.Execute();
            Assert.That(player.bodyHitbox.Value.IsLying, Is.False, "сложив планер, снова стоит");
        }

        private static bool IsHit(CombatHitShape attack, BodyHitbox hitbox)
        {
            return IsHit(attack, hitbox, quaternion.identity);
        }

        private static bool IsHit(CombatHitShape attack, BodyHitbox hitbox, quaternion rotation)
        {
            List<CombatHitShape> zones = new List<CombatHitShape>();
            hitbox.AddZonesTo(zones, float3.zero, rotation, ZONE, FULL);

            return CombatHitQuery.TryHit(attack, new HitboxPose(TARGET_ID, zones), out _);
        }

        private static CombatHitShape Sphere(float3 center, float radius)
        {
            return new CombatHitShape(CombatHitShapeType.Sphere, center, 0f, radius, 0f, 0f, ZONE, FULL);
        }

        private static Bounds ModelBoundsOf(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;

            foreach (Renderer renderer in renderers)
                bounds.Encapsulate(renderer.bounds);

            return bounds;
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(asset, Is.Not.Null, path);

            return asset;
        }
    }
}
