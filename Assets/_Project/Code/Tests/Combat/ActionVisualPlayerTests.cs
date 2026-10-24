using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Infrastructure;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Client.Presentation.Combat.Scatter;
using _Project.Code.Client.Presentation.Combat.Zones;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.World;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ActionVisualPlayerTests
    {
        private const uint SEED = 1u;

        private GameObjectPool _pool;
        private ActionVisualPlayer _player;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();

        [SetUp]
        public void SetUp()
        {
            _pool = new GameObjectPool(new PreloadedAssetsLoader());
            _player = new ActionVisualPlayer(null, null, _pool, null,
                areaMeshDependency: _testComposition.Get<AreaMesh>(),
                blockPropertiesDependency: _testComposition.Get<BlockProperties>(),
                scatterLaunchDependency: _testComposition.Get<ScatterLaunch>(),
                seededFractionDependency: _testComposition.Get<SeededFraction>(),
                sparkMeshDependency: _testComposition.Get<SparkMesh>()
            );
        }

        [TearDown]
        public void TearDown()
        {
            _player.Clear();
            _pool.Dispose();
        }

        [Test]
        public void NullVisualIsSilentlySkippedWithoutReadingTheCharacter()
        {
            _player.Show(null, null, SEED);

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void UnknownVisualReportsItsTypeAndDoesNotPreventTheNextShow()
        {
            LogAssert.Expect(LogType.Error, "Unsupported action visual: UnknownActionVisualData");
            _player.Show(new UnknownActionVisualData(), null, SEED);
            _player.Show(new PrefabActionVisualData(), null, SEED);
            _player.Show(null, null, SEED);

            LogAssert.NoUnexpectedReceived();
        }

        [TestCaseSource(nameof(ConcreteVisualTypes))]
        public void EveryConcreteRuntimeVisualReachesItsHandlerWithoutAnUnsupportedTypeError(Type dataType)
        {
            ActionVisualData visual = (ActionVisualData)FormatterServices.GetUninitializedObject(dataType);
            _player.Show(visual, null, SEED);

            LogAssert.NoUnexpectedReceived();
        }

        private static IEnumerable<Type> ConcreteVisualTypes()
        {
            Type visualBase = typeof(ActionVisualData);

            foreach (Type dataType in visualBase.Assembly.GetTypes())
            {
                bool isConcreteVisual = dataType.IsAbstract == false && visualBase.IsAssignableFrom(dataType);

                if (isConcreteVisual)
                    yield return dataType;
            }
        }

        private sealed class UnknownActionVisualData : ActionVisualData
        {
        }
    }
}
