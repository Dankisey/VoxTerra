using System;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Content;
using _Project.Code.Editor.Net;
using _Project.Code.EntryPoint.Content;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.Net.Bridges;
using FishNet.Component.Transforming;
using FishNet.Managing.Object;
using FishNet.Object;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Mobs
{
    public sealed class MobContentMenu
    {
        private const string MOBS_FOLDER = "Mobs";
        private const string SETTINGS_ROOT = "Assets/_Project/Settings";
        private const string MOBS_SETTINGS_FOLDER = SETTINGS_ROOT + "/" + MOBS_FOLDER;
        private const string SPECIES_FOLDER = SETTINGS_ROOT + "/" + MOBS_FOLDER + "/Species";
        private const string WOLF_PATH = SPECIES_FOLDER + "/Wolf.asset";
        private const string BAT_PATH = SPECIES_FOLDER + "/Bat.asset";
        private const string PATHS_FOLDER = SETTINGS_ROOT + "/" + MOBS_FOLDER + "/Paths";
        private const string WALKER_PATHS_PATH = PATHS_FOLDER + "/WalkerPaths.asset";
        private const string FLYER_PATHS_PATH = PATHS_FOLDER + "/FlyerPaths.asset";
        private const string BEHAVIOURS_FOLDER = SETTINGS_ROOT + "/" + MOBS_FOLDER + "/Behaviours";
        private const string WOLF_BEHAVIOUR_PATH = BEHAVIOURS_FOLDER + "/WolfBehaviour.asset";
        private const string PATH_SEARCH_SETTINGS_FILE = "PathSearchSettings.asset";
        private const string WOLF_BITE_PATH = SETTINGS_ROOT + "/Combat/Actions/WolfBite.asset";
        private const string COMBAT_CATALOG_PATH = SETTINGS_ROOT + "/Combat/CombatCatalog.asset";
        private const string WEREWOLF_BODY_PATH = SETTINGS_ROOT + "/Creatures/Werewolf/Werewolf.asset";
        private const string BAT_BODY_PATH = SETTINGS_ROOT + "/Creatures/Winged/Winged.asset";
        private const string MOB_SETTINGS_FILE = "MobSettings.asset";
        private const string MOB_VISUAL_CATALOG_FILE = "MobVisualCatalog.asset";
        private const string PREFAB_PATH = "Assets/_Project/Prefabs/Mob.prefab";
        private const string NETWORK_PREFABS_PATH = "Assets/DefaultPrefabObjects.asset";
        private const string ENABLE_PREDICTION_FIELD = "_enablePrediction";
        private const string CLIENT_AUTHORITATIVE_FIELD = "_clientAuthoritative";
        private const string WOLF_NAME = "Wolf";
        private const string BAT_NAME = "Bat";
        private const ushort WOLF_SPECIES_ID = 1;
        private const ushort BAT_SPECIES_ID = 2;
        private const float BAT_RADIUS = 0.35f;
        private const float BAT_HEIGHT = 0.75f;
        private const float BAT_PERSONAL_SPACE_RADIUS = 0.6f;
        private const float BAT_HOVER_HEIGHT = 1.5f;
        private const float BAT_VERTICAL_SPEED = 4.5f;
        private const float BAT_VERTICAL_ACCELERATION = 18f;
        private const float NO_JUMP = 0f;
        private const int BAT_PACK_ATTACK_LIMIT = 5;

        private readonly BodyBox _batTorsoBox = new BodyBox(new float3(0f, 0.3125f, 0f), new float3(0.28125f, 0.25f, 0.5f));
        private readonly BodyBox _batHeadBox = new BodyBox(new float3(0f, 0.40625f, 0.375f), new float3(0.34375f, 0.3125f, 0.28125f));
        private const int WALKER_FALL_BLOCKS = 3;
        private const int WALKER_JUMP_BLOCKS = 3;

        private const int WALKER_JUMP_UP_BLOCKS = 2;
        private const int FLYER_FALL_BLOCKS = 8;
        private const int FLYER_JUMP_BLOCKS = 4;
        private const int FLYER_CLIMB_BLOCKS = 4;
        private const float FLYER_RISE_COST_PER_BLOCK = 0.5f;
        private readonly AddressablesContentMenu _addressablesContentMenu = new AddressablesContentMenu();
        private readonly ContentAssetStore _contentAssetStore = new ContentAssetStore();
        private readonly FishNetPrefabAuthoring _fishNetPrefabAuthoring = new FishNetPrefabAuthoring();
        private readonly FlightNavigationSettingsFactory _flightNavigationSettingsFactory = new FlightNavigationSettingsFactory();
        private readonly GameplayAssetsAssignerLoader _gameplayAssetsAssignerLoader = new GameplayAssetsAssignerLoader();
        private readonly GoblinGameplayContentBuilder _goblinGameplayContentBuilder = new GoblinGameplayContentBuilder();
        private readonly GoblinSpearmanContentBuilder _goblinSpearmanContentBuilder = new GoblinSpearmanContentBuilder();
        private readonly MobBehaviourDefaults _mobBehaviourDefaults = new MobBehaviourDefaults();
        private readonly MobCampContentBuilder _mobCampContentBuilder = new MobCampContentBuilder();
        private readonly TrollGameplayContentBuilder _trollGameplayContentBuilder = new TrollGameplayContentBuilder();
        [MenuItem("VoxTerra/Mobs/Create Mob Content")]
        public static void Create()
        {
            new MobContentMenu().RunCreate();
        }

        public void RunCreate()
        {
            using GameplayAssetsAssigner assigner = _gameplayAssetsAssignerLoader.LoadRequired(
                GameplayAssets.MOB_SETTINGS_FIELD,
                GameplayAssets.MOB_VISUAL_CATALOG_FIELD,
                GameplayAssets.PATH_SEARCH_SETTINGS_FIELD
            );

            CombatActionDefinition bite = _contentAssetStore.LoadRequired<CombatActionDefinition>(WOLF_BITE_PATH, "restore the bite combat asset and add it to CombatCatalog");
            CreatureSpecies werewolf = _contentAssetStore.LoadRequired<CreatureSpecies>(WEREWOLF_BODY_PATH, "first run VoxTerra > Creatures > Build Werewolf Content");
            CreatureSpecies batBody = _contentAssetStore.LoadRequired<CreatureSpecies>(BAT_BODY_PATH, "build the winged species first");
            DefaultPrefabObjects networkPrefabs = _contentAssetStore.LoadRequired<DefaultPrefabObjects>(NETWORK_PREFABS_PATH, "FishNet network prefab collection");
            RequireNetworkPrefab();
            RequireWolfBehaviourDependency();
            _goblinGameplayContentBuilder.RequireDependencies();

            MobSettings settings = _contentAssetStore.LoadOrCreate<MobSettings>(MOBS_SETTINGS_FOLDER + "/" + MOB_SETTINGS_FILE);
            MobVisualCatalog visuals = _contentAssetStore.LoadOrCreate<MobVisualCatalog>(MOBS_SETTINGS_FOLDER + "/" + MOB_VISUAL_CATALOG_FILE);
            MobSpeciesDefinition wolf = LoadOrCreateWolf(bite);
            MobSpeciesDefinition bat = LoadOrCreateBat(bite);
            PathSearchSettings pathSearch = _contentAssetStore.LoadOrCreate<PathSearchSettings>(MOBS_SETTINGS_FOLDER + "/" + PATH_SEARCH_SETTINGS_FILE);

            wolf.ApplyPathSettingsForAuthoring(LoadOrCreatePaths(WALKER_PATHS_PATH, isFlyer: false));
            bat.ApplyPathSettingsForAuthoring(LoadOrCreatePaths(FLYER_PATHS_PATH, isFlyer: true));

            MobBehaviourDefinition wolfBehaviour = LoadOrCreateWolfBehaviour();
            wolf.ApplyBehaviourForAuthoring(wolfBehaviour);
            bat.ApplyBehaviourForAuthoring(wolfBehaviour);
            _goblinGameplayContentBuilder.Create(settings, visuals, wolf.PathSettings);
            _goblinSpearmanContentBuilder.Create(settings, visuals);
            _trollGameplayContentBuilder.Create(settings, visuals);
            _mobCampContentBuilder.Create(settings);

            // Behavior asset creation saves dirty assets; mark species again to persist their new links.
            EditorUtility.SetDirty(wolf);
            EditorUtility.SetDirty(bat);

            settings.AddSpeciesForAuthoring(wolf);
            settings.AddSpeciesForAuthoring(bat);
            visuals.ApplyVisualForAuthoring(wolf, werewolf);
            visuals.ApplyVisualForAuthoring(bat, batBody);
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(visuals);

            NetworkObject prefab = LoadOrCreatePrefab();
            _fishNetPrefabAuthoring.Reserialize(prefab);
            _fishNetPrefabAuthoring.AddToNetworkPrefabs(networkPrefabs, prefab);
            AssetDatabase.SaveAssets();
            _addressablesContentMenu.RegisterConfigs();
            assigner.Assign(
                (GameplayAssets.MOB_SETTINGS_FIELD, settings),
                (GameplayAssets.MOB_VISUAL_CATALOG_FIELD, visuals),
                (GameplayAssets.PATH_SEARCH_SETTINGS_FIELD, pathSearch)
            );

            Selection.activeObject = settings;
            Debug.Log("Mob content created: " + WOLF_PATH + ", " + BAT_PATH + ", " + PREFAB_PATH + ", GameplayAssets linked.");
        }

        private MobSpeciesDefinition LoadOrCreateWolf(CombatActionDefinition bite)
        {
            _contentAssetStore.EnsureFolder(SPECIES_FOLDER);

            MobSpeciesDefinition wolf = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(WOLF_PATH);

            if (wolf == null)
            {
                wolf = ScriptableObject.CreateInstance<MobSpeciesDefinition>();
                wolf.WithFaction(MobFaction.Creatures);
                AssetDatabase.CreateAsset(wolf, WOLF_PATH);
            }

            wolf.ApplyForAuthoring(WOLF_SPECIES_ID, WOLF_NAME);
            wolf.ApplyAttacksForAuthoring(new MobAttackOption(bite, MobAttackOption.DEFAULT_MAX_DISTANCE));
            EditorUtility.SetDirty(wolf);

            return wolf;
        }

        private MobSpeciesDefinition LoadOrCreateBat(CombatActionDefinition bite)
        {
            _contentAssetStore.EnsureFolder(SPECIES_FOLDER);
            MobSpeciesDefinition bat = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(BAT_PATH);

            if (bat == null)
            {
                bat = ScriptableObject.CreateInstance<MobSpeciesDefinition>();
                bat.WithFaction(MobFaction.Creatures);
                bat.ApplyBodyForAuthoring(BAT_RADIUS, BAT_HEIGHT);
                bat.ApplyPersonalSpaceForAuthoring(BAT_PERSONAL_SPACE_RADIUS);
                bat.ApplyFlightForAuthoring(BAT_HOVER_HEIGHT, BAT_VERTICAL_SPEED, BAT_VERTICAL_ACCELERATION);
                bat.ApplyFlightNavigationForAuthoring(_flightNavigationSettingsFactory.Create());
                bat.ApplyJumpSpeedForAuthoring(NO_JUMP);
                bat.WithPackAttackLimit(BAT_PACK_ATTACK_LIMIT);
                bat.ApplyHitboxForAuthoring(_batTorsoBox, _batHeadBox);
                AssetDatabase.CreateAsset(bat, BAT_PATH);
            }

            bat.ApplyForAuthoring(BAT_SPECIES_ID, BAT_NAME);
            bat.ApplyAttacksForAuthoring(new MobAttackOption(bite, MobAttackOption.DEFAULT_MAX_DISTANCE));
            EditorUtility.SetDirty(bat);

            return bat;
        }

        private MobPathSettings LoadOrCreatePaths(string path, bool isFlyer)
        {
            _contentAssetStore.EnsureFolder(PATHS_FOLDER);
            MobPathSettings paths = AssetDatabase.LoadAssetAtPath<MobPathSettings>(path);

            if (paths != null)
                return paths;

            paths = ScriptableObject.CreateInstance<MobPathSettings>();

            if (isFlyer)
            {
                paths.ApplyMovesForAuthoring(FLYER_FALL_BLOCKS, FLYER_JUMP_BLOCKS, FLYER_CLIMB_BLOCKS);
                paths.ApplyCostsForAuthoring(FlyerCosts());
            }
            else
            {
                paths.ApplyMovesForAuthoring(WALKER_FALL_BLOCKS, WALKER_JUMP_BLOCKS, 0);
                paths.ApplyJumpUpBlocksForAuthoring(WALKER_JUMP_UP_BLOCKS);
            }

            AssetDatabase.CreateAsset(paths, path);

            return paths;
        }

        private MobBehaviourDefinition LoadOrCreateWolfBehaviour()
        {
            _contentAssetStore.EnsureFolder(BEHAVIOURS_FOLDER);
            MobBehaviourDefinition behaviour = AssetDatabase.LoadAssetAtPath<MobBehaviourDefinition>(WOLF_BEHAVIOUR_PATH);

            if (behaviour != null)
                return behaviour;

            StatusDefinition shield = RequireReturnHomeShield();
            behaviour = _mobBehaviourDefaults.CreateWolf(shield);
            AssetDatabase.CreateAsset(behaviour, WOLF_BEHAVIOUR_PATH);

            return behaviour;
        }

        private void RequireWolfBehaviourDependency()
        {
            if (AssetDatabase.LoadAssetAtPath<MobBehaviourDefinition>(WOLF_BEHAVIOUR_PATH) == null)
                RequireReturnHomeShield();
        }

        private StatusDefinition RequireReturnHomeShield()
        {
            CombatCatalog catalog = _contentAssetStore.LoadRequired<CombatCatalog>(COMBAT_CATALOG_PATH, "create CombatCatalog and add definitions in the Inspector");
            StatusDefinition shield = _mobBehaviourDefaults.FindReturnHomeShield(catalog.Definitions);

            if (shield == null)
                throw new InvalidOperationException("The combat catalog has no return-home shield: restore its asset and add it to Statuses.");

            return shield;
        }

        private void RequireNetworkPrefab()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            bool isBroken = prefab != null && prefab.GetComponent<NetworkObject>() == null;

            if (isBroken)
                throw new InvalidOperationException("Mob.prefab has no NetworkObject.");

            _fishNetPrefabAuthoring.RequireSupportedFishNet();
        }

        private PathCosts FlyerCosts()
        {
            return new PathCosts
            {
                StepUp = MobPathSettings.DEFAULT_STEP_UP_COST,
                FallPerBlock = MobPathSettings.DEFAULT_FALL_COST_PER_BLOCK,
                Jump = 0f,
                ClimbPerBlock = FLYER_RISE_COST_PER_BLOCK,
                Water = 0f,
                WaterEdge = 0f
            };
        }

        private NetworkObject LoadOrCreatePrefab()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);

            if (existing != null)
                return existing.GetComponent<NetworkObject>();

            GameObject root = new GameObject("Mob");
            NetworkObject networkObject = root.AddComponent<NetworkObject>();
            NetworkTransform networkTransform = root.AddComponent<NetworkTransform>();
            root.AddComponent<MobNetworkBridge>();

            SetField(networkObject, ENABLE_PREDICTION_FIELD, false);
            SetField(networkTransform, CLIENT_AUTHORITATIVE_FIELD, false);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
            Object.DestroyImmediate(root);

            return prefab.GetComponent<NetworkObject>();
        }

        private void SetField(Object component, string fieldName, bool value)
        {
            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty field = serialized.FindProperty(fieldName);

            if (field == null)
                throw new InvalidOperationException(component.GetType().Name + " has no field " + fieldName + ": has FishNet changed?");

            field.boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
