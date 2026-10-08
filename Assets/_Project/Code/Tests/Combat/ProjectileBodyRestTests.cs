using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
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
    /// <summary>Стрела в теле сидит как в Minecraft: случайно, но со стороны выстрела, наконечником в теле, хвостом наружу.</summary>
    /// <remarks>
    /// Отзыв 2026-10-08: наконечник иногда висел в паре сантиметров от модели, ближе к рёбрам. Причин две: коробка зоны —
    /// только габарит модели в позе покоя (у волколака спина за холкой ниже коробки, у торсов срезаны вертикальные рёбра),
    /// а стрела в торсе гуманоида следовала кости груди, хотя цельный торс стоит между тазом и верхом груди и
    /// поворачивается вдвое меньше неё.
    /// </remarks>
    [TestFixture]
    public sealed class ProjectileBodyRestTests
    {
        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const string BAT_PATH = "Assets/_Project/Settings/Mobs/Species/Bat.asset";
        private const string GOBLIN_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const string VISUALS_PATH = "Assets/_Project/Settings/Mobs/MobVisualCatalog.asset";
        private const string MOVEMENT_PATH = "Assets/_Project/Settings/Movement/MovementSettings.asset";
        private const string PLAYER_MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string PLAYER_RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string PLAYER_PARTS_PATH = "Assets/_Project/Settings/Characters/CharacterPartCatalog.asset";
        private const ushort WOLF_ID = 1;
        private const ushort BAT_ID = 2;
        private const ushort GOBLIN_ID = 3;
        private const float ARROW_LENGTH = 0.8125f;
        private const float ARROW_HEAD_LENGTH = 3f / 32f;
        private const float EPSILON = 0.0001f;
        private const uint SOURCE_ID = 30u;
        private const int KEYS = 200;
        private const float BODY_TURN_DEGREES = 40f;
        private const float CHEST_TWIST_DEGREES = 30f;
        private const float CHEST_LEAN_DEGREES = 15f;
        private const int TRIANGLE_CORNERS = 3;
        private const float PARALLEL_LIMIT = 1e-12f;

        private static readonly BodyBox _torso = new BodyBox(new float3(0f, 0.63f, 0f), new float3(0.36f, 0.54f, 0.36f));
        private static readonly Vector3 _bodyPosition = new Vector3(3f, 1f, -2f);

        /// <summary>Косой луч проверки «внутри меша»: не идёт вдоль граней и рёбер воксельной модели.</summary>
        private static readonly Vector3 _insideProbe = new Vector3(0.3127f, 0.8191f, 0.4801f).normalized;

        private static readonly float3[] _flights =
        {
            new float3(0f, 0f, -1f),
            new float3(0f, 0f, 1f),
            new float3(1f, 0f, 0f),
            new float3(0.6f, -0.3f, 0.74f),
            new float3(-0.2f, -0.95f, 0.2f)
        };

        private GameObjectFactory _objects;
        private CreatureBody _body;
        private GameObject _player;

        [TearDown]
        public void TearDown()
        {
            _body?.Destroy();
            _objects?.Dispose();

            if (_player != null)
                Object.DestroyImmediate(_player);
        }

        [Test]
        public void Placement_IsTheSameForTheSameArrow_AndDiffersBetweenArrows()
        {
            BodyRestLook look = new BodyRestLook();
            float3 flight = new float3(0f, 0f, -1f);

            BodyRestPlacement first = BodyRestPlacer.Place(_torso, flight, SOURCE_ID, 5u, look);
            BodyRestPlacement again = BodyRestPlacer.Place(_torso, flight, SOURCE_ID, 5u, look);
            BodyRestPlacement other = BodyRestPlacer.Place(_torso, flight, SOURCE_ID, 6u, look);

            Assert.That(math.distance(first.Tip, again.Tip), Is.LessThan(EPSILON));
            Assert.That(first.RollDegrees, Is.EqualTo(again.RollDegrees));
            Assert.That(math.distance(first.Tip, other.Tip), Is.GreaterThan(0.01f));
        }

        /// <remarks>
        /// Запасная постановка по коробке: наконечник и вся головка в коробке зоны, хвост снаружи — древко не висит
        /// и не утоплено целиком; древко входит с той половины коробки, откуда летела стрела, хвост смотрит к стрелку.
        /// </remarks>
        [Test]
        public void Placement_TipIsInsideTheZone_EntryFacesTheShooter_TailStaysOutside()
        {
            BodyRestLook look = new BodyRestLook();

            foreach (float3 incoming in _flights)
            {
                float3 flight = math.normalize(incoming);
                int mainAxis = MainAxisOf(flight);

                for (uint key = 0u; key < KEYS; key++)
                {
                    BodyRestPlacement placement = BodyRestPlacer.Place(_torso, flight, SOURCE_ID, key, look);
                    string where = "flight " + flight + " key " + key + ": tip " + placement.Tip + " dir " + placement.Direction;

                    Assert.That(IsInsideBox(placement.Tip, _torso, look.TipInset - EPSILON), Is.True, where);
                    Assert.That(IsInsideBox(placement.Tip - placement.Direction * ARROW_HEAD_LENGTH, _torso, 0f), Is.True, "head out " + where);
                    Assert.That(IsInsideBox(placement.Tip - placement.Direction * ARROW_LENGTH, _torso, 0f), Is.False, "tail hidden " + where);
                    Assert.That(math.dot(placement.Direction, flight), Is.GreaterThan(0f), "tail away from shooter " + where);

                    float entrySide = (placement.Entry[mainAxis] - _torso.Center[mainAxis]) * math.sign(flight[mainAxis]);
                    Assert.That(entrySide, Is.LessThanOrEqualTo(EPSILON), "entry on the far side " + where);
                    Assert.That(placement.RollDegrees, Is.InRange(0f, 360f));
                }
            }
        }

        /// <remarks>Причина первой половины отзыва: спина волколака за холкой ниже коробки торса, и наконечник висит над ней.</remarks>
        [Test]
        public void BoxPlacement_LeavesTipsOutsideTheWolfModel()
        {
            MobSpeciesDefinition wolf = Load<MobSpeciesDefinition>(WOLF_PATH);
            Transform root = AssembleCreature(WOLF_ID);
            List<MeshFilter> meshes = ZoneMeshesOf(BodyHitbox.TORSO_ZONE);
            BodyRestLook look = new BodyRestLook();
            int outside = 0;

            foreach (float3 incoming in _flights)
            {
                for (uint key = 0u; key < KEYS; key++)
                {
                    BodyRestPlacement placement = BodyRestPlacer.Place(wolf.Hitbox.Torso, math.normalize(incoming), SOURCE_ID, key, look);

                    if (IsInsideAnyMesh(ToWorld(root, placement.Tip), meshes) == false)
                        outside++;
                }
            }

            Assert.That(outside, Is.GreaterThan(0), "сценарий не воспроизводит отзыв: постановка по коробке и так попадает в модель");
        }

        /// <remarks>
        /// Место берётся у самых граней коробки (доля 1): там у моделей срезанные рёбра и пустые углы. Тело стоит
        /// не в нуле и повёрнуто, чтобы проверить перевод осей.
        /// </remarks>
        [TestCase(WOLF_PATH, WOLF_ID)]
        [TestCase(BAT_PATH, BAT_ID)]
        [TestCase(GOBLIN_PATH, GOBLIN_ID)]
        public void StuckArrowTip_EndsInsideTheVisibleMesh_NearBoxEdges(string speciesPath, ushort speciesId)
        {
            MobSpeciesDefinition species = Load<MobSpeciesDefinition>(speciesPath);
            Transform root = AssembleCreature(speciesId);

            AssertTipsInsideTheModel(root, species.Hitbox, ZoneMeshesOf);
        }

        [Test]
        public void StuckArrowTip_EndsInsideThePlayerModel_NearBoxEdges()
        {
            MovementSettings movement = Load<MovementSettings>(MOVEMENT_PATH);
            CharacterAssembly player = AssemblePlayer(out CreatureRigView rig);

            AssertTipsInsideTheModel(rig.transform, movement.PlayerHitbox, zone => ZoneMeshesOf(zone, rig, player.Renderers));
        }

        /// <remarks>
        /// Причина второй половины отзыва: стрела в торсе гоблина следовала кости груди, а цельный торс стоит между тазом
        /// и верхом груди и поворачивается вдвое меньше неё — у рёбер наконечник выходил из модели. Теперь стрела
        /// следует части, в которую вошла. Следование повторяет FlyingProjectile: наконечник запоминается в осях
        /// держателя, поэтому растяжение торса его из модели не уводит.
        /// </remarks>
        [Test]
        public void StuckArrowTip_StaysInsideTheGoblinTorso_WhenTheChestTurns()
        {
            MobSpeciesDefinition goblin = Load<MobSpeciesDefinition>(GOBLIN_PATH);
            Transform root = AssembleCreature(GOBLIN_ID);
            List<MeshFilter> meshes = ZoneMeshesOf(BodyHitbox.TORSO_ZONE);
            Transform chest = CombatantTorsoBone.Of(_body.Rig);
            BodyRestFitter fitter = new BodyRestFitter();
            BodyRestLook look = new BodyRestLook();
            List<HeldArrow> onParts = new List<HeldArrow>();
            List<HeldArrow> onChest = new List<HeldArrow>();

            foreach (float3 incoming in _flights)
            {
                for (uint key = 0u; key < KEYS; key++)
                {
                    BodyRestPlacement box = BodyRestPlacer.Place(goblin.Hitbox.Torso, math.normalize(incoming), SOURCE_ID, key, look);
                    BodyRestPlacement fitted = fitter.Fit(box, goblin.Hitbox.Torso, root, meshes, look, out Transform part);
                    Assert.That(part, Is.Not.Null, "модель торса не найдена, key " + key);

                    Vector3 tip = ToWorld(root, fitted.Tip);
                    onParts.Add(HeldArrow.On(part, tip));
                    onChest.Add(HeldArrow.On(chest, tip));
                }
            }

            chest.rotation = Quaternion.AngleAxis(CHEST_TWIST_DEGREES, root.up)
                * Quaternion.AngleAxis(CHEST_LEAN_DEGREES, root.right)
                * chest.rotation;
            _body.FitTorso();

            int outsideOnChest = 0;

            for (int index = 0; index < onParts.Count; index++)
            {
                Vector3 tipOnPart = onParts[index].Tip;
                Assert.That(IsInsideAnyMesh(tipOnPart, meshes), Is.True, "наконечник вышел из повёрнутого торса, стрела " + index);

                if (IsInsideAnyMesh(onChest[index].Tip, meshes) == false)
                    outsideOnChest++;
            }

            Assert.That(outsideOnChest, Is.GreaterThan(0), "сценарий не воспроизводит отзыв: за костью груди наконечник и так в торсе");
        }

        private void AssertTipsInsideTheModel(Transform root, BodyHitbox hitbox, System.Func<byte, List<MeshFilter>> meshesOf)
        {
            BodyRestLook look = LookAtTheFaces();
            BodyRestFitter fitter = new BodyRestFitter();
            byte[] zones = { BodyHitbox.TORSO_ZONE, BodyHitbox.HEAD_ZONE };

            foreach (byte zone in zones)
            {
                BodyBox box = zone == BodyHitbox.HEAD_ZONE ? hitbox.Head : hitbox.Torso;
                List<MeshFilter> meshes = meshesOf(zone);
                Assert.That(meshes, Is.Not.Empty, "у зоны " + zone + " нет видимых частей");

                foreach (float3 incoming in _flights)
                {
                    float3 flight = math.normalize(incoming);

                    for (uint key = 0u; key < KEYS; key++)
                    {
                        BodyRestPlacement placement = BodyRestPlacer.Place(box, flight, SOURCE_ID, key, look);
                        BodyRestPlacement fitted = fitter.Fit(placement, box, root, meshes, look, out Transform part);
                        Vector3 tip = ToWorld(root, fitted.Tip);
                        string where = "zone " + zone + " flight " + flight + " key " + key + ": tip " + fitted.Tip;

                        Assert.That(part, Is.Not.Null, "модель не найдена, " + where);
                        Assert.That(IsInsideAnyMesh(tip, meshes), Is.True, "наконечник вне модели, " + where);
                        Assert.That(math.dot(fitted.Direction, flight), Is.GreaterThan(0f), "хвост не к стрелку, " + where);
                    }
                }
            }
        }

        /// <summary>Настройки по умолчанию, но место — у самых граней коробки.</summary>
        private static BodyRestLook LookAtTheFaces()
        {
            BodyRestLook look = new BodyRestLook();
            JsonUtility.FromJsonOverwrite("{\"_spotShare\":1.0}", look);
            Assert.That(look.SpotShare, Is.EqualTo(1f));

            return look;
        }

        private Transform AssembleCreature(ushort speciesId)
        {
            MobVisualCatalog visuals = Load<MobVisualCatalog>(VISUALS_PATH);
            Assert.That(visuals.TryGetBody(speciesId, out CreatureSpecies species), Is.True);
            Quaternion turn = Quaternion.Euler(0f, BODY_TURN_DEGREES, 0f);
            _objects = new GameObjectFactory(new PreloadedTestAssetsLoader());
            _body = new CreatureAssembler(null, _objects).Assemble(species, _bodyPosition, turn);

            return _body.Root.transform;
        }

        private CharacterAssembly AssemblePlayer(out CreatureRigView rig)
        {
            GameObject model = Load<GameObject>(PLAYER_MODEL_PATH);
            CreatureRigDefinition rigDefinition = Load<CreatureRigDefinition>(PLAYER_RIG_PATH);
            CharacterPartCatalog parts = Load<CharacterPartCatalog>(PLAYER_PARTS_PATH);
            _player = new GameObject("Player body");
            _player.transform.SetPositionAndRotation(_bodyPosition, Quaternion.Euler(0f, BODY_TURN_DEGREES, 0f));
            Object.Instantiate(model, _player.transform, false);
            rig = _player.AddComponent<CreatureRigView>();
            CharacterAssembler assembler = new CharacterAssembler(parts, null, rigDefinition);

            return assembler.Assemble(rig, AppearanceSet.FromPreset(parts.DefaultPreset));
        }

        private List<MeshFilter> ZoneMeshesOf(byte zone)
        {
            return ZoneMeshesOf(zone, _body.Rig, _body.Renderers);
        }

        private static List<MeshFilter> ZoneMeshesOf(byte zone, CreatureRigView rig, IReadOnlyList<MeshRenderer> renderers)
        {
            List<MeshFilter> meshes = new List<MeshFilter>();
            BodyZoneMeshes.AddTo(zone, rig, renderers, meshes);

            return meshes;
        }

        private static Vector3 ToWorld(Transform root, float3 bodyPoint)
        {
            return root.position + root.rotation * (Vector3)bodyPoint;
        }

        private static bool IsInsideAnyMesh(Vector3 point, List<MeshFilter> meshes)
        {
            foreach (MeshFilter mesh in meshes)
            {
                if (IsInsideMesh(point, mesh))
                    return true;
            }

            return false;
        }

        /// <remarks>Своя проверка, независимая от кода постановки: чётность пересечений косого луча до бесконечности.</remarks>
        private static bool IsInsideMesh(Vector3 point, MeshFilter filter)
        {
            Mesh mesh = filter.sharedMesh;
            Matrix4x4 toLocal = filter.transform.worldToLocalMatrix;
            Vector3 origin = toLocal.MultiplyPoint3x4(point);
            Vector3 direction = toLocal.MultiplyVector(_insideProbe);
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            int crossings = 0;

            for (int corner = 0; corner + TRIANGLE_CORNERS <= triangles.Length; corner += TRIANGLE_CORNERS)
            {
                bool isCrossed = IsRayCrossing(origin, direction, vertices[triangles[corner]], vertices[triangles[corner + 1]], vertices[triangles[corner + 2]]);

                if (isCrossed)
                    crossings++;
            }

            return crossings % 2 == 1;
        }

        private static bool IsRayCrossing(Vector3 origin, Vector3 direction, Vector3 first, Vector3 second, Vector3 third)
        {
            Vector3 firstEdge = second - first;
            Vector3 secondEdge = third - first;
            Vector3 across = Vector3.Cross(direction, secondEdge);
            float determinant = Vector3.Dot(firstEdge, across);

            if (Mathf.Abs(determinant) < PARALLEL_LIMIT)
                return false;

            Vector3 fromCorner = origin - first;
            float firstWeight = Vector3.Dot(fromCorner, across) / determinant;
            Vector3 side = Vector3.Cross(fromCorner, firstEdge);
            float secondWeight = Vector3.Dot(direction, side) / determinant;
            float distance = Vector3.Dot(secondEdge, side) / determinant;

            return firstWeight >= 0f && secondWeight >= 0f && firstWeight + secondWeight <= 1f && distance > 0f;
        }

        private static bool IsInsideBox(float3 point, BodyBox box, float inset)
        {
            float3 limit = box.Size * 0.5f - inset;

            return math.all(math.abs(point - box.Center) <= limit + EPSILON);
        }

        private static int MainAxisOf(float3 direction)
        {
            float3 size = math.abs(direction);

            if (size.x >= size.y && size.x >= size.z)
                return 0;

            return size.y >= size.z ? 1 : 2;
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(asset, Is.Not.Null, path);

            return asset;
        }

        /// <summary>Застрявшая стрела, как её держит FlyingProjectile: наконечник в осях держателя.</summary>
        private readonly struct HeldArrow
        {
            private readonly Transform _holder;
            private readonly Vector3 _localTip;

            private HeldArrow(Transform holder, Vector3 localTip)
            {
                _holder = holder;
                _localTip = localTip;
            }

            /// <summary>Наконечник по нынешней позе держателя.</summary>
            public Vector3 Tip => _holder.TransformPoint(_localTip);

            public static HeldArrow On(Transform holder, Vector3 tip)
            {
                return new HeldArrow(holder, holder.InverseTransformPoint(tip));
            }
        }
    }
}
