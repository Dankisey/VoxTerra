using System.Collections.Generic;
using System.IO;
using System.Reflection;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Characters
{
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

        private readonly BindingFlags _sceneMethodFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly MethodInfo _setTarget;
        private readonly MethodInfo _getTarget;
        private readonly MethodInfo _clearTarget;
        private CharacterPartCatalog _catalog;
        private GameObject _rig;
        private Scene _preview;
        private SceneState[] _scenes;
        private readonly CharacterCatalogValidator _characterCatalogValidator;
        private readonly CharacterRigConstants _characterRigConstants;
        private readonly CreatureRigBinder _creatureRigBinder;
        private readonly CreatureRigValidator _creatureRigValidator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CharacterCatalogAssetTests()
        {
            _setTarget = typeof(EditorSceneManager).GetMethod("SetTargetSceneForNewGameObjects", _sceneMethodFlags, null, new[] { typeof(Scene) }, null);
            _getTarget = typeof(EditorSceneManager).GetMethod("GetTargetSceneForNewGameObjects", _sceneMethodFlags);
            _clearTarget = typeof(EditorSceneManager).GetMethod("ClearTargetSceneForNewGameObjects", _sceneMethodFlags);
            _characterCatalogValidator = _testComposition.Get<CharacterCatalogValidator>();
            _characterRigConstants = _testComposition.Get<CharacterRigConstants>();
            _creatureRigBinder = _testComposition.Get<CreatureRigBinder>();
            _creatureRigValidator = _testComposition.Get<CreatureRigValidator>();
        }

        [SetUp]
        public void SetUp()
        {
            Assert.NotNull(_setTarget);
            Assert.NotNull(_getTarget);
            Assert.NotNull(_clearTarget);
            _scenes = new SceneState[SceneManager.sceneCount];

            for (int index = 0; index < _scenes.Length; index++)
                _scenes[index] = new SceneState(SceneManager.GetSceneAt(index));

            _catalog = AssetDatabase.LoadAssetAtPath<CharacterPartCatalog>(CATALOG_PATH);
            _preview = EditorSceneManager.NewPreviewScene();
        }

        [TearDown]
        public void TearDown()
        {
            if (_rig != null)
                Object.DestroyImmediate(_rig);

            _rig = null;
            EditorSceneManager.ClosePreviewScene(_preview);

            foreach (SceneState scene in _scenes)
                scene.AssertUnchanged();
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

            Assert.IsTrue(_characterCatalogValidator.TryValidateParts(_catalog.Parts, errors), string.Join("; ", errors));
        }

        [Test]
        public void Catalog_PresetsAreValid()
        {
            List<string> errors = new List<string>();

            foreach (CharacterPreset preset in _catalog.Presets)
                _characterCatalogValidator.TryValidatePreset(preset, _catalog.Parts, errors);

            Assert.IsEmpty(errors, string.Join("; ", errors));
        }

        [Test]
        public void PoseComposer_EmptyLayersReturnStrikeRotationToRest()
        {
            GameObject rig = CreateRig();
            GameObject wrapper = CreateInPreview(() => new GameObject("Rig View Test"));

            rig.transform.SetParent(wrapper.transform, false);
            _rig = wrapper;

            CreatureRigView view = _testComposition.AddComponent<CreatureRigView>(wrapper);
            view.Bind(LoadRigDefinition());

            Transform spine = view.BoneOf(CreatureBone.Spine);
            Transform chest = view.BoneOf(CreatureBone.Chest);

            Assert.That(spine, Is.Not.Null);
            Assert.That(chest, Is.Not.Null);
            Quaternion spineRest = spine.localRotation;
            Quaternion chestRest = chest.localRotation;

            spine.localRotation *= Quaternion.Euler(18f, 24f, 0f);
            chest.localRotation *= Quaternion.Euler(-12f, 38f, 0f);

            PoseFrame frame = new PoseFrame(view, null, default(PoseClock), movementStepDependency: _testComposition.Get<MovementStep>());
            new PoseComposer(boneBlenderDependency: _testComposition.Get<BoneBlender>()).Compose(new IPoseLayer[0], frame);

            Assert.That(Quaternion.Angle(spine.localRotation, spineRest), Is.LessThan(0.01f));
            Assert.That(Quaternion.Angle(chest.localRotation, chestRest), Is.LessThan(0.01f));
        }

        [Test]
        public void Rig_ImportsWithoutAnAvatar()
        {
            ModelImporter importer = AssetImporter.GetAtPath(RIG_PATH) as ModelImporter;

            Assert.IsNotNull(importer, RIG_PATH);
            Assert.AreEqual(ModelImporterAnimationType.None, importer.animationType);
        }

        [Test]
        public void Catalog_EveryPartHasItsBone()
        {
            Transform[] bones = BindRig();

            foreach (CharacterPart part in _catalog.Parts)
                Assert.IsNotNull(_creatureRigBinder.BoneOf(bones, part.Bone), part.Name + " refers to bone " + part.Bone);
        }

        [Test]
        public void RigDefinition_IsValid()
        {
            List<string> errors = new List<string>();

            Assert.IsTrue(_creatureRigValidator.TryValidateRig(LoadRigDefinition(), errors), string.Join("; ", errors));
        }

        [Test]
        public void RigCatalog_IsValid()
        {
            CreatureRigCatalog catalog = AssetDatabase.LoadAssetAtPath<CreatureRigCatalog>(RIG_CATALOG_PATH);

            Assert.IsNotNull(catalog, RIG_CATALOG_PATH);
            Assert.IsNotEmpty(catalog.Rigs);

            List<string> errors = new List<string>();

            Assert.IsTrue(_creatureRigValidator.TryValidateCatalog(catalog.Rigs, errors), string.Join("; ", errors));
        }

        [Test]
        public void RigDefinition_FindsEveryBoneItDeclares()
        {
            CreatureRigDefinition definition = LoadRigDefinition();
            Transform[] bones = _creatureRigBinder.Bind(CreateRig().transform, definition);

            foreach (CreatureRigSlot slot in definition.Slots)
            {
                Assert.IsNotNull(_creatureRigBinder.BoneOf(bones, slot.Slot),
                    "rig has no bone " + slot.BoneName + " for slot " + slot.Slot
                );
            }
        }

        [Test]
        public void RigHeightConstant_MatchesBlenderScript()
        {
            string path = Path.Combine(Application.dataPath, "..", RIG_SCRIPT_PATH);

            Assert.IsTrue(File.Exists(path), path);

            string script = File.ReadAllText(path);
            int start = script.IndexOf(RIG_HEIGHT_KEY, System.StringComparison.Ordinal);

            Assert.AreNotEqual(-1, start, "Script has no rig height line");

            start += RIG_HEIGHT_KEY.Length;

            int end = start;

            while (end < script.Length && (char.IsDigit(script[end]) || script[end] == '.'))
                end++;

            float height = float.Parse(script.Substring(start, end - start), System.Globalization.CultureInfo.InvariantCulture);

            Assert.AreEqual(CharacterRigConstants.RIG_HEIGHT, height, 0.0001f);
        }

        [Test]
        public void ShapeHeightInSettings_MatchesShapeHeightConstant()
        {
            float height = ShapeHeightFromSettings();

            Assert.AreEqual(CharacterRigConstants.SHAPE_HEIGHT, height, 0.0001f,
                "PlayerSettings shape height differs from rig design height"
            );
        }

        [Test]
        public void ScaleForShapeHeightInSettings_IsExactlyOne()
        {
            Assert.AreEqual(1f, _characterRigConstants.ScaleFor(ShapeHeightFromSettings()), 0.0001f);
        }

        [Test]
        public void RigHeight_IsWholeArtVoxels_AndShapeFitsUnderTwoBlocks()
        {
            float voxels = CharacterRigConstants.RIG_HEIGHT / CharacterCatalogLimits.ART_VOXEL_SIZE;

            Assert.AreEqual(RIG_VOXELS, voxels, 0.0001f, "Rig height is no longer a whole number of art voxels");
            Assert.Less(CharacterRigConstants.SHAPE_HEIGHT, 2f, "Collision shape cannot fit under a two-block ceiling");
            Assert.AreEqual(
                CharacterCatalogLimits.ART_VOXEL_SIZE,
                CharacterRigConstants.RIG_HEIGHT - CharacterRigConstants.SHAPE_HEIGHT,
                0.0001f,
                "Model-to-shape clearance is no longer exactly one voxel"
            );
        }

        [Test]
        public void ScaleFor_FollowsShapeHeight()
        {
            Assert.AreEqual(1f, _characterRigConstants.ScaleFor(CharacterRigConstants.SHAPE_HEIGHT), 0.0001f);
            Assert.AreEqual(2f, _characterRigConstants.ScaleFor(CharacterRigConstants.SHAPE_HEIGHT * 2f), 0.0001f);
            Assert.AreEqual(0.5f, _characterRigConstants.ScaleFor(CharacterRigConstants.SHAPE_HEIGHT * 0.5f), 0.0001f);
        }

        private float ShapeHeightFromSettings()
        {
            ScriptableObject settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(PLAYER_SETTINGS_PATH);

            Assert.IsNotNull(settings, PLAYER_SETTINGS_PATH);

            SerializedProperty property = new SerializedObject(settings).FindProperty(SHAPE_HEIGHT_FIELD);

            Assert.IsNotNull(property, SHAPE_HEIGHT_FIELD);

            return property.floatValue;
        }

        private CreatureRigDefinition LoadRigDefinition()
        {
            CreatureRigDefinition rig = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_DEFINITION_PATH);

            Assert.IsNotNull(rig, RIG_DEFINITION_PATH);

            return rig;
        }

        private Transform[] BindRig()
        {
            return _creatureRigBinder.Bind(CreateRig().transform, LoadRigDefinition());
        }

        private GameObject CreateRig()
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(RIG_PATH);

            Assert.IsNotNull(asset, RIG_PATH);

            _rig = CreateInPreview(() => Object.Instantiate(asset));

            return _rig;
        }

        private GameObject CreateInPreview(System.Func<GameObject> create)
        {
            Scene previous = (Scene)_getTarget.Invoke(null, null);

            try
            {
                _setTarget.Invoke(null, new object[] { _preview });
                GameObject created = create();
                Assert.AreEqual(_preview, created.scene);

                return created;
            }
            finally
            {
                bool hasOtherTarget = previous != SceneManager.GetActiveScene() && previous.IsValid() && previous.isLoaded;

                if (hasOtherTarget)
                    _setTarget.Invoke(null, new object[] { previous });
                else
                    _clearTarget.Invoke(null, null);
            }
        }

        private sealed class SceneState
        {
            private readonly Scene _scene;
            private readonly bool _dirty;
            private readonly int _roots;

            public SceneState(Scene scene)
            {
                _scene = scene;
                _dirty = scene.isDirty;
                _roots = scene.rootCount;
            }

            public void AssertUnchanged()
            {
                Assert.AreEqual(_dirty, _scene.isDirty, _scene.name);
                Assert.AreEqual(_roots, _scene.rootCount, _scene.name);
            }
        }
    }
}
