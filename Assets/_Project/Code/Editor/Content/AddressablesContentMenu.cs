using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.EntryPoint.Content;
using FishNet.Managing.Server;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

namespace _Project.Code.Editor.Content
{
    public sealed class AddressablesContentMenu
    {
        public const string ROOT_PATH = "Assets/_Project/Settings/Content/GameplayAssets.asset";
        public const string BOOT_PATH = "Assets/_Project/Scenes/Bootstrap.unity";
        public const string GAMEPLAY_PATH = "Assets/_Project/Scenes/Gameplay.unity";
        private const string CONTENT_GROUP = "VoxTerra Content";
        private const string SETTINGS_FOLDER = "Assets/_Project/Settings";
        private const string PLAYER_PREFAB = "Assets/_Project/Prefabs/Player.prefab";
        private const string PROJECT_PREFAB = "Assets/_Project/Resources/ProjectContext.prefab";

        private readonly string[,] _roots =
        {
            { "_worldSettings", "Settings/World/WorldSettings.asset" },
            { "_terrainSettings", "Settings/World/TerrainSettings.asset" },
            { "_movementSettings", "Settings/Movement/MovementSettings.asset" },
            { "_playerSettings", "Settings/Players/PlayerSettings.asset" },
            { "_spawnSettings", "Settings/Players/SpawnSettings.asset" },
            { "_combatCatalog", "Settings/Combat/CombatCatalog.asset" },
            { "_characterCatalog", "Settings/Characters/CharacterPartCatalog.asset" },
            { "_weaponVisualCatalog", "Settings/Combat/WeaponModels/WeaponVisualCatalog.asset" },
            { "_actionPresentationCatalog", "Settings/Combat/ActionPresentationCatalog.asset" },
            { "_combatVisualCatalog", "Settings/Combat/CombatVisualCatalog.asset" },
            { "_characterMaterial", "Art/Materials/Character.mat" },
            { "_areaMaterial", "Art/Materials/Area.mat" },
            { "_outlineMaterial", "Art/Materials/Outline.mat" },
            { "_characterAnimation", "Settings/Characters/CharacterAnimationSettings.asset" },
            { "_cameraSettings", "Settings/Camera/CameraSettings.asset" },
            { "_mobSettings", "Settings/Mobs/MobSettings.asset" },
            { "_mobVisualCatalog", "Settings/Mobs/MobVisualCatalog.asset" },
            { "_pathSearchSettings", "Settings/Mobs/PathSearchSettings.asset" },
            { "_characterRig", "Settings/Characters/Rigs/CharacterRig.asset" }
        };
        private readonly ContentAuthoringGuard _contentAuthoringGuard = new ContentAuthoringGuard();
        [MenuItem("VoxTerra/Content/Configure Addressables")]
        public static void Configure()
        {
            new AddressablesContentMenu().RunConfigure();
        }

        [MenuItem("VoxTerra/Content/Build Addressables")]
        public static void BuildContent()
        {
            new AddressablesContentMenu().RunBuildContent();
        }

        public void RunConfigure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before configuring content.");

            CreateRoot();
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;

            if (settings == null)
                throw new InvalidOperationException("Addressables settings are missing.");

            AddressableAssetGroup group = settings.FindGroup(CONTENT_GROUP);

            if (group == null)
                group = settings.CreateGroup(CONTENT_GROUP, false, false, true, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));

            // Pack referenced configs together to avoid duplicate assets across bundles.
            group.GetSchema<BundledAssetGroupSchema>().BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
            group.GetSchema<ContentUpdateGroupSchema>().StaticContent = false;
            settings.DisableCatalogUpdateOnStartup = true;
            settings.RemoteCatalogBuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
            settings.RemoteCatalogLoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);
            settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
            int configCount = RegisterConfigs(settings, group);

            AddEntry(settings, group, GAMEPLAY_PATH, GameplayAssets.SCENE_ADDRESS, "scenes");

            for (int index = 0; index < _roots.GetLength(0); index++)
            {
                string path = "Assets/_Project/" + _roots[index, 1];

                if (path.EndsWith(".mat", StringComparison.Ordinal))
                    AddEntry(settings, group, path, path, "materials");
            }

            ClearPlayerRigReference();
            SetProjectDisposalOrder();
            CreateBootstrap();
            PrepareGameplayScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BOOT_PATH, true) };
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BOOT_PATH);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ContentSetup] Configs: {configCount}; scene: {GameplayAssets.SCENE_ADDRESS}; bootstrap: {BOOT_PATH}.");
        }

        public void RequireConfiguredContent()
        {
            _contentAuthoringGuard.RequireEditMode();
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            AddressableAssetGroup group = settings != null ? settings.FindGroup(CONTENT_GROUP) : null;
            AddressableAssetEntry root = settings != null ? settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(ROOT_PATH)) : null;
            bool isConfigured = group != null && root != null && root.parentGroup == group
                && root.address == GameplayAssets.ADDRESS && root.labels.Contains(GameplayAssets.CONFIG_LABEL);

            if (isConfigured == false)
                throw new InvalidOperationException("Run VoxTerra > Content > Configure Addressables before linking content.");
        }

        public void RegisterConfigs()
        {
            RequireConfiguredContent();
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            AddressableAssetGroup group = settings.FindGroup(CONTENT_GROUP);
            RegisterConfigs(settings, group);
            AssetDatabase.SaveAssetIfDirty(group);
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        public void RunBuildContent()
        {
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);

            if (string.IsNullOrEmpty(result.Error) == false)
                throw new InvalidOperationException(result.Error);

            Debug.Log($"[ContentBuild] succeeded: {result.OutputPath}.");
        }

        public void ConfigureRemoteDelivery(string baseUrl)
        {
            bool isUrl = Uri.TryCreate(baseUrl, UriKind.Absolute, out Uri uri);
            bool isHttp = isUrl && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

            if (isHttp == false)
                throw new ArgumentException("An absolute HTTP(S) CDN URL is required.", nameof(baseUrl));

            RunConfigure();
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            string remotePath = baseUrl.TrimEnd('/') + "/[BuildTarget]";
            settings.profileSettings.SetValue(settings.activeProfileId, "Remote.LoadPath", remotePath);
            settings.BuildRemoteCatalog = true;
            settings.RemoteCatalogBuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
            settings.RemoteCatalogLoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);
            BundledAssetGroupSchema schema = settings.FindGroup(CONTENT_GROUP).GetSchema<BundledAssetGroupSchema>();
            schema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
            schema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);
            EditorUtility.SetDirty(schema);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }

        private int RegisterConfigs(AddressableAssetSettings settings, AddressableAssetGroup group)
        {
            settings.AddLabel(GameplayAssets.CONFIG_LABEL);
            string[] configs = AssetDatabase.FindAssets("t:ScriptableObject", new[] { SETTINGS_FOLDER });

            foreach (string guid in configs)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string address = path == ROOT_PATH ? GameplayAssets.ADDRESS : path;
                AddEntry(settings, group, path, address, GameplayAssets.CONFIG_LABEL);
            }

            return configs.Length;
        }

        private void CreateRoot()
        {
            if (AssetDatabase.IsValidFolder(SETTINGS_FOLDER + "/Content") == false)
                AssetDatabase.CreateFolder(SETTINGS_FOLDER, "Content");

            GameplayAssets assets = AssetDatabase.LoadAssetAtPath<GameplayAssets>(ROOT_PATH);

            if (assets == null)
            {
                assets = ScriptableObject.CreateInstance<GameplayAssets>();
                AssetDatabase.CreateAsset(assets, ROOT_PATH);
            }

            SerializedObject serialized = new SerializedObject(assets);

            for (int index = 0; index < _roots.GetLength(0); index++)
            {
                string path = "Assets/_Project/" + _roots[index, 1];
                UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);

                if (asset == null)
                    throw new InvalidOperationException($"Required content is missing: {path}");

                SerializedProperty field = serialized.FindProperty(_roots[index, 0]);

                if (field.objectReferenceValue == null)
                    field.objectReferenceValue = asset;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private void AddEntry(AddressableAssetSettings settings, AddressableAssetGroup group, string path, string address, string label)
        {
            AddressableAssetEntry entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), group);
            entry.address = address;
            entry.SetLabel(label, true, true);
        }

        private void CreateBootstrap()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BOOT_PATH) != null)
                return;

            Scene previous = SceneManager.GetActiveScene();
            Scene bootstrap = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            GameObject context = new GameObject("SceneContext");
            SceneManager.MoveGameObjectToScene(context, bootstrap);
            context.AddComponent<SceneContext>();
            EditorSceneManager.SaveScene(bootstrap, BOOT_PATH);
            EditorSceneManager.CloseScene(bootstrap, true);

            if (previous.IsValid())
                SceneManager.SetActiveScene(previous);
        }

        private void PrepareGameplayScene()
        {
            Scene scene = SceneManager.GetSceneByPath(GAMEPLAY_PATH);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;

            if (wasLoaded == false)
                scene = EditorSceneManager.OpenScene(GAMEPLAY_PATH, OpenSceneMode.Additive);

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                DisableEarlyServerStart(root);
                SceneContext context = root.GetComponentInChildren<SceneContext>(true);

                if (context == null)
                    continue;

                SerializedObject serialized = new SerializedObject(context);
                serialized.FindProperty("_autoRun").boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (wasLoaded == false)
                EditorSceneManager.CloseScene(scene, true);
        }

        private void DisableEarlyServerStart(GameObject root)
        {
            ServerManager server = root.GetComponentInChildren<ServerManager>(true);

            if (server == null)
                return;

            SerializedObject serialized = new SerializedObject(server);
            serialized.FindProperty("_startOnHeadless").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private void ClearPlayerRigReference()
        {
            GameObject prefab = PrefabUtility.LoadPrefabContents(PLAYER_PREFAB);

            try
            {
                CreatureRigView rig = prefab.GetComponentInChildren<CreatureRigView>(true);
                SerializedObject serialized = new SerializedObject(rig);
                serialized.FindProperty("_rig").objectReferenceValue = null;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(prefab, PLAYER_PREFAB);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        private void SetProjectDisposalOrder()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PROJECT_PREFAB);
            ProjectContext context = prefab.GetComponent<ProjectContext>();
            SerializedObject serialized = new SerializedObject(context);
            serialized.FindProperty("_settings._ensureDeterministicDestructionOrderOnApplicationQuit").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(context);
            PrefabUtility.SavePrefabAsset(prefab);
        }
    }
}
