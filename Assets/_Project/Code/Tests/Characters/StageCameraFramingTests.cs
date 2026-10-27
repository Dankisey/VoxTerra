using _Project.Code.Client.Presentation.Characters.Stage;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    public sealed class StageCameraFramingTests
    {
        private const float TOLERANCE = 0.0001f;

        [Test]
        public void Zoom_KeepsCharacterAtTheSameHorizontalScreenPosition()
        {
            CharacterStageSettings settings = new TestContentFinder().LoadGameplayAssets().CharacterStage;
            StageCameraFraming framing = new StageCameraFraming(settings);
            float reference = framing.FocusAt(settings.StartDistance).x / settings.StartDistance;

            foreach (float distance in new[] { settings.MinDistance, settings.MaxDistance })
                Assert.That(framing.FocusAt(distance).x / distance, Is.EqualTo(reference).Within(TOLERANCE));
        }

        [Test]
        public void ClosestZoom_CentersTheFace()
        {
            CharacterStageSettings settings = new TestContentFinder().LoadGameplayAssets().CharacterStage;
            StageCameraFraming framing = new StageCameraFraming(settings);
            Vector3 focus = framing.FocusAt(settings.MinDistance);
            Assert.That(focus.y, Is.EqualTo(settings.FaceFocusHeight).Within(TOLERANCE));
            Assert.That(focus.y, Is.GreaterThan(settings.FocusHeight));
        }

        [Test]
        public void FarZoom_ReturnsToTheBodyFocus()
        {
            CharacterStageSettings settings = new TestContentFinder().LoadGameplayAssets().CharacterStage;
            StageCameraFraming framing = new StageCameraFraming(settings);
            Assert.That(framing.FocusAt(settings.StartDistance).y, Is.EqualTo(settings.FocusHeight).Within(TOLERANCE));
            Assert.That(framing.FocusAt(settings.MaxDistance).y, Is.EqualTo(settings.FocusHeight).Within(TOLERANCE));
        }
    }
}
