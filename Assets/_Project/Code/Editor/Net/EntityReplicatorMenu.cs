using System;
using System.Collections.Generic;
using _Project.Code.Shared.Net.Replication;
using FishNet.Object;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Net
{
    public sealed class EntityReplicatorMenu
    {
        private const string PLAYER_PREFAB_PATH = "Assets/_Project/Prefabs/Player.prefab";
        private const string MOB_PREFAB_PATH = "Assets/_Project/Prefabs/Mob.prefab";

        private readonly string[] _combatantPrefabPaths = { PLAYER_PREFAB_PATH, MOB_PREFAB_PATH };
        private readonly FishNetPrefabAuthoring _fishNetPrefabAuthoring = new FishNetPrefabAuthoring();

        [MenuItem("VoxTerra/Network/Add Entity Replicator")]
        public static void AddToCombatantPrefabs()
        {
            new EntityReplicatorMenu().RunAddToCombatantPrefabs();
        }

        public void RunAddToCombatantPrefabs()
        {
            List<string> report = new List<string>();
            _fishNetPrefabAuthoring.RequireSupportedFishNet();

            foreach (string path in _combatantPrefabPaths)
            {
                bool isAdded = TryAddReplicator(path);
                Reserialize(path);
                report.Add(path + (isAdded ? ": replicator added" : ": replicator already there"));
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Entity replicator on combatant prefabs, network objects reserialized:\n" + string.Join("\n", report));
        }

        private bool TryAddReplicator(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);

            try
            {
                if (root.GetComponent<EntityReplicator>() != null)
                    return false;

                root.AddComponent<EntityReplicator>();
                PrefabUtility.SaveAsPrefabAsset(root, path);

                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private void Reserialize(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            NetworkObject networkObject = prefab == null ? null : prefab.GetComponent<NetworkObject>();

            if (networkObject == null)
                throw new InvalidOperationException("Missing network prefab " + path + ".");

            _fishNetPrefabAuthoring.Reserialize(networkObject);
        }
    }
}
