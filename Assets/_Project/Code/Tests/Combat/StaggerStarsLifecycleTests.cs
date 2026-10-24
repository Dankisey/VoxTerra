using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Stagger;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class StaggerStarsLifecycleTests
    {
        private const string ROOT_NAME = "StaggerStars";
        private const string AREA_MATERIAL_PATH = "Assets/_Project/Art/Materials/Area.mat";
        private const float BODY_SCALE = 1f;
        private const float FRAME_SECONDS = 1f / 60f;
        private const float FULL_OPACITY = 1f;

        private readonly HashSet<int> _existingRoots = new HashSet<int>();
        private readonly List<Object> _ownedResources = new List<Object>();

        private StaggerStars _stars;
        private GameObject _root;
        private readonly StaggerStarMesh _staggerStarMesh;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public StaggerStarsLifecycleTests()
        {
            _staggerStarMesh = _testComposition.Get<StaggerStarMesh>();
        }

        [SetUp]
        public void SetUp()
        {
            foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (candidate.name == ROOT_NAME)
                    _existingRoots.Add(candidate.GetInstanceID());
            }

            Material source = AssetDatabase.LoadAssetAtPath<Material>(AREA_MATERIAL_PATH);
            Assert.That(source, Is.Not.Null);
            StaggerStarsVisual visual = new StaggerStarsVisual();
            Mesh mesh = _staggerStarMesh.Build(visual);
            Material cubeMaterial = new Material(source);
            Material trailMaterial = new Material(source);
            _ownedResources.Add(mesh);
            _ownedResources.Add(cubeMaterial);
            _ownedResources.Add(trailMaterial);
            _stars = new StaggerStars(mesh, cubeMaterial, trailMaterial, visual);
            List<GameObject> createdRoots = CreatedRoots();
            Assert.That(createdRoots.Count, Is.EqualTo(1));
            _root = createdRoots[0];
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject root in CreatedRoots())
                Object.DestroyImmediate(root);

            for (int index = _ownedResources.Count - 1; index >= 0; index--)
                Object.DestroyImmediate(_ownedResources[index]);

            _ownedResources.Clear();
            _existingRoots.Clear();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SceneTeardown_CanBeFollowedByRepeatedHideAndDestroy(bool wasShown)
        {
            if (wasShown)
                _stars.Show(Vector3.up, BODY_SCALE, FRAME_SECONDS, FULL_OPACITY);

            Assert.That(_root.activeSelf, Is.EqualTo(wasShown));
            Object.DestroyImmediate(_root);
            Assert.That(_root == null, Is.True);

            Assert.DoesNotThrow(() => _stars.Hide());
            Assert.DoesNotThrow(() => _stars.Hide());
            Assert.DoesNotThrow(() => _stars.Destroy());
            Assert.DoesNotThrow(() => _stars.Destroy());
        }

        private List<GameObject> CreatedRoots()
        {
            List<GameObject> created = new List<GameObject>();

            foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                bool isNewRoot = candidate.name == ROOT_NAME && _existingRoots.Contains(candidate.GetInstanceID()) == false;

                if (isNewRoot)
                    created.Add(candidate);
            }

            return created;
        }
    }
}
