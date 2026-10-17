using System;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Content;
using _Project.Code.Editor.Net;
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
    /// <summary>Создаёт всё, без чего существо не появится: вид, настройки, каталог отображения и сетевой префаб.</summary>
    /// <remarks>
    /// Одной командой, чтобы ассеты, префаб, коллекция сетевых префабов и ссылки GameplayAssets
    /// не разъехались. Повторный запуск безопасен: существующие ассеты не пересоздаются, числа,
    /// подобранные в инспекторе, остаются, переписываются только номер, имя и ссылки.
    /// Укус берётся из боевого каталога, поэтому его ассет должен быть создан и включён в каталог,
    /// а тело — волколак, его собирает <c>CubePG > Creatures > Build Werewolf Content</c>.
    ///
    /// Префаб, собранный скриптом, FishNet не ресериализует сам — служебные поля сетевого объекта
    /// проставляются здесь же, из кода (см. граблю в <c>.claude/pitfalls/unity-editor.md</c>).
    /// </remarks>
    public static class MobContentMenu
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
        private const float BAT_VERTICAL_SPEED = 4.5f;
        private const float BAT_VERTICAL_ACCELERATION = 18f;
        private const float NO_JUMP = 0f;
        private const int BAT_PACK_ATTACK_LIMIT = 5;

        // Коробки мыши сняты с модели Winged в позе покоя.
        private static readonly BodyBox _batTorsoBox = new BodyBox(new float3(0f, 0.3125f, 0f), new float3(0.28125f, 0.25f, 0.5f));
        private static readonly BodyBox _batHeadBox = new BodyBox(new float3(0f, 0.40625f, 0.375f), new float3(0.34375f, 0.3125f, 0.28125f));
        private const int WALKER_FALL_BLOCKS = 3;
        private const int WALKER_JUMP_BLOCKS = 3;

        /// <summary>Уступ, на который ходячий запрыгивает: такой же, на какой подтягивается игрок.</summary>
        private const int WALKER_JUMP_UP_BLOCKS = 2;
        private const int FLYER_FALL_BLOCKS = 8;
        private const int FLYER_JUMP_BLOCKS = 4;
        private const int FLYER_CLIMB_BLOCKS = 4;
        private const float FLYER_RISE_COST_PER_BLOCK = 0.5f;

        [MenuItem("CubePG/Mobs/Create Mob Content")]
        public static void Create()
        {
            using GameplayAssetsAssigner assigner = GameplayAssetsAssigner.LoadRequired(
                SETTINGS_ROOT_FIELD,
                VISUAL_CATALOG_ROOT_FIELD,
                PATH_SEARCH_ROOT_FIELD
            );

            CombatActionDefinition bite = ContentAssetStore.LoadRequired<CombatActionDefinition>(WOLF_BITE_PATH, "восстанови боевой ассет укуса и добавь его в CombatCatalog");
            CreatureSpecies werewolf = ContentAssetStore.LoadRequired<CreatureSpecies>(WEREWOLF_BODY_PATH, "сначала CubePG > Creatures > Build Werewolf Content");
            CreatureSpecies batBody = ContentAssetStore.LoadRequired<CreatureSpecies>(BAT_BODY_PATH, "нужен собранный крылатый вид");
            DefaultPrefabObjects networkPrefabs = ContentAssetStore.LoadRequired<DefaultPrefabObjects>(NETWORK_PREFABS_PATH, "коллекция сетевых префабов FishNet");
            RequireNetworkPrefab();
            RequireWolfBehaviourDependency();
            GoblinGameplayContentBuilder.RequireDependencies();

            MobSettings settings = ContentAssetStore.LoadOrCreate<MobSettings>(MOBS_SETTINGS_FOLDER + "/" + MOB_SETTINGS_FILE);
            MobVisualCatalog visuals = ContentAssetStore.LoadOrCreate<MobVisualCatalog>(MOBS_SETTINGS_FOLDER + "/" + MOB_VISUAL_CATALOG_FILE);
            MobSpeciesDefinition wolf = LoadOrCreateWolf(bite);
            MobSpeciesDefinition bat = LoadOrCreateBat(bite);
            PathSearchSettings pathSearch = ContentAssetStore.LoadOrCreate<PathSearchSettings>(MOBS_SETTINGS_FOLDER + "/" + PATH_SEARCH_SETTINGS_FILE);

            wolf.ApplyPathSettingsForAuthoring(LoadOrCreatePaths(WALKER_PATHS_PATH, isFlyer: false));
            bat.ApplyPathSettingsForAuthoring(LoadOrCreatePaths(FLYER_PATHS_PATH, isFlyer: true));

            // Своего графа у летающего нет: мышь ведёт тот же граф, что волка.
            MobBehaviourDefinition wolfBehaviour = LoadOrCreateWolfBehaviour();
            wolf.ApplyBehaviourForAuthoring(wolfBehaviour);
            bat.ApplyBehaviourForAuthoring(wolfBehaviour);
            GoblinGameplayContentBuilder.Create(settings, visuals, wolf.PathSettings);
            TrollGameplayContentBuilder.Create(settings, visuals);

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
            FishNetPrefabAuthoring.Reserialize(prefab);
            FishNetPrefabAuthoring.AddToNetworkPrefabs(networkPrefabs, prefab);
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

        private static MobSpeciesDefinition LoadOrCreateWolf(CombatActionDefinition bite)
        {
            ContentAssetStore.EnsureFolder(SPECIES_FOLDER);

            MobSpeciesDefinition wolf = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(WOLF_PATH);

            if (wolf == null)
            {
                wolf = ScriptableObject.CreateInstance<MobSpeciesDefinition>();
                wolf.WithFaction(MobFaction.Creatures);
                wolf.WithTypicalBox(WOLF_TYPICAL_BOX_WIDTH, WOLF_TYPICAL_BOX_HEIGHT);
                AssetDatabase.CreateAsset(wolf, WOLF_PATH);
            }

            wolf.ApplyForAuthoring(WOLF_SPECIES_ID, WOLF_NAME);
            wolf.ApplyAttacksForAuthoring(MobAttackOption.Create(bite, MobAttackOption.DEFAULT_MAX_DISTANCE));
            EditorUtility.SetDirty(wolf);

            return wolf;
        }

        private static MobSpeciesDefinition LoadOrCreateBat(CombatActionDefinition bite)
        {
            ContentAssetStore.EnsureFolder(SPECIES_FOLDER);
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
            bat.ApplyForAuthoring(BAT_SPECIES_ID, BAT_NAME);
            bat.ApplyAttacksForAuthoring(MobAttackOption.Create(bite, MobAttackOption.DEFAULT_MAX_DISTANCE));
            EditorUtility.SetDirty(bat);

            return bat;
        }

        /// <remarks>
        /// Летающему вода и обрыв не помеха, а стена — только подъём: его путь идёт по поверхности с высотой
        /// над ней. Числа ставятся при создании; подобранные в инспекторе потом не переписываются.
        /// </remarks>
        private static MobPathSettings LoadOrCreatePaths(string path, bool isFlyer)
        {
            ContentAssetStore.EnsureFolder(PATHS_FOLDER);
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
            ContentAssetStore.EnsureFolder(BEHAVIOURS_FOLDER);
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
            CombatCatalog catalog = ContentAssetStore.LoadRequired<CombatCatalog>(COMBAT_CATALOG_PATH, "создай CombatCatalog и добавь определения в Inspector");
            StatusDefinition shield = MobBehaviourDefaults.FindReturnHomeShield(catalog.Definitions);

            if (shield == null)
                throw new InvalidOperationException("В боевом каталоге нет щита дороги домой: восстанови его ассет и добавь в Statuses.");

            return shield;
        }

        private static void RequireNetworkPrefab()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            bool isBroken = prefab != null && prefab.GetComponent<NetworkObject>() == null;

            if (isBroken)
                throw new InvalidOperationException("Mob.prefab has no NetworkObject.");

            FishNetPrefabAuthoring.RequireSupportedFishNet();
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
    }
}
