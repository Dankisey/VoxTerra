using NUnit.Framework;
using UnityEngine.SceneManagement;

namespace _Project.Code.Tests.Infrastructure
{
    public sealed class OpenScenesSnapshot
    {
        private readonly Scene[] _scenes;
        private readonly bool[] _wasDirty;
        private readonly int[] _rootCounts;

        public OpenScenesSnapshot()
        {
            _scenes = new Scene[SceneManager.sceneCount];
            _wasDirty = new bool[_scenes.Length];
            _rootCounts = new int[_scenes.Length];

            for (int index = 0; index < _scenes.Length; index++)
            {
                Scene scene = SceneManager.GetSceneAt(index);
                _scenes[index] = scene;
                _wasDirty[index] = scene.isDirty;
                _rootCounts[index] = scene.rootCount;
            }
        }

        public void AssertUnchanged()
        {
            for (int index = 0; index < _scenes.Length; index++)
            {
                Scene scene = _scenes[index];

                Assert.AreEqual(_wasDirty[index], scene.isDirty, scene.name);
                Assert.AreEqual(_rootCounts[index], scene.rootCount, scene.name);
            }
        }
    }
}
