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
            PoseLayerKind[] order = CharacterAnimationSettings.DefaultLayerOrder();
            order[order.Length - 1] = order[0];

            Assert.That(CharacterAnimationSettings.IsCompleteLayerOrder(order), Is.False);
        }

        [Test]
        public void MissingLayer_MakesTheOrderIncomplete()
        {
            PoseLayerKind[] order = { PoseLayerKind.Stepper, PoseLayerKind.BodyMotion };

            Assert.That(CharacterAnimationSettings.IsCompleteLayerOrder(order), Is.False);
        }

        [Test]
        public void OwnerOrder_RequiresOnlyItsLayersRatherThanEveryKnownKind()
        {
            PoseLayerKind[] required = { PoseLayerKind.BodyMotion, PoseLayerKind.Stepper, PoseLayerKind.Tail };
            PoseLayerKind[] order = { PoseLayerKind.Tail, PoseLayerKind.BodyMotion, PoseLayerKind.Stepper };

            Assert.That(GenericPoseLayerOrder.IsComplete(order, required), Is.True);
        }

        [Test]
        public void ForeignLayer_CannotReplaceARequiredLayerOfTheSameCount()
        {
            PoseLayerKind[] required = { PoseLayerKind.BodyMotion, PoseLayerKind.Stepper, PoseLayerKind.Tail };
            PoseLayerKind[] order = { PoseLayerKind.BodyMotion, PoseLayerKind.Stepper, PoseLayerKind.Idle };

            Assert.That(GenericPoseLayerOrder.IsComplete(order, required), Is.False);
        }
    }
}
