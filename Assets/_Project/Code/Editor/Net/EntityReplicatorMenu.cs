using System;
using System.Collections.Generic;
using _Project.Code.Shared.Net;
using FishNet.Object;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Net
{
    /// <summary>Вешает <see cref="EntityReplicator"/> на сетевые префабы бойцов и пересериализует их сетевые объекты.</summary>
    /// <remarks>
    /// Префабы правятся только отсюда, не руками. FishNet хранит в префабе список своих компонентов
    /// и их номера; правка из кода их не обновляет, и это вылезает только в билде (грабли
    /// <c>.claude/pitfalls/unity-editor.md</c>). Поэтому за добавлением сразу идёт та же работа, что
    /// у кнопки <c>Run Task</c> окна «Reserialize NetworkObjects» (<see cref="FishNetPrefabAuthoring"/>).
    /// Порядок компонентов на префабе от этого меняется, и это нормально: сервер и клиент собираются
    /// из одного кода и одних префабов. Повторный запуск безопасен.
    /// </remarks>
    public static class EntityReplicatorMenu
    {
        private const string PLAYER_PREFAB_PATH = "Assets/_Project/Prefabs/Player.prefab";
        private const string MOB_PREFAB_PATH = "Assets/_Project/Prefabs/Mob.prefab";

        private static readonly string[] _combatantPrefabPaths = { PLAYER_PREFAB_PATH, MOB_PREFAB_PATH };

        [MenuItem("CubePG/Network/Add Entity Replicator")]
        public static void AddToCombatantPrefabs()
        {
            List<string> report = new List<string>();

            foreach (string path in _combatantPrefabPaths)
            {
                bool isAdded = TryAddReplicator(path);
                Reserialize(path);
                report.Add(path + (isAdded ? ": replicator added" : ": replicator already there"));
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Entity replicator on combatant prefabs, network objects reserialized:\n" + string.Join("\n", report));
        }

        private static bool TryAddReplicator(string path)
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

        private static void Reserialize(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            NetworkObject networkObject = prefab == null ? null : prefab.GetComponent<NetworkObject>();

            if (networkObject == null)
                throw new InvalidOperationException("Нет сетевого префаба " + path + ".");

            FishNetPrefabAuthoring.Reserialize(networkObject);
        }
    }
}
