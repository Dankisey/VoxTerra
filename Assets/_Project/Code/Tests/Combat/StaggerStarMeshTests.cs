using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Stagger;
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class StaggerStarMeshTests
    {
        private const int DEFAULT_COUNT = 5;
        private const float DEFAULT_CUBE_SIZE = 0.1f;
        private const float HALF_SIZE = 0.5f;
        private const float TOLERANCE = 0.0001f;
        private const int TRIANGLE_VERTICES = 3;
        private const int CUBE_CORNERS = 8;

        private StaggerStarsVisual _visual;
        private Mesh _mesh;
        private readonly StaggerStarMesh _staggerStarMesh;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public StaggerStarMeshTests()
        {
            _staggerStarMesh = _testComposition.Get<StaggerStarMesh>();
        }

        [SetUp]
        public void SetUp()
        {
            _visual = new StaggerStarsVisual();
            _mesh = _staggerStarMesh.Build(_visual);
        }

        [TearDown]
        public void TearDown()
        {
            if (_mesh != null)
                Object.DestroyImmediate(_mesh);
        }

        [Test]
        public void GoldenCube_IsSmallAndRotatesAroundItsCenterInAllThreeDimensions()
        {
            Bounds bounds = _mesh.bounds;

            Assert.That(_visual.Count, Is.EqualTo(DEFAULT_COUNT));
            Assert.That(_visual.CubeSize, Is.EqualTo(DEFAULT_CUBE_SIZE).Within(TOLERANCE));
            Assert.That(bounds.center.x, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(bounds.center.y, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(bounds.center.z, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(bounds.size.x, Is.EqualTo(_visual.CubeSize).Within(TOLERANCE));
            Assert.That(bounds.size.y, Is.EqualTo(_visual.CubeSize).Within(TOLERANCE));
            Assert.That(bounds.size.z, Is.EqualTo(_visual.CubeSize).Within(TOLERANCE));
        }

        [Test]
        public void GoldenCube_HasVerticesAtTheEightCornersOfItsVolume()
        {
            Vector3[] vertices = _mesh.vertices;
            float halfSize = _visual.CubeSize * HALF_SIZE;
            HashSet<Vector3> corners = new HashSet<Vector3>();
            Assert.That(vertices, Is.Not.Empty);

            foreach (Vector3 vertex in vertices)
            {
                Assert.That(Mathf.Abs(vertex.x), Is.EqualTo(halfSize).Within(TOLERANCE));
                Assert.That(Mathf.Abs(vertex.y), Is.EqualTo(halfSize).Within(TOLERANCE));
                Assert.That(Mathf.Abs(vertex.z), Is.EqualTo(halfSize).Within(TOLERANCE));
                corners.Add(vertex);
            }

            Assert.That(corners.Count, Is.EqualTo(CUBE_CORNERS));
        }

        [Test]
        public void GoldenCube_HasFlatOutwardNormalsForAllSixFaces()
        {
            Vector3[] vertices = _mesh.vertices;
            Vector3[] normals = _mesh.normals;
            int[] triangles = _mesh.triangles;
            HashSet<Vector3> directions = new HashSet<Vector3>();
            Vector3[] faceDirections = { Vector3.left, Vector3.right, Vector3.down, Vector3.up, Vector3.back, Vector3.forward };
            Assert.That(normals.Length, Is.EqualTo(vertices.Length));
            Assert.That(triangles, Is.Not.Empty);

            for (int index = 0; index < triangles.Length; index += TRIANGLE_VERTICES)
            {
                int first = triangles[index];
                int second = triangles[index + 1];
                int third = triangles[index + 2];
                Vector3 normal = normals[first];
                Vector3 surfaceNormal = Vector3.Cross(vertices[second] - vertices[first], vertices[third] - vertices[first]);

                Assert.That(faceDirections, Does.Contain(normal));
                Assert.That(normals[second], Is.EqualTo(normal));
                Assert.That(normals[third], Is.EqualTo(normal));
                Assert.That(Vector3.Dot(surfaceNormal, normal), Is.GreaterThan(0f));
                Assert.That(Vector3.Dot(vertices[first], normal), Is.EqualTo(_visual.CubeSize * HALF_SIZE).Within(TOLERANCE));
                directions.Add(normal);
            }

            Assert.That(directions, Is.EquivalentTo(faceDirections));
        }

        [Test]
        public void GoldenCube_UsesOneGoldShadePerFaceAndKeepsAllThreeShades()
        {
            Color[] colors = _mesh.colors;
            Vector3[] normals = _mesh.normals;
            Dictionary<Vector3, Color> faceColors = new Dictionary<Vector3, Color>();
            Assert.That(colors.Length, Is.EqualTo(_mesh.vertexCount));
            Assert.That(colors, Does.Contain(_visual.MainColor));
            Assert.That(colors, Does.Contain(_visual.ShadowColor));
            Assert.That(colors, Does.Contain(_visual.HighlightColor));

            for (int index = 0; index < colors.Length; index++)
            {
                Color color = colors[index];
                Vector3 face = normals[index];
                bool isInPalette = color == _visual.MainColor
                    || color == _visual.ShadowColor
                    || color == _visual.HighlightColor;

                Assert.That(isInPalette, Is.True);

                if (faceColors.TryGetValue(face, out Color existingColor))
                    Assert.That(color, Is.EqualTo(existingColor));
                else
                    faceColors.Add(face, color);
            }
        }
    }
}
