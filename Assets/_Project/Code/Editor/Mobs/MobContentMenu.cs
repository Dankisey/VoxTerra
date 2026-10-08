using System;
using System.Reflection;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Combat;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.Net;
using FishNet.Component.Transforming;
using FishNet.Managing.Object;
using FishNet.Object;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Создаёт всё, без чего существо не появится: вид, настройки, каталог отображения и сетевой префаб.</summary>
    /// <remarks>
    /// Одной командой, чтобы ассеты, префаб, коллекция сетевых префабов и ссылки GameplayAssets
    /// не разъехались. Повторный запуск безопасен: существующие ассеты не пересоздаются, числа,
    /// подобранные в инспекторе, остаются, переписываются только номер, имя и ссылки.
    /// Укус берётся из боевого каталога, поэтому сначала нужна <c>CubePG > Combat > Rebuild Combat Content</c>,
    /// а тело — волколак, его собирает <c>CubePG > Creatures > Build Werewolf Content</c>.
    ///
    /// Префаб, собранный скриптом, FishNet не ресериализует сам — служебные поля сетевого объекта
    /// проставляются здесь же, из кода (см. граблю в <c>.claude/pitfalls/unity-editor.md</c>).
    /// </remarks>
    public static class MobContentMenu
    {
        private const string MOBS_FOLDER = "Mobs";
        private const string SETTINGS_ROOT = "Assets/_Project/Settings";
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
        private const string SETTINGS_ROOT_FIELD = "_mobSettings";
        private const string VISUAL_CATALOG_ROOT_FIELD = "_mobVisualCatalog";
        private const string PATH_SEARCH_ROOT_FIELD = "_pathSearchSettings";
        private const string WOLF_NAME = "Wolf";
        private const string BAT_NAME = "Bat";
        private const ushort WOLF_SPECIES_ID = 1;
        private const ushort BAT_SPECIES_ID = 2;
        private const int WOLF_TYPICAL_BOX_WIDTH = 1;
        private const int WOLF_TYPICAL_BOX_HEIGHT = 2;
        private const int BAT_TYPICAL_BOX_WIDTH = 1;
        private const int BAT_TYPICAL_BOX_HEIGHT = 1;
        private const float BAT_RADIUS = 0.35f;
        private const float BAT_HEIGHT = 0.75f;
        private const float BAT_PERSONAL_SPACE_RADIUS = 0.6f;
        private const float BAT_HOVER_HEIGHT = 1.5f;
        private const float BAT_VERTICAL_SPEED = 3f;
        private const float BAT_VERTICAL_ACCELERATION = 12f;
        private const float NO_JUMP = 0f;
        private const int BAT_PACK_ATTACK_LIMIT = 5;

        // Коробки мыши по модели Winged в позе покоя (замер 2026-10-07); крылья в попадание не входят.
        private static readonly BodyBox _batTorsoBox = new BodyBox(new float3(0f, 0.3125f, 0f), new float3(0.28125f, 0.25f, 0.5f));
        private static readonly BodyBox _batHeadBox = new BodyBox(new float3(0f, 0.40625f, 0.375f), new float3(0.34375f, 0.3125f, 0.28125f));
        private const int WALKER_FALL_BLOCKS = 3;
        private const int WALKER_JUMP_BLOCKS = 3;

        /// <summary>Уступ, на который ходячий запрыгивает: 2 блока, как подтягивается игрок (пользователь 2026-10-05).</summary>
        private const int WALKER_JUMP_UP_BLOCKS = 2;
        private const int FLYER_FALL_BLOCKS = 8;
        private const int FLYER_JUMP_BLOCKS = 4;
        private const int FLYER_CLIMB_BLOCKS = 4;
        private const float FLYER_RISE_COST_PER_BLOCK = 0.5f;
        private const bool CHECK_FOR_DUPLICATES = true;
        private const bool NOT_INITIALIZED_HERE = false;
        private const int NOT_FOUND = -1;

        private const BindingFlags INTERNAL_INSTANCE = BindingFlags.Instance | BindingFlags.NonPublic;

        [MenuItem("CubePG/Mobs/Create Mob Content")]
        public static void Create()
        {
            using GameplayAssetsAssigner assigner = GameplayAssetsAssigner.LoadRequired(
                SETTINGS_ROOT_FIELD,
                VISUAL_CATALOG_ROOT_FIELD,
                PATH_SEARCH_ROOT_FIELD
            );

            CombatActionDefinition bite = LoadRequired<CombatActionDefinition>(WOLF_BITE_PATH, "сначала CubePG > Combat > Rebuild Combat Content");
            CreatureSpecies werewolf = LoadRequired<CreatureSpecies>(WEREWOLF_BODY_PATH, "сначала CubePG > Creatures > Build Werewolf Content");
            CreatureSpecies batBody = LoadRequired<CreatureSpecies>(BAT_BODY_PATH, "нужен собранный крылатый вид");
            LoadRequired<DefaultPrefabObjects>(NETWORK_PREFABS_PATH, "коллекция сетевых префабов FishNet");
            RequireNetworkPrefab();
            RequireWolfBehaviourDependency();
            GoblinGameplayContentBuilder.RequireDependencies();

            MobSettings settings = SettingsAssetCreator.LoadOrCreate<MobSettings>(MOBS_FOLDER, MOB_SETTINGS_FILE);
            MobVisualCatalog visuals = SettingsAssetCreator.LoadOrCreate<MobVisualCatalog>(MOBS_FOLDER, MOB_VISUAL_CATALOG_FILE);
            MobSpeciesDefinition wolf = LoadOrCreateWolf(bite);
            MobSpeciesDefinition bat = LoadOrCreateBat(bite);
            PathSearchSettings pathSearch = SettingsAssetCreator.LoadOrCreate<PathSearchSettings>(MOBS_FOLDER, PATH_SEARCH_SETTINGS_FILE);

            wolf.ApplyPathSettingsForAuthoring(LoadOrCreatePaths(WALKER_PATHS_PATH, isFlyer: false));
            bat.ApplyPathSettingsForAuthoring(LoadOrCreatePaths(FLYER_PATHS_PATH, isFlyer: true));

            // До своего поведения летающего (шаг 10 вехи M7) мышь ведёт тот же граф, что волка.
            MobBehaviourDefinition wolfBehaviour = LoadOrCreateWolfBehaviour();
            wolf.ApplyBehaviourForAuthoring(wolfBehaviour);
            bat.ApplyBehaviourForAuthoring(wolfBehaviour);
            GoblinGameplayContentBuilder.Create(settings, visuals, wolf.PathSettings);

            // Создание ассета поведения сохраняет изменённые ассеты: виды надо пометить заново, иначе ссылка не запишется.
            EditorUtility.SetDirty(wolf);
            EditorUtility.SetDirty(bat);

            settings.AddSpeciesForAuthoring(wolf);
            settings.AddSpeciesForAuthoring(bat);
            visuals.ApplyVisualForAuthoring(wolf, werewolf);
            visuals.ApplyVisualForAuthoring(bat, batBody);
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(visuals);

            NetworkObject prefab = LoadOrCreatePrefab();
            Reserialize(prefab);
            AddToNetworkPrefabs(prefab);
            AssetDatabase.SaveAssets();

            AddressablesContentMenu.RegisterConfigs();
            assigner.Assign(
                (SETTINGS_ROOT_FIELD, settings),
                (VISUAL_CATALOG_ROOT_FIELD, visuals),
                (PATH_SEARCH_ROOT_FIELD, pathSearch)
            );

            Selection.activeObject = settings;
            Debug.Log("Mob content created: " + WOLF_PATH + ", " + BAT_PATH + ", " + PREFAB_PATH + ", GameplayAssets linked.");
        }

        private static T LoadRequired<T>(string path, string hint) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);

            if (asset == null)
                throw new InvalidOperationException("Нет ассета " + path + ": " + hint + ".");

            return asset;
        }

        private static MobSpeciesDefinition LoadOrCreateWolf(CombatActionDefinition bite)
        {
            EnsureFolder(SPECIES_FOLDER);

            MobSpeciesDefinition wolf = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(WOLF_PATH);

            if (wolf == null)
            {
                wolf = ScriptableObject.CreateInstance<MobSpeciesDefinition>();
                wolf.WithFaction(MobFaction.Creatures);
                wolf.WithTypicalBox(WOLF_TYPICAL_BOX_WIDTH, WOLF_TYPICAL_BOX_HEIGHT);
                AssetDatabase.CreateAsset(wolf, WOLF_PATH);
            }

            wolf.ApplyForAuthoring(WOLF_SPECIES_ID, WOLF_NAME, bite);
            EditorUtility.SetDirty(wolf);

            return wolf;
        }

        private static MobSpeciesDefinition LoadOrCreateBat(CombatActionDefinition bite)
        {
            EnsureFolder(SPECIES_FOLDER);
            MobSpeciesDefinition bat = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(BAT_PATH);

            if (bat == null)
            {
                bat = ScriptableObject.CreateInstance<MobSpeciesDefinition>();
                bat.WithFaction(MobFaction.Creatures);
                bat.WithTypicalBox(BAT_TYPICAL_BOX_WIDTH, BAT_TYPICAL_BOX_HEIGHT);
                bat.ApplyBodyForAuthoring(BAT_RADIUS, BAT_HEIGHT);
                bat.ApplyPersonalSpaceForAuthoring(BAT_PERSONAL_SPACE_RADIUS);
                bat.ApplyFlightForAuthoring(BAT_HOVER_HEIGHT, BAT_VERTICAL_SPEED, BAT_VERTICAL_ACCELERATION);
                bat.ApplyFlightNavigationForAuthoring(FlightNavigationSettings.Default);
                bat.ApplyJumpSpeedForAuthoring(NO_JUMP);
                bat.WithPackAttackLimit(BAT_PACK_ATTACK_LIMIT);
                bat.ApplyHitboxForAuthoring(_batTorsoBox, _batHeadBox);
                AssetDatabase.CreateAsset(bat, BAT_PATH);
            }

            // До собственного боевого контента мышь использует существующее действие укуса.
            bat.ApplyForAuthoring(BAT_SPECIES_ID, BAT_NAME, bite);
            EditorUtility.SetDirty(bat);

            return bat;
        }

        /// <remarks>
        /// Летающему вода и обрыв не помеха, а стена — только подъём: его путь идёт по поверхности с высотой
        /// над ней. Числа ставятся при создании; подобранные в инспекторе потом не переписываются.
        /// </remarks>
        private static MobPathSettings LoadOrCreatePaths(string path, bool isFlyer)
        {
            EnsureFolder(PATHS_FOLDER);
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

        /// <remarks>Граф ставится при создании; подобранный в инспекторе потом не переписывается.</remarks>
        private static MobBehaviourDefinition LoadOrCreateWolfBehaviour()
        {
            EnsureFolder(BEHAVIOURS_FOLDER);
            MobBehaviourDefinition behaviour = AssetDatabase.LoadAssetAtPath<MobBehaviourDefinition>(WOLF_BEHAVIOUR_PATH);

            if (behaviour != null)
                return behaviour;

            StatusDefinition shield = RequireReturnHomeShield();
            behaviour = MobBehaviourDefaults.CreateWolf(shield);
            AssetDatabase.CreateAsset(behaviour, WOLF_BEHAVIOUR_PATH);

            return behaviour;
        }

        private static void RequireWolfBehaviourDependency()
        {
            if (AssetDatabase.LoadAssetAtPath<MobBehaviourDefinition>(WOLF_BEHAVIOUR_PATH) == null)
                RequireReturnHomeShield();
        }

        private static StatusDefinition RequireReturnHomeShield()
        {
            CombatCatalog catalog = LoadRequired<CombatCatalog>(COMBAT_CATALOG_PATH, "сначала CubePG > Combat > Rebuild Combat Content");
            StatusDefinition shield = MobBehaviourDefaults.FindReturnHomeShield(catalog.Definitions);

            if (shield == null)
                throw new InvalidOperationException("В боевом каталоге нет щита дороги домой: пересобери CubePG > Combat > Rebuild Combat Content.");

            return shield;
        }

        private static void RequireNetworkPrefab()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            bool isBroken = prefab != null && prefab.GetComponent<NetworkObject>() == null;

            if (isBroken)
                throw new InvalidOperationException("Mob.prefab has no NetworkObject.");

            RequireNetworkMethod("RemoveDuplicateNetworkObjects");
            RequireNetworkMethod("ReserializeEditorSetValues");
        }

        private static PathCosts FlyerCosts()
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

        /// <remarks>
        /// Корень префаба — ступни существа, как у игрока: тело клиент собирает под ним в рантайме.
        /// Позицию возит <c>NetworkTransform</c> с серверным авторитетом; предсказания у существа нет.
        /// </remarks>
        private static NetworkObject LoadOrCreatePrefab()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);

            if (existing != null)
                return existing.GetComponent<NetworkObject>();

            GameObject root = new GameObject("Mob");
            NetworkObject networkObject = root.AddComponent<NetworkObject>();
            NetworkTransform networkTransform = root.AddComponent<NetworkTransform>();
            root.AddComponent<MobNetworkBridge>();

            SetField(networkObject, "_enablePrediction", false);
            SetField(networkTransform, "_clientAuthoritative", false);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
            Object.DestroyImmediate(root);

            return prefab.GetComponent<NetworkObject>();
        }

        private static void SetField(Object component, string fieldName, bool value)
        {
            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty field = serialized.FindProperty(fieldName);

            if (field == null)
                throw new InvalidOperationException(component.GetType().Name + " не содержит поле " + fieldName + ": FishNet обновился?");

            field.boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <remarks>
        /// То же, что делает кнопка <c>Run Task</c> окна FishNet «Reserialize NetworkObjects» для префабов:
        /// методы внутренние, поэтому через отражение. Пункт меню сам по себе работы не делает.
        /// </remarks>
        private static void Reserialize(NetworkObject prefab)
        {
            Invoke(prefab, "RemoveDuplicateNetworkObjects");
            Invoke(prefab, "ReserializeEditorSetValues", true, false);
            EditorUtility.SetDirty(prefab);
            EditorUtility.SetDirty(prefab.gameObject);
        }

        /// <remarks>
        /// Сетевые префабы берутся из коллекции FishNet, а не через Addressables. Генератор FishNet
        /// обычно добавляет новый префаб сам; здесь это делается явно, без дубля.
        /// </remarks>
        private static void AddToNetworkPrefabs(NetworkObject prefab)
        {
            DefaultPrefabObjects collection = LoadRequired<DefaultPrefabObjects>(NETWORK_PREFABS_PATH, "коллекция сетевых префабов FishNet");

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
            MethodInfo method = RequireNetworkMethod(methodName);
            method.Invoke(networkObject, arguments);
        }

        private static MethodInfo RequireNetworkMethod(string methodName)
        {
            MethodInfo method = typeof(NetworkObject).GetMethod(methodName, INTERNAL_INSTANCE);

            if (method == null)
                throw new InvalidOperationException("У NetworkObject нет метода " + methodName + ": FishNet обновился?");

            return method;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            int lastSlash = path.LastIndexOf('/');
            string parent = path.Substring(0, lastSlash);
            string name = path.Substring(lastSlash + 1);

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
