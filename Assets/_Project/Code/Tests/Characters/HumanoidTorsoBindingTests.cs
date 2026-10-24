using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class HumanoidTorsoBindingTests
    {
        private const string MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const float VIEW_SCALE = 1.25f;
        private const float EPSILON = 0.0001f;

        private GameObject _root;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
                Object.DestroyImmediate(_root);
        }

        [TestCase(1f)]
        [TestCase(0.72f)]
        public void WholeTorso_UsesTheRigScaleOnce_AndFollowsTheHipsToChestSegment(float modelScale)
        {
            CreatureRigView view = CreateRig(modelScale);
            GameObject torso = new GameObject("Complete torso and belt");
            torso.transform.SetParent(view.transform, false);
            CharacterAssembly assembly = new CharacterAssembly(view, new List<GameObject>(), new List<MeshRenderer>(), torso.transform,
                damageFlashPainterDependency: _testComposition.Get<DamageFlashPainter>(),
                humanRestSizeReaderDependency: _testComposition.Get<HumanRestSizeReader>()
            );
            assembly.FitTorso();

            AssertVector(torso.transform.localScale, Vector3.one * modelScale);
            Transform hips = view.BoneOf(CreatureBone.Hips);
            Transform chest = view.BoneOf(CreatureBone.UpperChest);
            AssertVector(torso.transform.position, hips.position);

            float restLength = Vector3.Distance(hips.position, chest.position);
            Vector3 target = hips.position + view.transform.up * restLength + view.transform.forward * restLength;
            chest.position = target;
            assembly.FitTorso();

            const float DIAGONAL_LENGTH = 1.41421356f;
            AssertVector(torso.transform.localScale, new Vector3(modelScale, modelScale * DIAGONAL_LENGTH, modelScale));
            AssertVector(torso.transform.position, hips.position);
            AssertVector(torso.transform.up, (target - hips.position).normalized);

            Vector3 firstScale = torso.transform.localScale;
            assembly.FitTorso();
            AssertVector(torso.transform.localScale, firstScale);
        }

        private CreatureRigView CreateRig(float modelScale)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            CreatureRigDefinition definition = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            Assert.That(source, Is.Not.Null);
            Assert.That(definition, Is.Not.Null);
            _root = new GameObject("Humanoid torso view");
            _root.transform.SetPositionAndRotation(new Vector3(2f, 3f, 4f), Quaternion.Euler(0f, 35f, 0f));
            _root.transform.localScale = Vector3.one * VIEW_SCALE;
            GameObject model = Object.Instantiate(source, _root.transform, false);
            model.transform.localScale = Vector3.one * modelScale;
            CreatureRigView view = _testComposition.AddComponent<CreatureRigView>(_root);
            view.Bind(definition);

            return view;
        }

        private void AssertVector(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(EPSILON));
        }
    }
}
