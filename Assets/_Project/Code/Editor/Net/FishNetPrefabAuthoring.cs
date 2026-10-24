using System;
using System.Reflection;
using FishNet.Managing.Object;
using FishNet.Object;
using UnityEditor;

namespace _Project.Code.Editor.Net
{
    public sealed class FishNetPrefabAuthoring
    {
        private const string REMOVE_DUPLICATES_METHOD = "RemoveDuplicateNetworkObjects";
        private const string RESERIALIZE_METHOD = "ReserializeEditorSetValues";
        private const string SET_HASHES_METHOD = "SetAssetPathHashes";
        private const bool SET_WAS_ACTIVE_DURING_EDIT = true;
        private const bool SET_SCENE_ID = false;
        private const bool CHECK_FOR_DUPLICATES = true;
        private const bool NOT_INITIALIZED_HERE = false;
        private const int NOT_FOUND = -1;
        private const BindingFlags INTERNAL_INSTANCE = BindingFlags.Instance | BindingFlags.NonPublic;

        public void RequireSupportedFishNet()
        {
            RequireNetworkMethod(REMOVE_DUPLICATES_METHOD);
            RequireNetworkMethod(RESERIALIZE_METHOD);
            RequirePrefabCollectionMethod(SET_HASHES_METHOD);
        }

        public void Reserialize(NetworkObject prefab)
        {
            Invoke(prefab, REMOVE_DUPLICATES_METHOD);
            Invoke(prefab, RESERIALIZE_METHOD, SET_WAS_ACTIVE_DURING_EDIT, SET_SCENE_ID);
            EditorUtility.SetDirty(prefab);
            EditorUtility.SetDirty(prefab.gameObject);
        }

        public void AddToNetworkPrefabs(DefaultPrefabObjects collection, NetworkObject prefab)
        {
            collection.AddObject(prefab, CHECK_FOR_DUPLICATES, NOT_INITIALIZED_HERE);

            int index = IndexOf(collection, prefab);

            if (index == NOT_FOUND)
                throw new InvalidOperationException("FishNet did not add " + prefab.name + " to the network prefabs: has FishNet changed?");

            RequirePrefabCollectionMethod(SET_HASHES_METHOD).Invoke(collection, new object[] { index });

            EditorUtility.SetDirty(collection);
        }

        private int IndexOf(DefaultPrefabObjects collection, NetworkObject prefab)
        {
            for (int index = 0; index < collection.Prefabs.Count; index++)
            {
                if (collection.Prefabs[index] == prefab)
                    return index;
            }

            return NOT_FOUND;
        }

        private void Invoke(NetworkObject networkObject, string methodName, params object[] arguments)
        {
            RequireNetworkMethod(methodName).Invoke(networkObject, arguments);
        }

        private MethodInfo RequireNetworkMethod(string methodName)
        {
            return RequireMethod(typeof(NetworkObject), methodName);
        }

        private MethodInfo RequirePrefabCollectionMethod(string methodName)
        {
            return RequireMethod(typeof(DefaultPrefabObjects), methodName);
        }

        private MethodInfo RequireMethod(Type owner, string methodName)
        {
            MethodInfo method = owner.GetMethod(methodName, INTERNAL_INSTANCE);

            if (method == null)
                throw new InvalidOperationException(owner.Name + " has no method " + methodName + ": has FishNet changed?");

            return method;
        }
    }
}
