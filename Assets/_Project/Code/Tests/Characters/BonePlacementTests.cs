using _Project.Code.Client.Presentation.Characters;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    /// <summary>
    /// Перевод смещения и поворота из осей персонажа в оси кости.
    /// </summary>
    /// <remarks>
    /// Проверяется ровно то, ради чего перевод существует: результат в мировых осях не должен
    /// зависеть от того, как повёрнута кость в позе покоя. Каталог набирают в осях персонажа,
    /// и «сдвинуть на 10 см вправо» обязано означать вправо и у кисти, и у бедра.
    /// </remarks>
    [TestFixture]
    public sealed class BonePlacementTests
    {
        private const float TOLERANCE = 0.0001f;

        private GameObject _bone;
        private GameObject _target;

        [SetUp]
        public void SetUp()
        {
            _bone = new GameObject("Bone");
            _target = new GameObject("Target");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_target);
            Object.DestroyImmediate(_bone);
        }

        [Test]
        public void Apply_KeepsWorldOffsetWhenBoneRestMatchesBone()
        {
            Quaternion rest = Quaternion.Euler(0f, 0f, 90f);
            Vector3 offset = new Vector3(0.1f, 0.2f, 0.3f);

            _bone.transform.rotation = rest;

            BonePlacement.Apply(_target.transform, _bone.transform, rest, offset, Vector3.zero);

            Assert.That(Vector3.Distance(_target.transform.position, offset), Is.LessThan(TOLERANCE));
            Assert.That(Quaternion.Angle(_target.transform.rotation, Quaternion.identity), Is.LessThan(TOLERANCE));
        }

        /// <remarks>
        /// Поза покоя у кисти и у бедра разная, а числа каталога одни и те же: перевод обязан
        /// давать одинаковый результат в мире.
        /// </remarks>
        [Test]
        public void Apply_GivesSameWorldResultForDifferentRestRotations()
        {
            Vector3 offset = new Vector3(0f, 0.05f, 0.15f);
            Vector3 rotation = new Vector3(20f, 0f, 0f);

            Quaternion firstRest = Quaternion.Euler(90f, 0f, 0f);
            Quaternion secondRest = Quaternion.Euler(0f, 45f, 30f);

            _bone.transform.rotation = firstRest;
            BonePlacement.Apply(_target.transform, _bone.transform, firstRest, offset, rotation);

            Vector3 firstPosition = _target.transform.position;
            Quaternion firstRotation = _target.transform.rotation;

            _bone.transform.rotation = secondRest;
            BonePlacement.Apply(_target.transform, _bone.transform, secondRest, offset, rotation);

            Assert.That(Vector3.Distance(_target.transform.position, firstPosition), Is.LessThan(TOLERANCE));
            Assert.That(Quaternion.Angle(_target.transform.rotation, firstRotation), Is.LessThan(TOLERANCE));
        }

        /// <remarks>
        /// Кость в игре двигается, и вместе с ней обязано ехать навешенное: перевод считается
        /// от позы покоя, а не от текущего поворота.
        /// </remarks>
        [Test]
        public void Apply_FollowsBoneAwayFromRest()
        {
            Quaternion rest = Quaternion.identity;
            Vector3 offset = new Vector3(0f, 0f, 0.25f);

            BonePlacement.Apply(_target.transform, _bone.transform, rest, offset, Vector3.zero);

            _bone.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            Assert.That(Vector3.Distance(_target.transform.position, new Vector3(0.25f, 0f, 0f)), Is.LessThan(TOLERANCE));
        }
    }
}
