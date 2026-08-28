using System.Collections.Generic;
using System.IO;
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
        private const string RIG_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_SCRIPT_PATH = "Tools/Blender/build_character_rig.py";
        private const string RIG_HEIGHT_KEY = "HEIGHT = ";
        private const string PLAYER_SETTINGS_PATH = "Assets/_Project/Settings/Players/PlayerSettings.asset";
        private const string SHAPE_HEIGHT_FIELD = "_capsuleHeight";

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

            Assert.IsTrue(CharacterCatalogValidation.TryValidateParts(_catalog.Parts, errors), string.Join("; ", errors));
        }

        [Test]
        public void Catalog_PresetsAreValid()
        {
            List<string> errors = new List<string>();

            foreach (CharacterPreset preset in _catalog.Presets)
                CharacterCatalogValidation.TryValidatePreset(preset, _catalog.Parts, errors);

            Assert.IsEmpty(errors, string.Join("; ", errors));
        }

        [Test]
        public void Rig_AvatarIsHuman()
        {
            Animator animator = CreateRig();

            Assert.IsNotNull(animator.avatar);
            Assert.IsTrue(animator.avatar.isValid);
            Assert.IsTrue(animator.avatar.isHuman);
        }

        /// <remarks>
        /// Кость, которой нет в аватаре, — это часть, которая молча не появится на персонаже:
        /// ни ошибки, ни предупреждения, просто нет руки.
        /// </remarks>
        [Test]
        public void Catalog_EveryPartHasItsBone()
        {
            Animator animator = CreateRig();

            foreach (CharacterPart part in _catalog.Parts)
                Assert.IsNotNull(animator.GetBoneTransform(part.Bone), part.Name + " ссылается на кость " + part.Bone);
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
        /// Масштаб корня выводится из высоты формы, а не проставляется руками. Единичным он
        /// остаётся ровно пока высота формы равна росту арматуры — а от этого зависит, что
        /// арт-воксель в игре равен 1/16 блока, а не какому-то числу рядом.
        ///
        /// Ассет читается через <see cref="SerializedObject"/>, потому что тип настроек живёт
        /// в сборке сервера, а тестовая сборка на неё не ссылается. Тест и стережёт не код
        /// сервера, а <b>число в ассете</b>: его правит человек, и правит редко — тем легче
        /// не заметить, что масштаб поехал.
        /// </remarks>
        [Test]
        public void ShapeHeightInSettings_MatchesRigHeight()
        {
            float height = ShapeHeightFromSettings();

            Assert.AreEqual(CharacterRigConstants.RIG_HEIGHT, height, 0.0001f,
                "Высота формы в PlayerSettings разъехалась с ростом арматуры");
        }

        [Test]
        public void ScaleForShapeHeightInSettings_IsExactlyOne()
        {
            Assert.AreEqual(1f, CharacterRigConstants.ScaleFor(ShapeHeightFromSettings()), 0.0001f);
        }

        /// <remarks>
        /// Форма — источник истины, модель подгоняется под неё. Обратное направление
        /// запрещено: считать форму из габарита модели значит отдать художнику проходимость
        /// проёмов, и он будет менять её, перерисовывая шляпу.
        /// </remarks>
        [Test]
        public void ScaleFor_FollowsShapeHeight()
        {
            Assert.AreEqual(1f, CharacterRigConstants.ScaleFor(CharacterRigConstants.RIG_HEIGHT), 0.0001f);
            Assert.AreEqual(2f, CharacterRigConstants.ScaleFor(CharacterRigConstants.RIG_HEIGHT * 2f), 0.0001f);
            Assert.AreEqual(0.5f, CharacterRigConstants.ScaleFor(CharacterRigConstants.RIG_HEIGHT * 0.5f), 0.0001f);
        }

        private static float ShapeHeightFromSettings()
        {
            ScriptableObject settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(PLAYER_SETTINGS_PATH);

            Assert.IsNotNull(settings, PLAYER_SETTINGS_PATH);

            SerializedProperty property = new SerializedObject(settings).FindProperty(SHAPE_HEIGHT_FIELD);

            Assert.IsNotNull(property, SHAPE_HEIGHT_FIELD);

            return property.floatValue;
        }

        private Animator CreateRig()
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(RIG_PATH);

            Assert.IsNotNull(asset, RIG_PATH);

            _rig = Object.Instantiate(asset);

            Animator animator = _rig.GetComponent<Animator>();

            Assert.IsNotNull(animator, "У арматуры нет Animator");

            return animator;
        }
    }
}
