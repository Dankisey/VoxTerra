using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using NUnit.Framework;
using UnityEditor;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class HumanoidPoseLayerOrderTests
    {
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private readonly GenericPoseLayerOrder _genericPoseLayerOrder;
        private readonly HumanoidLayerOrderFactory _humanoidLayerOrderFactory;
        private readonly HumanoidLayerOrderValidator _humanoidLayerOrderValidator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public HumanoidPoseLayerOrderTests()
        {
            _genericPoseLayerOrder = _testComposition.Get<GenericPoseLayerOrder>();
            _humanoidLayerOrderFactory = _testComposition.Get<HumanoidLayerOrderFactory>();
            _humanoidLayerOrderValidator = _testComposition.Get<HumanoidLayerOrderValidator>();
        }

        [Test]
        public void Asset_ListsEveryPoseLayerOnce()
        {
            CharacterAnimationSettings settings = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);

            Assert.That(_humanoidLayerOrderValidator.IsCompleteLayerOrder(settings.LayerOrder), Is.True);
        }

        [Test]
        public void DefaultOrder_ListsEveryPoseLayerOnce()
        {
            Assert.That(_humanoidLayerOrderValidator.IsCompleteLayerOrder(_humanoidLayerOrderFactory.DefaultLayerOrder()), Is.True);
        }

        [Test]
        public void RepeatedLayer_MakesTheOrderIncomplete()
        {
            PoseLayerKind[] order = _humanoidLayerOrderFactory.DefaultLayerOrder();
            order[order.Length - 1] = order[0];

            Assert.That(_humanoidLayerOrderValidator.IsCompleteLayerOrder(order), Is.False);
        }

        [Test]
        public void MissingLayer_MakesTheOrderIncomplete()
        {
            PoseLayerKind[] order = { PoseLayerKind.Stepper, PoseLayerKind.BodyMotion };

            Assert.That(_humanoidLayerOrderValidator.IsCompleteLayerOrder(order), Is.False);
        }

        [Test]
        public void OwnerOrder_RequiresOnlyItsLayersRatherThanEveryKnownKind()
        {
            PoseLayerKind[] required = { PoseLayerKind.BodyMotion, PoseLayerKind.Stepper, PoseLayerKind.Tail };
            PoseLayerKind[] order = { PoseLayerKind.Tail, PoseLayerKind.BodyMotion, PoseLayerKind.Stepper };

            Assert.That(_genericPoseLayerOrder.IsComplete(order, required), Is.True);
        }

        [Test]
        public void ForeignLayer_CannotReplaceARequiredLayerOfTheSameCount()
        {
            PoseLayerKind[] required = { PoseLayerKind.BodyMotion, PoseLayerKind.Stepper, PoseLayerKind.Tail };
            PoseLayerKind[] order = { PoseLayerKind.BodyMotion, PoseLayerKind.Stepper, PoseLayerKind.Idle };

            Assert.That(_genericPoseLayerOrder.IsComplete(order, required), Is.False);
        }
    }
}
