using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Combatants;
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatantHeadTopTests
    {
        private const float TOLERANCE = 0.0001f;

        private readonly List<Object> _created = new List<Object>();

        private Mesh _cube;
        private Transform _body;
        private Transform _head;
        private readonly CombatantHeadTop _combatantHeadTop;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatantHeadTopTests()
        {
            _combatantHeadTop = _testComposition.Get<CombatantHeadTop>();
        }

        [SetUp]
        public void SetUp()
        {
            CubeMeshBuilder builder = new CubeMeshBuilder(1);
            builder.AddCube(Vector3.zero, 1f, Color.white);
            _cube = builder.Build("CombatantHeadTopTestCube");
            _created.Add(_cube);
            _body = CreateObject("Body").transform;
            _head = CreateObject("Head").transform;
            _head.SetParent(_body, false);
            _head.localPosition = new Vector3(3f, 4f, 5f);
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = _created.Count - 1; index >= 0; index--)
                Object.DestroyImmediate(_created[index]);

            _created.Clear();
        }

        [Test]
        public void HeadTop_UsesItsBodyMeshAndExcludesBodyWeaponAndOutline()
        {
            MeshRenderer headPart = CreatePart("HeadPart", _head, new Vector3(0.5f, 1f, 0f), new Vector3(1f, 2f, 1f));
            MeshRenderer torso = CreatePart("Torso", _body, new Vector3(0f, 12f, 0f), new Vector3(1f, 4f, 1f));
            CreatePart("Weapon", _head, new Vector3(0f, 9f, 0f), Vector3.one);
            CreatePart("Outline", _head, new Vector3(0f, 11f, 0f), Vector3.one);
            MeshRenderer[] bodyParts = { headPart, torso };

            Vector3 top = _combatantHeadTop.Of(_head, bodyParts, Vector3.zero);

            Assert.That(top.x, Is.EqualTo(3f).Within(TOLERANCE));
            Assert.That(top.y, Is.EqualTo(6f).Within(TOLERANCE));
            Assert.That(top.z, Is.EqualTo(5f).Within(TOLERANCE));
        }

        [Test]
        public void HeadTop_FollowsWorldPoseAndScaleOfTheVisibleHead()
        {
            MeshRenderer headPart = CreatePart("HeadPart", _head, new Vector3(0.5f, 1f, 0f), new Vector3(1f, 2f, 1f));
            _head.position = new Vector3(-3f, 2f, 7f);
            _head.rotation = Quaternion.Euler(0f, 0f, 90f);
            _head.localScale = new Vector3(2f, 3f, 1f);

            Vector3 top = _combatantHeadTop.Of(_head, new[] { headPart }, Vector3.zero);

            Assert.That(top.x, Is.EqualTo(-3f).Within(TOLERANCE));
            Assert.That(top.y, Is.EqualTo(4f).Within(TOLERANCE));
            Assert.That(top.z, Is.EqualTo(7f).Within(TOLERANCE));
        }

        [Test]
        public void HeadTop_UpdatesWhenTheMeshMovesWithoutTheHeadBone()
        {
            MeshRenderer headPart = CreatePart("HeadPart", _head, new Vector3(0f, 1f, 0f), new Vector3(1f, 2f, 1f));
            MeshRenderer[] bodyParts = { headPart };
            Vector3 before = _combatantHeadTop.Of(_head, bodyParts, Vector3.zero);
            headPart.transform.localPosition += Vector3.up;

            Vector3 after = _combatantHeadTop.Of(_head, bodyParts, Vector3.zero);

            Assert.That(after.y, Is.EqualTo(before.y + 1f).Within(TOLERANCE));
            Assert.That(after.x, Is.EqualTo(_head.position.x).Within(TOLERANCE));
            Assert.That(after.z, Is.EqualTo(_head.position.z).Within(TOLERANCE));
        }

        [Test]
        public void HeadTop_NeverFallsBelowTheHeadJoint()
        {
            MeshRenderer lowerPart = CreatePart("LowerHeadPart", _head, new Vector3(0f, -2f, 0f), Vector3.one);

            Vector3 top = _combatantHeadTop.Of(_head, new[] { lowerPart }, Vector3.zero);

            Assert.That(top, Is.EqualTo(_head.position));
        }

        [Test]
        public void MissingHead_UsesTheProvidedFallback()
        {
            Vector3 fallback = new Vector3(1f, 2f, 3f);

            Vector3 top = _combatantHeadTop.Of(null, new MeshRenderer[0], fallback);

            Assert.That(top, Is.EqualTo(fallback));
        }

        private GameObject CreateObject(string name)
        {
            GameObject instance = new GameObject(name);
            _created.Add(instance);

            return instance;
        }

        private MeshRenderer CreatePart(string name, Transform parent, Vector3 position, Vector3 scale)
        {
            GameObject part = CreateObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.AddComponent<MeshFilter>().sharedMesh = _cube;

            return part.AddComponent<MeshRenderer>();
        }
    }
}
