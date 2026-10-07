using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>
    /// Каталог моделей оружия: правила заполнения и настоящий ассет, который читает клиент.
    /// </summary>
    /// <remarks>
    /// Настоящий ассет проверяется здесь по той же причине, что и каталог частей тела:
    /// ошибки в нём тихие. Оружие без записи в каталоге просто не появится на персонаже,
    /// и на экране это выглядит как «модель почему-то не прикрутили», а не как ошибка.
    /// </remarks>
    [TestFixture]
    public sealed class WeaponVisualCatalogTests
    {
        private const string CATALOG_PATH = "Assets/_Project/Settings/Combat/WeaponModels/WeaponVisualCatalog.asset";
        private const string COMBAT_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string WEAPON_ART_DIRECTORY = "Assets/_Project/Art/Weapons/";
        private const string CHARACTER_MATERIAL_PATH = "Assets/_Project/Art/Materials/Character.mat";

        private const string PLAYER_PREFAB_PATH = "Assets/_Project/Prefabs/Player.prefab";
        private const string CHARACTER_RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";

        /// <summary>Насколько цуба выше точки хвата правой руки. Четыре вокселя модели.</summary>
        private const float TSUBA_ABOVE_GRIP = 0.125f;

        /// <summary>Насколько модели позволено задеть тело. Это уже незаметно на глаз.</summary>
        private const float ALLOWED_BODY_PENETRATION = 0.02f;
        private const float POSITION_TOLERANCE = 1e-5f;

        /// <summary>Сколько точек проверяется вдоль длинной оси модели.</summary>
        private const int BODY_CHECK_STEPS = 12;

        /// <summary>Углы сечения модели: по два знака на ширину и на толщину.</summary>
        private const int CORNERS = 4;

        [Test]
        public void Catalog_ExistsAndPassesValidation()
        {
            WeaponVisualCatalog catalog = LoadCatalog();
            List<string> errors = new List<string>();

            Assert.That(WeaponVisualCatalogValidator.IsValid(catalog, errors), Is.True, string.Join("; ", errors));
        }

        /// <remarks>
        /// Номера — единственная связь между симуляцией и отображением оружия. Разошлись —
        /// и персонаж бегает с пустыми руками, хотя сервер считает, что оружие надето.
        /// </remarks>
        [Test]
        public void Catalog_CoversEveryWeaponOfCombatCatalog()
        {
            WeaponVisualCatalog catalog = LoadCatalog();
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_CATALOG_PATH);

            Assert.That(combat, Is.Not.Null, COMBAT_CATALOG_PATH);
            Assert.That(combat.Definitions.Weapons, Is.Not.Empty);

            for (int index = 0; index < combat.Definitions.Weapons.Count; index++)
            {
                ushort id = combat.Definitions.Weapons[index].Id;

                Assert.That(catalog.TryGetWeapon(id, out WeaponVisual _), Is.True, "Нет моделей оружия " + id);
            }
        }

        /// <remarks>
        /// Маска фаз обязана перечислять все значения <see cref="CombatActionPhase"/>: она
        /// живёт рядом с ними ровно затем, чтобы новая фаза не потерялась, — но рядом
        /// не значит автоматически.
        /// </remarks>
        [Test]
        public void PhaseMask_CoversEveryPhase()
        {
            foreach (CombatActionPhase phase in System.Enum.GetValues(typeof(CombatActionPhase)))
            {
                Assert.That(
                    CombatActionPhases.Contains(CombatActionPhaseMask.Everything, phase),
                    Is.True,
                    "Фаза " + phase + " не входит в CombatActionPhaseMask.Everything"
                );
            }
        }

        /// <remarks>
        /// Пустая маска читается как «во всех фазах» ради ассетов, сохранённых до появления
        /// поля: Unity отдаёт им ноль, и без этого правила всё оружие исчезло бы с экрана.
        /// </remarks>
        [Test]
        public void EmptyPhaseMask_MeansEveryPhase()
        {
            WeaponVisualPiece piece = new WeaponVisualPiece(
                "piece",
                null,
                new WeaponVisualPlacement(true, CreatureBone.RightHand, Vector3.zero, Vector3.zero),
                new WeaponVisualPlacement(true, CreatureBone.Hips, Vector3.zero, Vector3.zero),
                CombatActionPhaseMask.None
            );

            Assert.That(piece.IsVisibleIn(CombatActionPhase.Neutral), Is.True);
            Assert.That(piece.IsVisibleIn(CombatActionPhase.Dead), Is.True);
        }

        /// <remarks>
        /// Стрела принадлежит луку, но существует только пока его натягивают: без этого
        /// она торчала бы на тетиве всё время, включая убранный за спину лук.
        /// </remarks>
        [Test]
        public void Bow_HasPieceVisibleOnlyWhileDrawing()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Bow, out WeaponVisual bow), Is.True);

            WeaponVisualPiece nock = null;

            for (int index = 0; index < bow.Pieces.Count; index++)
            {
                if (bow.Pieces[index].IsVisibleIn(CombatActionPhase.Neutral) == false)
                    nock = bow.Pieces[index];
            }

            Assert.That(nock, Is.Not.Null, "У лука нет куска, который виден только при натяжении");
            Assert.That(nock.IsVisibleIn(CombatActionPhase.Draw), Is.True);
            Assert.That(nock.IsVisibleIn(CombatActionPhase.Hold), Is.True);
            Assert.That(nock.IsVisibleIn(CombatActionPhase.Windup), Is.False);
            Assert.That(nock.Held.IsVisible, Is.True, "Стрела обязана быть видима в руке");
            Assert.That(nock.Holstered.IsVisible, Is.False, "У убранного лука стрелы на тетиве нет");
            Assert.That(nock.FollowsBowString, Is.True, "Хвост стрелы не следует за тянущей кистью");
            Assert.That(nock.Mesh.bounds.min.y, Is.EqualTo(0f).Within(POSITION_TOLERANCE),
                "пивот стрелы стоит не на хвосте"
            );
            Assert.That(nock.Mesh.bounds.size.y, Is.GreaterThan(0.8f), "стрела всё ещё короче 0.8 м");
        }

        /// <remarks>
        /// Один скин лука обязан переезжать между рукой и спиной без второй модели.
        /// Точное положение на спине авторится пользователем, а тест держит только общий
        /// меш и плоскость наружу; пересечение с телом проверяется отдельно по габариту.
        /// </remarks>
        [Test]
        public void Bow_HolsteredUsesTheHeldModelAndFacesOutward()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Bow, out WeaponVisual bow), Is.True);

            WeaponVisualPiece holstered = null;

            for (int index = 0; index < bow.Pieces.Count; index++)
            {
                if (bow.Pieces[index].IsPosed)
                    holstered = bow.Pieces[index];
            }

            Assert.That(holstered, Is.Not.Null, "у лука нет модели, которую ведёт поза");
            Assert.That(holstered.Held.IsVisible, Is.True, "модель лука не используется в руке");
            Assert.That(holstered.Holstered.IsVisible, Is.True, "та же модель лука не используется на спине");

            WeaponVisualPlacement placement = holstered.Holstered;

            Assert.That(Mathf.Abs(Mathf.Abs(placement.Rotation.y) - 90f), Is.LessThan(1f), "плоскость лука не лежит вдоль спины");
            Assert.That(AssetDatabase.GetAssetPath(holstered.Mesh), Is.EqualTo(WEAPON_ART_DIRECTORY + "Bow.vox"));
        }

        /// <remarks>
        /// Пока натяжения нет, лук не должен целиться прямо из висящей руки. Поворот
        /// хранится в held placement: процедурная поза натяжения компенсирует его сама.
        /// </remarks>
        [Test]
        public void Bow_HeldWithoutDrawPointsDown()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Bow, out WeaponVisual bow), Is.True);

            WeaponVisualPiece held = null;

            for (int index = 0; index < bow.Pieces.Count; index++)
            {
                if (bow.Pieces[index].IsPosed)
                    held = bow.Pieces[index];
            }

            Assert.That(held, Is.Not.Null, "у лука нет модели, которую ведёт поза");

            Vector3 aim = Quaternion.Euler(held.Held.Rotation) * Vector3.forward;

            Assert.That(Vector3.Angle(aim, Vector3.down), Is.LessThan(0.1f), "ненатянутый лук не опущен ровно вниз");
            Assert.That(held.Holstered.IsVisible, Is.True, "для спины создана вторая модель лука");
            Assert.That(AssetDatabase.GetAssetPath(held.Mesh), Is.EqualTo(WEAPON_ART_DIRECTORY + "Bow.vox"));
        }

        /// <remarks>
        /// Фаза отображения возвращается в Neutral раньше, чем заканчивается кадровое
        /// смешивание recovery. Поэтому одного сброса из SetState недостаточно: последние
        /// кадры позы снова растягивают тетиву, а следующего изменения фазы уже не будет.
        /// Явный выход из bow-позы обязан вернуть оба сегмента в исходное положение.
        /// </remarks>
        [Test]
        public void Bow_ResetPoseReturnsStringToRest()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Bow, out WeaponVisual bow), Is.True);

            List<WeaponPieceObject> pieces = new List<WeaponPieceObject>();
            GameObject bowObject = null;

            for (int index = 0; index < bow.Pieces.Count; index++)
            {
                WeaponVisualPiece piece = bow.Pieces[index];

                if (piece.IsPosed == false && piece.FollowsBowString == false)
                    continue;

                GameObject pieceObject = new GameObject(piece.Name);

                pieceObject.AddComponent<MeshFilter>().sharedMesh = piece.Mesh;
                pieces.Add(new WeaponPieceObject(pieceObject, piece));

                if (piece.IsPosed)
                    bowObject = pieceObject;
            }

            Assert.That(bowObject, Is.Not.Null, "у лука нет модели, которую ведёт поза");

            Material material = AssetDatabase.LoadAssetAtPath<Material>(CHARACTER_MATERIAL_PATH);
            WeaponAssembly assembly = new WeaponAssembly(null, pieces, material);
            Transform upperString = bowObject.transform.Find("Upper String");

            Assert.That(upperString, Is.Not.Null, "динамическая тетива не создана");

            Vector3 restPosition = upperString.localPosition;

            assembly.ApplyBowPose(new Vector3(0.5f, 0f, 0.5f), Vector3.forward);

            Assert.That(upperString.localPosition, Is.Not.EqualTo(restPosition), "проверка не растянула тетиву");

            assembly.ResetBowPose();

            Assert.That(Vector3.Distance(upperString.localPosition, restPosition), Is.LessThan(POSITION_TOLERANCE));

            for (int index = 0; index < pieces.Count; index++)
                Object.DestroyImmediate(pieces[index].Instance);
        }

        /// <remarks>
        /// Маска фаз хранится в ассете числом, и новая фаза его не расширяет: кусок, у которого
        /// в маске перечислены только старые фазы, в новой просто исчезнет. Именно это и ловит
        /// проверка — катана обязана быть видна в фиксации, то есть ровно тогда, когда персонаж
        /// дольше всего стоит с ней в кадре.
        /// </remarks>
        [Test]
        public void Katana_IsVisibleInEveryPhaseIncludingTheFinishPose()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Katana, out WeaponVisual katana), Is.True);

            for (int index = 0; index < katana.Pieces.Count; index++)
            {
                WeaponVisualPiece piece = katana.Pieces[index];

                Assert.That(piece.IsVisibleIn(CombatActionPhase.Finish), Is.True, katana.Name + "/" + piece.Name);
                Assert.That(piece.IsVisibleIn(CombatActionPhase.Neutral), Is.True, katana.Name + "/" + piece.Name);
            }
        }

        [Test]
        public void Catalog_UsesOnlyWeaponArt()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            for (int weaponIndex = 0; weaponIndex < catalog.Weapons.Count; weaponIndex++)
            {
                WeaponVisual weapon = catalog.Weapons[weaponIndex];

                for (int pieceIndex = 0; pieceIndex < weapon.Pieces.Count; pieceIndex++)
                {
                    string path = AssetDatabase.GetAssetPath(weapon.Pieces[pieceIndex].Mesh);

                    Assert.That(path, Does.StartWith(WEAPON_ART_DIRECTORY), weapon.Name + "/" + weapon.Pieces[pieceIndex].Name);
                }
            }
        }

        /// <remarks>
        /// Клинок обязан переезжать между рукой и ножнами — в этом весь смысл двух состояний.
        /// Ножны при этом остаются на месте: их положение одинаково в обоих.
        ///
        /// </remarks>
        [Test]
        public void Katana_MovesBladeBetweenHandAndSheath()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Katana, out WeaponVisual katana), Is.True);

            WeaponVisualPiece blade = katana.Pieces[0];

            Assert.That(blade.Held.Bone, Is.EqualTo(CreatureBone.RightHand));
            Assert.That(blade.Holstered.Bone, Is.EqualTo(CreatureBone.Hips));
            Assert.That(blade.PlacementOf(true), Is.SameAs(blade.Held));
            Assert.That(blade.PlacementOf(false), Is.SameAs(blade.Holstered));
        }

        /// <remarks>
        /// Убранный клинок обязан лежать <b>внутри</b> ножен, а не рядом с ними. Проверяется
        /// это двумя геометрическими фактами, а не сверкой чисел: ось клинка направлена
        /// против оси ножен (он входит через устье остриём вниз), и его пивот лежит ровно
        /// на осевой линии ножен.
        ///
        /// Тест появился после того, как клинок и ножны разъехались и летали по отдельности:
        /// оба смещения набирались руками и независимо, а держать их в согласии было нечем.
        /// </remarks>
        [Test]
        public void Katana_HolsteredBladeLiesInsideSheath()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Katana, out WeaponVisual katana), Is.True);

            WeaponVisualPlacement blade = katana.Pieces[0].Holstered;
            WeaponVisualPlacement sheath = katana.Pieces[1].Holstered;

            Assert.That(blade.Bone, Is.EqualTo(sheath.Bone), "Клинок и ножны висят на разных костях");

            Vector3 sheathAxis = Quaternion.Euler(sheath.Rotation) * Vector3.up;
            Vector3 bladeAxis = Quaternion.Euler(blade.Rotation) * Vector3.up;

            Assert.That(Vector3.Dot(sheathAxis, bladeAxis), Is.EqualTo(-1f).Within(0.001f), "Клинок смотрит не в ножны");

            Vector3 delta = blade.Offset - sheath.Offset;

            Assert.That(
                Vector3.Cross(delta, sheathAxis).magnitude,
                Is.EqualTo(0f).Within(0.001f),
                "Пивот клинка ушёл с осевой линии ножен"
            );

            // Проверка по <b>мешам</b>, а не по числам в ассете: разъехались они как раз
            // из-за пивота модели, а его в ассете не видно. Цуба обязана сесть в устье.
            Bounds bladeBounds = katana.Pieces[0].Mesh.bounds;
            Bounds sheathBounds = katana.Pieces[1].Mesh.bounds;

            Assert.That(
                bladeBounds.center.x, Is.EqualTo(0f).Within(0.001f), "Пивот клинка смещён по ширине"
            );
            Assert.That(
                bladeBounds.center.z, Is.EqualTo(0f).Within(0.001f), "Пивот клинка смещён по глубине"
            );

            Vector3 tsuba = blade.Offset + Quaternion.Euler(blade.Rotation) * new Vector3(0f, TSUBA_ABOVE_GRIP, 0f);
            Vector3 mouth = sheath.Offset + Quaternion.Euler(sheath.Rotation) * new Vector3(0f, sheathBounds.max.y, 0f);

            Assert.That((tsuba - mouth).magnitude, Is.EqualTo(0f).Within(0.005f), "Цуба не села в устье ножен");

            Vector3 bladeTip = blade.Offset + Quaternion.Euler(blade.Rotation) * new Vector3(0f, bladeBounds.max.y, 0f);
            Vector3 sheathBottom = sheath.Offset + Quaternion.Euler(sheath.Rotation) * new Vector3(0f, sheathBounds.min.y, 0f);

            // Запас обязателен: сев ровно на дно, кончик проглядывает сквозь наконечник.
            Assert.That(
                (bladeTip - sheathBottom).magnitude,
                Is.InRange(0.02f, 0.15f),
                "Клинок либо не помещается в ножны, либо болтается в них"
            );
        }

        [Test]
        public void Validation_RejectsRepeatedIdEmptyWeaponAndBrokenPiece()
        {
            WeaponVisualCatalog catalog = ScriptableObject.CreateInstance<WeaponVisualCatalog>();
            List<string> errors = new List<string>();

            Assert.That(WeaponVisualCatalogValidator.IsValid(catalog, errors), Is.True);

            errors.Clear();
            SetWeapons(catalog,
                new WeaponVisual(Weapon(1), "Katana", VisiblePiece("Blade")),
                new WeaponVisual(Weapon(1), "Bow", VisiblePiece("Bow")),
                new WeaponVisual(null, "Broken"),
                new WeaponVisual(Weapon(2), "Hidden", HiddenPiece("Ghost"))
            );

            Assert.That(WeaponVisualCatalogValidator.IsValid(catalog, errors), Is.False);
            Assert.That(errors.Count, Is.EqualTo(4), string.Join("; ", errors));

            Object.DestroyImmediate(catalog);
        }

        /// <summary>Оружие для фикстуры: важен только его номер, мувсет тут не читается.</summary>
        private static WeaponDefinition Weapon(ushort id)
        {
            return MeleeWeaponDefinition.Create(id);
        }

        private static WeaponVisualPiece VisiblePiece(string name)
        {
            return new WeaponVisualPiece(
                name,
                Resources.GetBuiltinResource<Mesh>("Cube.fbx"),
                new WeaponVisualPlacement(true, CreatureBone.RightHand, Vector3.zero, Vector3.zero),
                new WeaponVisualPlacement(true, CreatureBone.Hips, Vector3.zero, Vector3.zero)
            );
        }

        private static WeaponVisualPiece HiddenPiece(string name)
        {
            return new WeaponVisualPiece(
                name,
                Resources.GetBuiltinResource<Mesh>("Cube.fbx"),
                new WeaponVisualPlacement(false, CreatureBone.RightHand, Vector3.zero, Vector3.zero),
                new WeaponVisualPlacement(false, CreatureBone.Hips, Vector3.zero, Vector3.zero)
            );
        }

        /// <remarks>
        /// Список закрыт от записи снаружи — его набирают в инспекторе. Тесту он нужен
        /// заполненным заведомо неверно, и рефлексия здесь дешевле, чем публичный сеттер,
        /// который в игре не нужен никому.
        /// </remarks>
        private static void SetWeapons(WeaponVisualCatalog catalog, params WeaponVisual[] weapons)
        {
            FieldInfo field = typeof(WeaponVisualCatalog)
                .GetField("_weapons", BindingFlags.Instance | BindingFlags.NonPublic);
            List<WeaponVisual> target = (List<WeaponVisual>)field.GetValue(catalog);

            target.Clear();
            target.AddRange(weapons);
        }

        /// <remarks>
        /// Убранное оружие висит на теле, и это единственное место, где модель обязана
        /// не пересекаться с телом: в руке она как раз может проходить рядом, а на спине
        /// вошедший в неё лук виден сразу. Проверка идёт по коробке из
        /// <see cref="CharacterBodyVolume"/> — той же, которой проверяются позы ударов.
        ///
        /// Кисти пропускаются намеренно: где держать оружие, решает поза, а не каталог.
        /// </remarks>
        [Test]
        public void Catalog_PiecesOnTheBodyDoNotEnterIt()
        {
            WeaponVisualCatalog catalog = LoadCatalog();
            Transform[] bones = LoadRig();

            for (int weaponIndex = 0; weaponIndex < catalog.Weapons.Count; weaponIndex++)
            {
                WeaponVisual weapon = catalog.Weapons[weaponIndex];

                for (int pieceIndex = 0; pieceIndex < weapon.Pieces.Count; pieceIndex++)
                {
                    WeaponVisualPiece piece = weapon.Pieces[pieceIndex];

                    AssertPlacementIsOutsideBody(bones, weapon, piece, piece.PlacementOf(true));
                    AssertPlacementIsOutsideBody(bones, weapon, piece, piece.PlacementOf(false));
                }
            }
        }

        private static void AssertPlacementIsOutsideBody(
            Transform[] bones,
            WeaponVisual weapon,
            WeaponVisualPiece piece,
            WeaponVisualPlacement placement
        )
        {
            if (placement.IsVisible == false || piece.Mesh == null || IsHand(placement.Bone))
                return;

            Transform bone = CreatureRigBinder.BoneOf(bones, placement.Bone);

            Assert.That(bone, Is.Not.Null, weapon.Name + "/" + piece.Name + ": нет кости " + placement.Bone);

            Quaternion rotation = Quaternion.Euler(placement.Rotation);
            Vector3 origin = bone.position + placement.Offset;
            Bounds bounds = piece.Mesh.bounds;
            float worst = 0f;

            for (int corner = 0; corner < CORNERS; corner++)
            {
                for (int step = 0; step <= BODY_CHECK_STEPS; step++)
                {
                    Vector3 local = new Vector3(
                        bounds.center.x + SignOf(corner, 0) * bounds.extents.x,
                        bounds.center.y + ((float)step / BODY_CHECK_STEPS - 0.5f) * bounds.size.y,
                        bounds.center.z + SignOf(corner, 1) * bounds.extents.z
                    );

                    worst = math.max(
                        worst,
                        CharacterBodyVolume.Penetration(origin + rotation * local, 0f, 1f)
                    );
                }
            }

            Assert.That(worst, Is.LessThan(ALLOWED_BODY_PENETRATION), weapon.Name + "/" + piece.Name + ": модель в теле");
        }

        private static bool IsHand(CreatureBone bone)
        {
            return bone == CreatureBone.LeftHand || bone == CreatureBone.RightHand;
        }

        private static float SignOf(int corner, int axis)
        {
            return (corner >> axis & 1) == 0 ? -1f : 1f;
        }

        /// <remarks>
        /// Геометрия остаётся в сетевом префабе, описание арматуры приходит из загруженного
        /// конфига. Поиск не меняет префаб на диске или его кэш в AssetDatabase.
        /// </remarks>
        private static Transform[] LoadRig()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PREFAB_PATH);

            Assert.That(prefab, Is.Not.Null, PLAYER_PREFAB_PATH);

            CreatureRigView view = prefab.GetComponentInChildren<CreatureRigView>();

            Assert.That(view, Is.Not.Null, "в префабе игрока нет вью арматуры");
            CreatureRigDefinition definition = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(CHARACTER_RIG_PATH);
            Assert.That(definition, Is.Not.Null, CHARACTER_RIG_PATH);

            return CreatureRigBinder.Bind(view.transform, definition);
        }

        private static WeaponVisualCatalog LoadCatalog()
        {
            WeaponVisualCatalog catalog = AssetDatabase.LoadAssetAtPath<WeaponVisualCatalog>(CATALOG_PATH);

            Assert.That(catalog, Is.Not.Null, CATALOG_PATH);

            return catalog;
        }
    }
}
