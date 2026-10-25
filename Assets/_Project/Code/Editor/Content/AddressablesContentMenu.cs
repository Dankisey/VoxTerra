using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.EntryPoint.Content;
using _Project.Code.EntryPoint.Session;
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
        public const string MENU_PATH = "Assets/_Project/Scenes/Menu.unity";
        public const string NETWORK_MANAGER_PATH = "Assets/_Project/Prefabs/NetworkManager.prefab";
        private const string CONTENT_GROUP = "VoxTerra Content";
        private const string PROJECT_FOLDER = "Assets/_Project/";
        private const string SETTINGS_FOLDER = "Assets/_Project/Settings";
        private const string PLAYER_PREFAB = "Assets/_Project/Prefabs/Player.prefab";
        private const string PROJECT_PREFAB = "Assets/_Project/Resources/ProjectContext.prefab";
        private const string AUTO_RUN_FIELD = "_autoRun";
        private const string START_ON_HEADLESS_FIELD = "_startOnHeadless";
        private const string DETERMINISTIC_DESTRUCTION_ORDER_FIELD = "_settings._ensureDeterministicDestructionOrderOnApplicationQuit";

        private readonly string[,] _roots =
        {
            { GameplayAssets.WORLD_SETTINGS_FIELD, "Settings/World/WorldSettings.asset" },
            { GameplayAssets.TERRAIN_SETTINGS_FIELD, "Settings/World/TerrainSettings.asset" },
            { GameplayAssets.MOVEMENT_SETTINGS_FIELD, "Settings/Movement/MovementSettings.asset" },
            { GameplayAssets.PLAYER_SETTINGS_FIELD, "Settings/Players/PlayerSettings.asset" },
            { GameplayAssets.SPAWN_SETTINGS_FIELD, "Settings/Players/SpawnSettings.asset" },
            { GameplayAssets.COMBAT_CATALOG_FIELD, "Settings/Combat/CombatCatalog.asset" },
            { GameplayAssets.CHARACTER_CATALOG_FIELD, "Settings/Characters/CharacterPartCatalog.asset" },
            { GameplayAssets.WEAPON_VISUAL_CATALOG_FIELD, "Settings/Combat/WeaponModels/WeaponVisualCatalog.asset" },
            { GameplayAssets.ACTION_PRESENTATION_CATALOG_FIELD, "Settings/Combat/ActionPresentationCatalog.asset" },
            { GameplayAssets.COMBAT_VISUAL_CATALOG_FIELD, "Settings/Combat/CombatVisualCatalog.asset" },
            { GameplayAssets.CHARACTER_MATERIAL_FIELD, "Art/Materials/Character.mat" },
            { GameplayAssets.AREA_MATERIAL_FIELD, "Art/Materials/Area.mat" },
            { GameplayAssets.OUTLINE_MATERIAL_FIELD, "Art/Materials/Outline.mat" },
            { GameplayAssets.CHARACTER_ANIMATION_FIELD, "Settings/Characters/CharacterAnimationSettings.asset" },
            { GameplayAssets.CAMERA_SETTINGS_FIELD, "Settings/Camera/CameraSettings.asset" },
            { GameplayAssets.MOB_SETTINGS_FIELD, "Settings/Mobs/MobSettings.asset" },
            { GameplayAssets.MOB_VISUAL_CATALOG_FIELD, "Settings/Mobs/MobVisualCatalog.asset" },
            { GameplayAssets.PATH_SEARCH_SETTINGS_FIELD, "Settings/Mobs/PathSearchSettings.asset" },
            { GameplayAssets.CHARACTER_RIG_FIELD, "Settings/Characters/Rigs/CharacterRig.asset" },
            { GameplayAssets.CHARACTER_STAGE_FIELD, "Settings/Characters/CharacterStageSettings.asset" },
            { GameplayAssets.PANEL_SETTINGS_FIELD, "Settings/UI/PanelSettings.asset" },
            { GameplayAssets.GAMEPLAY_MENUS_LAYOUT_FIELD, "UI/GameplayMenus/GameplayMenus.uxml" }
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
            AddEntry(settings, group, MENU_PATH, MenuSceneLoader.ADDRESS, "scenes");
            AddEntry(settings, group, NETWORK_MANAGER_PATH, NetworkManagerLoader.ADDRESS, "prefabs");

            for (int index = 0; index < _roots.GetLength(0); index++)
            {
                string path = PROJECT_FOLDER + _roots[index, 1];

                if (path.EndsWith(".mat", StringComparison.Ordinal))
                    AddEntry(settings, group, path, path, "materials");
            }

            ClearPlayerRigReference();
            SetProjectDisposalOrder();
            CreateBootstrap();
            PrepareGameplayScene();
            DisableEarlyServerStart();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BOOT_PATH, true) };
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BOOT_PATH);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ContentSetup] Configs: {configCount}; scenes: {GameplayAssets.SCENE_ADDRESS}, {MenuSceneLoader.ADDRESS}; network: {NetworkManagerLoader.ADDRESS}; bootstrap: {BOOT_PATH}.");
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
                string path = PROJECT_FOLDER + _roots[index, 1];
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
                SceneContext context = root.GetComponentInChildren<SceneContext>(true);

                if (context == null)
                    continue;

                SerializedObject serialized = new SerializedObject(context);
                serialized.FindProperty(AUTO_RUN_FIELD).boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (wasLoaded == false)
                EditorSceneManager.CloseScene(scene, true);
        }

        private void DisableEarlyServerStart()
        {
            GameObject prefab = PrefabUtility.LoadPrefabContents(NETWORK_MANAGER_PATH);

            try
            {
                ServerManager server = prefab.GetComponentInChildren<ServerManager>(true);
                SerializedObject serialized = new SerializedObject(server);
                serialized.FindProperty(START_ON_HEADLESS_FIELD).boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(prefab, NETWORK_MANAGER_PATH);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        private void ClearPlayerRigReference()
        {
            GameObject prefab = PrefabUtility.LoadPrefabContents(PLAYER_PREFAB);

            try
            {
                CreatureRigView rig = prefab.GetComponentInChildren<CreatureRigView>(true);
                SerializedObject serialized = new SerializedObject(rig);
                serialized.FindProperty(CreatureRigView.RIG_FIELD).objectReferenceValue = null;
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
            serialized.FindProperty(DETERMINISTIC_DESTRUCTION_ORDER_FIELD).boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(context);
            PrefabUtility.SavePrefabAsset(prefab);
        }
    }
}
