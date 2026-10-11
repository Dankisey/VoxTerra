using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using NUnit.Framework;
using UnityEditor;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class HumanoidPoseLayerOrderTests
    {
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";

        [Test]
        public void Asset_ListsEveryPoseLayerOnce()
        {
            CharacterAnimationSettings settings = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);

            Assert.That(CharacterAnimationSettings.IsCompleteLayerOrder(settings.LayerOrder), Is.True);
        }

        [Test]
        public void DefaultOrder_ListsEveryPoseLayerOnce()
        {
            Assert.That(CharacterAnimationSettings.IsCompleteLayerOrder(CharacterAnimationSettings.DefaultLayerOrder()), Is.True);
        }

        [Test]
        public void RepeatedLayer_MakesTheOrderIncomplete()
        {
            HumanoidPoseLayerKind[] order = CharacterAnimationSettings.DefaultLayerOrder();
            order[order.Length - 1] = order[0];

            Assert.That(CharacterAnimationSettings.IsCompleteLayerOrder(order), Is.False);
        }

        [Test]
        public void MissingLayer_MakesTheOrderIncomplete()
        {
            HumanoidPoseLayerKind[] order = { HumanoidPoseLayerKind.Stepper, HumanoidPoseLayerKind.BodyMotion };

            Assert.That(CharacterAnimationSettings.IsCompleteLayerOrder(order), Is.False);
        }
    }
}
