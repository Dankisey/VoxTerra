using System;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace _Project.Code.Tests.Infrastructure
{
    public sealed class PreviewObjectCreator
    {
        private const string SET_TARGET_METHOD = "SetTargetSceneForNewGameObjects";
        private const string GET_TARGET_METHOD = "GetTargetSceneForNewGameObjects";
        private const string CLEAR_TARGET_METHOD = "ClearTargetSceneForNewGameObjects";
        private const BindingFlags SCENE_MANAGER_METHODS = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly MethodInfo _setTarget;
        private readonly MethodInfo _getTarget;
        private readonly MethodInfo _clearTarget;

        public PreviewObjectCreator()
        {
            _setTarget = RequireMethod(typeof(EditorSceneManager).GetMethod(SET_TARGET_METHOD, SCENE_MANAGER_METHODS, null, new[] { typeof(Scene) }, null), SET_TARGET_METHOD);
            _getTarget = RequireMethod(typeof(EditorSceneManager).GetMethod(GET_TARGET_METHOD, SCENE_MANAGER_METHODS), GET_TARGET_METHOD);
            _clearTarget = RequireMethod(typeof(EditorSceneManager).GetMethod(CLEAR_TARGET_METHOD, SCENE_MANAGER_METHODS), CLEAR_TARGET_METHOD);
        }

        public T CreateIn<T>(Scene scene, Func<T> create)
        {
            Scene previous = (Scene)_getTarget.Invoke(null, null);

            try
            {
                _setTarget.Invoke(null, new object[] { scene });

                return create();
            }
            finally
            {
                RestoreTarget(previous);
            }
        }

        public void RunIn(Scene scene, Action create)
        {
            CreateIn(scene, () =>
            {
                create();

                return true;
            });
        }

        private void RestoreTarget(Scene previous)
        {
            bool hasOtherTarget = previous != SceneManager.GetActiveScene() && previous.IsValid() && previous.isLoaded;

            if (hasOtherTarget)
                _setTarget.Invoke(null, new object[] { previous });
            else
                _clearTarget.Invoke(null, null);
        }

        private MethodInfo RequireMethod(MethodInfo method, string methodName)
        {
            if (method == null)
                throw new InvalidOperationException("EditorSceneManager has no method " + methodName + ": has Unity changed?");

            return method;
        }
    }
}
