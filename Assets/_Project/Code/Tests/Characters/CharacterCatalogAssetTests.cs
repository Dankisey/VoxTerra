using System.Collections.Generic;
using System.IO;
using System.Reflection;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    /// <summary>
    /// Проверка настоящих ассетов: каталог частей, арматура и то, что они не разъехались.
    /// </summary>
    /// <remarks>
    /// Единственный набор тестов в проекте, который читает ассеты с диска, и это сознательно:
    /// ловить он должен именно правку ассета — новую часть шире коробки, пресет со ссылкой
    /// на удалённую часть, переименованную кость. На выдуманных данных такое не поймать.
    ///
    /// Арматура инстанцируется из FBX, а не из префаба игрока: у префаба на корне сетевые
    /// компоненты, а тесту нужен только скелет.
    /// </remarks>
    [TestFixture]
    public sealed class CharacterCatalogAssetTests
    {
        private const string CATALOG_PATH = "Assets/_Project/Settings/Characters/CharacterPartCatalog.asset";
        private const string RIG_DEFINITION_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string RIG_CATALOG_PATH = "Assets/_Project/Settings/Characters/Rigs/CreatureRigCatalog.asset";
        private const string RIG_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_SCRIPT_PATH = "Tools/Blender/build_character_rig.py";
        private const string RIG_HEIGHT_KEY = "HEIGHT = ";
        private const string PLAYER_SETTINGS_PATH = "Assets/_Project/Settings/Players/PlayerSettings.asset";
        private const string SHAPE_HEIGHT_FIELD = "_capsuleHeight";
        private const float RIG_VOXELS = 32f;

        private CharacterPartCatalog _catalog;
        private GameObject _rig;

        [SetUp]
        public void SetUp()
        {
            _catalog = AssetDatabase.LoadAssetAtPath<CharacterPartCatalog>(CATALOG_PATH);
        }

        [TearDown]
        public void TearDown()
        {
            if (_rig != null)
                Object.DestroyImmediate(_rig);

            _rig = null;
        }

        [Test]
        public void Catalog_Exists()
        {
            Assert.IsNotNull(_catalog, CATALOG_PATH);
            Assert.IsNotEmpty(_catalog.Parts);
            Assert.IsNotNull(_catalog.DefaultPreset);
        }

        [Test]
        public void Catalog_PartsAreValid()
        {
            List<string> errors = new List<string>();

            Assert.IsTrue(CharacterCatalogValidator.TryValidateParts(_catalog.Parts, errors), string.Join("; ", errors));
        }

        [Test]
        public void Catalog_PresetsAreValid()
        {
            List<string> errors = new List<string>();

            foreach (CharacterPreset preset in _catalog.Presets)
                CharacterCatalogValidator.TryValidatePreset(preset, _catalog.Parts, errors);

            Assert.IsEmpty(errors, string.Join("; ", errors));
        }

        /// <remarks>
        /// Процедурный удар пишет позвоночник и грудь абсолютными мировыми поворотами.
        /// После него обе кости обязаны вернуться к сохранённым локальным поворотам покоя,
        /// иначе финальная скрутка остаётся на персонаже до следующей полной перезаписи позы.
        /// </remarks>
        [Test]
        public void RigView_RestoreTorsoReturnsStrikeRotationToRest()
        {
            GameObject rig = CreateRig();
            GameObject wrapper = new GameObject("Rig View Test");

            wrapper.SetActive(false);
            rig.transform.SetParent(wrapper.transform, false);
            _rig = wrapper;

            CharacterRigView view = wrapper.AddComponent<CharacterRigView>();
            SerializedObject serialized = new SerializedObject(view);

            serialized.FindProperty("_rig").objectReferenceValue = LoadRigDefinition();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            wrapper.SetActive(true);

            MethodInfo bind = typeof(CharacterRigView).GetMethod(
                "BindRig",
                BindingFlags.Instance | BindingFlags.NonPublic
            );

            Assert.That(bind, Is.Not.Null);
            bind.Invoke(view, null);

            Transform spine = view.BoneOf(CreatureBone.Spine);
            Transform chest = view.BoneOf(CreatureBone.Chest);

            Assert.That(spine, Is.Not.Null);
            Assert.That(chest, Is.Not.Null);
            Quaternion spineRest = spine.localRotation;
            Quaternion chestRest = chest.localRotation;

            spine.localRotation *= Quaternion.Euler(18f, 24f, 0f);
            chest.localRotation *= Quaternion.Euler(-12f, 38f, 0f);

            view.RestoreTorso(1f);

            Assert.That(Quaternion.Angle(spine.localRotation, spineRest), Is.LessThan(0.01f));
            Assert.That(Quaternion.Angle(chest.localRotation, chestRest), Is.LessThan(0.01f));
        }

        /// <remarks>
        /// Гуманоидная разметка снята с арматуры вместе с аватаром, и вернуться она может
        /// только руками — галкой в импортёре. Вернётся — на объекте снова появится
        /// проигрыватель поз, который пишет кости каждый кадр и спорит с процедурным слоем
        /// за одни и те же трансформы. Симптом при этом тихий: перекрученное набок тело.
        /// </remarks>
        [Test]
        public void Rig_ImportsWithoutAnAvatar()
        {
            ModelImporter importer = AssetImporter.GetAtPath(RIG_PATH) as ModelImporter;

            Assert.IsNotNull(importer, RIG_PATH);
            Assert.AreEqual(ModelImporterAnimationType.None, importer.animationType);
        }

        /// <remarks>
        /// Кость, которой нет в арматуре, — это часть, которая молча не появится на персонаже:
        /// ни ошибки, ни предупреждения, просто нет руки.
        /// </remarks>
        [Test]
        public void Catalog_EveryPartHasItsBone()
        {
            Transform[] bones = BindRig();

            foreach (CharacterPart part in _catalog.Parts)
                Assert.IsNotNull(CreatureRigBinder.BoneOf(bones, part.Bone), part.Name + " ссылается на кость " + part.Bone);
        }

        [Test]
        public void RigDefinition_IsValid()
        {
            List<string> errors = new List<string>();

            Assert.IsTrue(CreatureRigValidator.TryValidateRig(LoadRigDefinition(), errors), string.Join("; ", errors));
        }

        [Test]
        public void RigCatalog_IsValid()
        {
            CreatureRigCatalog catalog = AssetDatabase.LoadAssetAtPath<CreatureRigCatalog>(RIG_CATALOG_PATH);

            Assert.IsNotNull(catalog, RIG_CATALOG_PATH);
            Assert.IsNotEmpty(catalog.Rigs);

            List<string> errors = new List<string>();

            Assert.IsTrue(CreatureRigValidator.TryValidateCatalog(catalog.Rigs, errors), string.Join("; ", errors));
        }

        /// <remarks>
        /// Описание арматуры пришло на смену гуманоидному аватару, и разъехаться с настоящей
        /// иерархией ему теперь ничто не мешает: переименовали кость в Blender — слот молча
        /// остался пустым. Проверка ловит ровно это.
        /// </remarks>
        [Test]
        public void RigDefinition_FindsEveryBoneItDeclares()
        {
            CreatureRigDefinition definition = LoadRigDefinition();
            Transform[] bones = CreatureRigBinder.Bind(CreateRig().transform, definition);

            foreach (CreatureRigSlot slot in definition.Slots)
            {
                Assert.IsNotNull(
                    CreatureRigBinder.BoneOf(bones, slot.Slot),
                    "в арматуре нет кости " + slot.BoneName + " для слота " + slot.Slot
                );
            }
        }

        /// <remarks>
        /// Масштаб модели считается как «высота формы делить на рост арматуры». Второе число
        /// живёт в двух местах: в скрипте сборки арматуры и в константе для рантайма.
        /// Связи между ними нет, и компилятор о расхождении не скажет.
        /// </remarks>
        [Test]
        public void RigHeightConstant_MatchesBlenderScript()
        {
            string path = Path.Combine(Application.dataPath, "..", RIG_SCRIPT_PATH);

            Assert.IsTrue(File.Exists(path), path);

            string script = File.ReadAllText(path);
            int start = script.IndexOf(RIG_HEIGHT_KEY, System.StringComparison.Ordinal);

            Assert.AreNotEqual(-1, start, "В скрипте нет строки с ростом арматуры");

            start += RIG_HEIGHT_KEY.Length;

            int end = start;

            while (end < script.Length && (char.IsDigit(script[end]) || script[end] == '.'))
                end++;

            float height = float.Parse(script.Substring(start, end - start), System.Globalization.CultureInfo.InvariantCulture);

            Assert.AreEqual(CharacterRigConstants.RIG_HEIGHT, height, 0.0001f);
        }

        /// <remarks>
        /// Форма столкновений — источник истины, модель подгоняется под неё масштабом корня.
        /// Число в ассете обязано совпадать с тем, под которое собрана арматура, иначе
        /// масштаб перестаёт быть единичным и арт-воксель перестаёт быть 1/16 блока.
        ///
        /// Ассет читается через <see cref="SerializedObject"/>, потому что тип настроек живёт
        /// в сборке сервера, а тестовая сборка на неё не ссылается. Тест и стережёт не код
        /// сервера, а <b>число в ассете</b>: его правит человек, и правит редко — тем легче
        /// не заметить, что рост поехал.
        /// </remarks>
        [Test]
        public void ShapeHeightInSettings_MatchesShapeHeightConstant()
        {
            float height = ShapeHeightFromSettings();

            Assert.AreEqual(CharacterRigConstants.SHAPE_HEIGHT, height, 0.0001f,
                "Высота формы в PlayerSettings разъехалась с высотой, под которую собрана арматура"
            );
        }

        [Test]
        public void ScaleForShapeHeightInSettings_IsExactlyOne()
        {
            Assert.AreEqual(1f, CharacterRigConstants.ScaleFor(ShapeHeightFromSettings()), 0.0001f);
        }

        /// <remarks>
        /// Два числа роста разведены сознательно, и тест стережёт обе половины развилки.
        /// Модель — целое число арт-вокселей, иначе меш части, у которого пивот сидит
        /// на кости, повисает в полувокселе от земли. Форма — <b>ниже двух метров</b>,
        /// иначе персонаж ростом ровно в два блока перестаёт проходить под потолком
        /// в два блока: <c>VoxelBox</c> считает верх коробки как <c>ceil(y + height) - 1</c>,
        /// и любой снос ступней вверх на тысячную поднимает верхний слой на блок.
        /// </remarks>
        [Test]
        public void RigHeight_IsWholeArtVoxels_AndShapeFitsUnderTwoBlocks()
        {
            float voxels = CharacterRigConstants.RIG_HEIGHT / CharacterCatalogLimits.ART_VOXEL_SIZE;

            Assert.AreEqual(RIG_VOXELS, voxels, 0.0001f, "Рост арматуры перестал быть целым числом арт-вокселей");
            Assert.Less(CharacterRigConstants.SHAPE_HEIGHT, 2f, "Форма столкновений не проходит под потолком в два блока");
            Assert.AreEqual(
                CharacterCatalogLimits.ART_VOXEL_SIZE,
                CharacterRigConstants.RIG_HEIGHT - CharacterRigConstants.SHAPE_HEIGHT,
                0.0001f,
                "Запас между моделью и формой перестал быть ровно вокселем"
            );
        }

        /// <remarks>
        /// Форма — источник истины, модель подгоняется под неё. Обратное направление
        /// запрещено: считать форму из габарита модели значит отдать художнику проходимость
        /// проёмов, и он будет менять её, перерисовывая шляпу.
        /// </remarks>
        [Test]
        public void ScaleFor_FollowsShapeHeight()
        {
            Assert.AreEqual(1f, CharacterRigConstants.ScaleFor(CharacterRigConstants.SHAPE_HEIGHT), 0.0001f);
            Assert.AreEqual(2f, CharacterRigConstants.ScaleFor(CharacterRigConstants.SHAPE_HEIGHT * 2f), 0.0001f);
            Assert.AreEqual(0.5f, CharacterRigConstants.ScaleFor(CharacterRigConstants.SHAPE_HEIGHT * 0.5f), 0.0001f);
        }

        private static float ShapeHeightFromSettings()
        {
            ScriptableObject settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(PLAYER_SETTINGS_PATH);

            Assert.IsNotNull(settings, PLAYER_SETTINGS_PATH);

            SerializedProperty property = new SerializedObject(settings).FindProperty(SHAPE_HEIGHT_FIELD);

            Assert.IsNotNull(property, SHAPE_HEIGHT_FIELD);

            return property.floatValue;
        }

        private static CreatureRigDefinition LoadRigDefinition()
        {
            CreatureRigDefinition rig = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_DEFINITION_PATH);

            Assert.IsNotNull(rig, RIG_DEFINITION_PATH);

            return rig;
        }

        private Transform[] BindRig()
        {
            return CreatureRigBinder.Bind(CreateRig().transform, LoadRigDefinition());
        }

        private GameObject CreateRig()
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(RIG_PATH);

            Assert.IsNotNull(asset, RIG_PATH);

            _rig = Object.Instantiate(asset);

            return _rig;
        }
    }
}
