using System.Collections.Generic;
using System.IO;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;
using PlayerSettings = _Project.Code.Server.Features.Players.PlayerSettings;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class CharacterCatalogAssetTests
    {
        private const string RIG_SCRIPT_PATH = "Tools/Blender/build_character_rig.py";
        private const string RIG_HEIGHT_KEY = "HEIGHT = ";
        private const float RIG_VOXELS = 32f;
        private const int COLOR_GROUP_UV_CHANNEL = 1;

        private readonly PreviewObjectCreator _previewObjectCreator;
        private readonly TestContentFinder _contentFinder = new TestContentFinder();

        private CharacterPartCatalog _catalog;
        private GameObject _rig;
        private Scene _preview;
        private OpenScenesSnapshot _openScenes;
        private readonly CharacterCatalogValidator _characterCatalogValidator;
        private readonly CharacterRigConstants _characterRigConstants;
        private readonly CreatureRigBinder _creatureRigBinder;
        private readonly CreatureRigValidator _creatureRigValidator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CharacterCatalogAssetTests()
        {
            _previewObjectCreator = _testComposition.Get<PreviewObjectCreator>();
            _characterCatalogValidator = _testComposition.Get<CharacterCatalogValidator>();
            _characterRigConstants = _testComposition.Get<CharacterRigConstants>();
            _creatureRigBinder = _testComposition.Get<CreatureRigBinder>();
            _creatureRigValidator = _testComposition.Get<CreatureRigValidator>();
        }

        [SetUp]
        public void SetUp()
        {
            _openScenes = new OpenScenesSnapshot();

            _catalog = _contentFinder.LoadGameplayAssets().CharacterCatalog;
            _preview = EditorSceneManager.NewPreviewScene();
        }

        [TearDown]
        public void TearDown()
        {
            if (_rig != null)
                Object.DestroyImmediate(_rig);

            _rig = null;
            EditorSceneManager.ClosePreviewScene(_preview);

            _openScenes.AssertUnchanged();
        }

        [Test]
        public void Catalog_Exists()
        {
            Assert.IsNotNull(_catalog, "GameplayAssets has no character catalog");
            Assert.IsNotEmpty(_catalog.Parts);
            Assert.IsNotEmpty(_catalog.Races);
            Assert.IsTrue(_catalog.DefaultAppearance.HasRace);
        }

        [Test]
        public void Catalog_PartsAreValid()
        {
            List<string> errors = new List<string>();

            Assert.IsTrue(_characterCatalogValidator.TryValidateParts(_catalog.Parts, errors), string.Join("; ", errors));
        }

        [Test]
        public void Catalog_RacesAreValid()
        {
            List<string> errors = new List<string>();

            Assert.IsTrue(_characterCatalogValidator.TryValidateRaces(_catalog, errors), string.Join("; ", errors));
        }

        [Test]
        public void Catalog_DefaultAppearance_CanBeBuilt()
        {
            Assert.IsTrue(new AppearancePartPicker().TryPick(_catalog.DefaultAppearance, _catalog, new PickedAppearance()));
        }

        [Test]
        public void EveryPart_CarriesAColorGroupForEachVertex()
        {
            List<Vector2> groups = new List<Vector2>();

            foreach (CharacterPart part in _catalog.Parts)
            {
                part.Mesh.GetUVs(COLOR_GROUP_UV_CHANNEL, groups);

                Assert.AreEqual(part.Mesh.vertexCount, groups.Count, part.Name);
            }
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
            ModelImporter importer = AssetImporter.GetAtPath(TestAssetPaths.CHARACTER_RIG_MODEL) as ModelImporter;

            Assert.IsNotNull(importer, TestAssetPaths.CHARACTER_RIG_MODEL);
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
            CreatureRigCatalog catalog = AssetDatabase.LoadAssetAtPath<CreatureRigCatalog>(TestAssetPaths.CREATURE_RIG_CATALOG);

            Assert.IsNotNull(catalog, TestAssetPaths.CREATURE_RIG_CATALOG);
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
        public void RigModel_HasEachBoneOfTheRigDefinitionExactlyOnce()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(TestAssetPaths.CHARACTER_RIG_MODEL);
            List<string> errors = new List<string>();

            Assert.IsNotNull(model, TestAssetPaths.CHARACTER_RIG_MODEL);
            Assert.IsTrue(_creatureRigValidator.TryValidateModel(LoadRigDefinition(), model.transform, TestAssetPaths.CHARACTER_RIG_MODEL, errors), string.Join("; ", errors));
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
            PlayerSettings settings = _contentFinder.LoadGameplayAssets().PlayerSettings;

            Assert.IsNotNull(settings, "GameplayAssets has no player settings");

            SerializedProperty property = new SerializedObject(settings).FindProperty(PlayerSettings.CAPSULE_HEIGHT_FIELD);

            Assert.IsNotNull(property, PlayerSettings.CAPSULE_HEIGHT_FIELD);

            return property.floatValue;
        }

        private CreatureRigDefinition LoadRigDefinition()
        {
            CreatureRigDefinition rig = _contentFinder.LoadGameplayAssets().CharacterRig;

            Assert.IsNotNull(rig, "GameplayAssets has no character rig");

            return rig;
        }

        private Transform[] BindRig()
        {
            return _creatureRigBinder.Bind(CreateRig().transform, LoadRigDefinition());
        }

        private GameObject CreateRig()
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(TestAssetPaths.CHARACTER_RIG_MODEL);

            Assert.IsNotNull(asset, TestAssetPaths.CHARACTER_RIG_MODEL);

            _rig = CreateInPreview(() => Object.Instantiate(asset));

            return _rig;
        }

        private GameObject CreateInPreview(System.Func<GameObject> create)
        {
            GameObject created = _previewObjectCreator.CreateIn(_preview, create);
            Assert.AreEqual(_preview, created.scene);

            return created;
        }
    }
}
