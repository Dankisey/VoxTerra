using System;
using System.Reflection;
using FishNet.Managing.Object;
using FishNet.Object;
using UnityEditor;

namespace _Project.Code.Editor.Net
{
    /// <summary>Работа FishNet над сетевым префабом, правленым из кода: ресериализация и запись в коллекцию префабов.</summary>
    /// <remarks>
    /// FishNet хранит в префабе список своих компонентов и их номера; правка из кода их не обновляет,
    /// и это вылезает только в билде (грабли <c>.claude/pitfalls/unity-editor.md</c>). Здесь то же,
    /// что делает кнопка <c>Run Task</c> окна «Reserialize NetworkObjects». Методы FishNet внутренние,
    /// поэтому отражение — единственное место в проекте, где оно для FishNet нужно. Метод не найден —
    /// исключение: значит, FishNet обновился, и вызов надо сверить.
    /// </remarks>
    public static class FishNetPrefabAuthoring
    {
        private const string REMOVE_DUPLICATES_METHOD = "RemoveDuplicateNetworkObjects";
        private const string RESERIALIZE_METHOD = "ReserializeEditorSetValues";
        private const bool SET_WAS_ACTIVE_DURING_EDIT = true;
        private const bool SET_SCENE_ID = false;
        private const bool CHECK_FOR_DUPLICATES = true;
        private const bool NOT_INITIALIZED_HERE = false;
        private const int NOT_FOUND = -1;
        private const BindingFlags INTERNAL_INSTANCE = BindingFlags.Instance | BindingFlags.NonPublic;

        /// <summary>Проверка до записи: генератор не начнёт менять ассеты, если вызовы FishNet не найдутся.</summary>
        public static void RequireSupportedFishNet()
        {
            RequireNetworkMethod(REMOVE_DUPLICATES_METHOD);
            RequireNetworkMethod(RESERIALIZE_METHOD);
        }

        public static void Reserialize(NetworkObject prefab)
        {
            Invoke(prefab, REMOVE_DUPLICATES_METHOD);
            Invoke(prefab, RESERIALIZE_METHOD, SET_WAS_ACTIVE_DURING_EDIT, SET_SCENE_ID);
            EditorUtility.SetDirty(prefab);
            EditorUtility.SetDirty(prefab.gameObject);
        }

        /// <remarks>
        /// Сетевые префабы берутся из коллекции FishNet, а не через Addressables. Генератор FishNet
        /// обычно добавляет новый префаб сам; здесь это делается явно, без дубля.
        /// </remarks>
        public static void AddToNetworkPrefabs(DefaultPrefabObjects collection, NetworkObject prefab)
        {
            collection.AddObject(prefab, CHECK_FOR_DUPLICATES, NOT_INITIALIZED_HERE);

            int index = IndexOf(collection, prefab);
            MethodInfo setHashes = typeof(DefaultPrefabObjects).GetMethod("SetAssetPathHashes", INTERNAL_INSTANCE);

            if (setHashes != null && index != NOT_FOUND)
                setHashes.Invoke(collection, new object[] { index });

            EditorUtility.SetDirty(collection);
        }

        private static int IndexOf(DefaultPrefabObjects collection, NetworkObject prefab)
        {
            for (int index = 0; index < collection.Prefabs.Count; index++)
            {
                if (collection.Prefabs[index] == prefab)
                    return index;
            }

            return NOT_FOUND;
        }

        private static void Invoke(NetworkObject networkObject, string methodName, params object[] arguments)
        {
            RequireNetworkMethod(methodName).Invoke(networkObject, arguments);
        }

        private static MethodInfo RequireNetworkMethod(string methodName)
        {
            MethodInfo method = typeof(NetworkObject).GetMethod(methodName, INTERNAL_INSTANCE);

            if (method == null)
                throw new InvalidOperationException("У NetworkObject нет метода " + methodName + ": FishNet обновился?");

            return method;
        }
    }
}
