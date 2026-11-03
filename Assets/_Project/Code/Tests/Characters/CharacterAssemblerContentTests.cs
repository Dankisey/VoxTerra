using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Editor.Content;
using _Project.Code.Tests.Infrastructure;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class CharacterAssemblerContentTests
    {
        private const float HEAD_TURN_DEGREES = 35f;
        private const float ANGLE_TOLERANCE = 0.0001f;

        private readonly TestContentFinder _contentFinder = new TestContentFinder();

        private GameObject _root;
        private CreatureRigView _view;
        private CreatureRigDefinition _rig;
        private CharacterPartCatalog _parts;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Loaded character rig");
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(TestAssetPaths.CHARACTER_RIG_MODEL);
            _rig = _contentFinder.LoadGameplayAssets().CharacterRig;
            _parts = _contentFinder.LoadGameplayAssets().CharacterCatalog;
            Assert.That(model, Is.Not.Null);
            Assert.That(_rig, Is.Not.Null);
            Assert.That(_parts, Is.Not.Null);
            Object.Instantiate(model, _root.transform, false);
            _view = _testComposition.AddComponent<CreatureRigView>(_root);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
                Object.DestroyImmediate(_root);
        }

        [Test]
        public void RigCanBindBeforeNetworkAppearanceArrives()
        {
            CharacterAssembler assembler = new CharacterAssembler(_parts, null, rig: _rig, bonePlacementDependency: _testComposition.Get<BonePlacement>(), damageFlashPainterDependency: _testComposition.Get<DamageFlashPainter>(), humanRestSizeReaderDependency: _testComposition.Get<HumanRestSizeReader>(), partPicker: _testComposition.Get<AppearancePartPicker>(), colorGroupPainter: _testComposition.Get<ColorGroupPainter>());
            assembler.BindRig(_view);

            Assert.That(_view.Definition, Is.SameAs(_rig));
            Assert.That(_view.BoneOf(CreatureBone.Head), Is.Not.Null);
            Assert.That(_view.BoneOf(CreatureBone.LeftFoot), Is.Not.Null);
            Assert.That(_root.GetComponentsInChildren<MeshRenderer>(), Is.Empty);
        }

        [Test]
        public void LoadedRig_BindsBeforeAttachingAllPresetParts()
        {
            Assert.That(_view.Definition, Is.Null);
            AppearanceSet appearance = _parts.DefaultAppearance;
            CharacterAssembler assembler = new CharacterAssembler(_parts, null, rig: _rig, bonePlacementDependency: _testComposition.Get<BonePlacement>(), damageFlashPainterDependency: _testComposition.Get<DamageFlashPainter>(), humanRestSizeReaderDependency: _testComposition.Get<HumanRestSizeReader>(), partPicker: _testComposition.Get<AppearancePartPicker>(), colorGroupPainter: _testComposition.Get<ColorGroupPainter>());
            CharacterAssembly assembly = assembler.Assemble(_view, appearance);
            PickedAppearance picked = new PickedAppearance();
            Assert.That(new AppearancePartPicker().TryPick(appearance, _parts, picked), Is.True);
            int expectedParts = CharacterCatalogLimits.MAIN_SLOT_COUNT + picked.Attachments.Count + PieceCountOf(picked);

            Assert.That(_view.Definition, Is.SameAs(_rig));
            Assert.That(_view.BoneOf(CreatureBone.Head), Is.Not.Null);
            Assert.That(assembly.Renderers.Count, Is.EqualTo(expectedParts));
            Assert.That(_parts.TryGetPart(picked.MainParts[(int)CharacterSlot.Head], out CharacterPart head), Is.True);
            Transform headPart = _view.BoneOf(head.Bone).Find(head.Name);
            Assert.That(headPart, Is.Not.Null, "Head part must attach to an already bound bone.");
        }

        [Test]
        public void ExistingRig_ReassemblyKeepsTheOriginalRestPose()
        {
            _view.Bind(_rig);
            Quaternion rest = _view.RestRotationOf(CreatureBone.Head);
            Transform head = _view.BoneOf(CreatureBone.Head);
            head.localRotation *= Quaternion.Euler(0f, HEAD_TURN_DEGREES, 0f);
            Quaternion posed = head.localRotation;
            CharacterAssembler assembler = new CharacterAssembler(_parts, null, rig: _rig, bonePlacementDependency: _testComposition.Get<BonePlacement>(), damageFlashPainterDependency: _testComposition.Get<DamageFlashPainter>(), humanRestSizeReaderDependency: _testComposition.Get<HumanRestSizeReader>(), partPicker: _testComposition.Get<AppearancePartPicker>(), colorGroupPainter: _testComposition.Get<ColorGroupPainter>());
            assembler.Assemble(_view, _parts.DefaultAppearance);

            Assert.That(Quaternion.Angle(_view.RestRotationOf(CreatureBone.Head), rest), Is.LessThan(ANGLE_TOLERANCE));
            Assert.That(Quaternion.Angle(head.localRotation, posed), Is.LessThan(ANGLE_TOLERANCE));
        }

        private int PieceCountOf(PickedAppearance picked)
        {
            List<byte> ids = new List<byte>(picked.MainParts);
            ids.AddRange(picked.Attachments);
            int count = 0;

            foreach (byte id in ids)
            {
                if (_parts.TryGetPart(id, out CharacterPart part))
                    count += part.Pieces.Length;
            }

            return count;
        }
    }
}
