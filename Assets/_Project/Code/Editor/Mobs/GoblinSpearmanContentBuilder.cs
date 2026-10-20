using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Content;
using _Project.Code.Editor.Vox;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Navigation;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Гоблин-копейщик: тело лучника со своей походкой, копьё, ближнее поведение, тычок и рывок с разбега из боевого каталога.</summary>
    /// <remarks>
    /// Числа ставятся только новому ассету; подобранные в инспекторе потом не переписываются. Действия и копьё —
    /// готовые ассеты каталога: здесь они только связываются с видом и позами.
    /// </remarks>
    public static class GoblinSpearmanContentBuilder
    {
        private const ushort SPECIES_ID = 5;
        private const string SPECIES_NAME = "Goblin Spearman";
        private const ushort THRUST_ID = 16;
        private const ushort CHARGE_ID = 17;
        private const ushort BOUNCE_ID = 15;
        private const ushort SPEAR_ID = 4;
        private const string SPECIES_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinSpearman.asset";
        private const string BEHAVIOUR_PATH = "Assets/_Project/Settings/Mobs/Behaviours/GoblinSpearmanBehaviour.asset";
        private const string PATHS_PATH = "Assets/_Project/Settings/Mobs/Paths/GoblinPaths.asset";
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string WEAPONS_PATH = "Assets/_Project/Settings/Combat/WeaponModels/WeaponVisualCatalog.asset";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string SPEAR_MODEL_PATH = "Assets/_Project/Art/Weapons/Spear.vox";
        private const string SPEAR_VISUAL_PATH = "Assets/_Project/Settings/Creatures/Goblin/GoblinSpearVisual.asset";
        private const string BODY_PATH = "Assets/_Project/Settings/Creatures/Goblin/GoblinSpearman.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Creatures/Goblin/GoblinSpearmanAnimationSettings.asset";
        private const string BODY_ANIMATION_PATH = "Assets/_Project/Settings/Creatures/Goblin/GoblinSpearmanBodyAnimationSettings.asset";
        private const string ANIMATIONS_FOLDER = "Assets/_Project/Settings/Combat/Animations/";
        private const string TRACKS_FOLDER = ANIMATIONS_FOLDER + "Tracks/";
        private const string ASSET_EXTENSION = ".asset";
        private const string SPEARMAN_DEPENDENCY = "зависимость контента копейщика";

        private const int PACK_ATTACK_LIMIT = 2;
        private const float MOVEMENT_RADIUS = 0.28f;
        private const float MOVEMENT_HEIGHT = 1.32f;
        private const float SWIMMING_HITBOX_PIVOT_HEIGHT = 1.1f;

        /// <summary>Ждёт очереди вплотную, как волк, а место берёт издали: рывок начинается с 8 м.</summary>
        private const float ATTACK_WAIT_DISTANCE = 4f;
        private const float ATTACK_APPROACH_DISTANCE = 9f;

        private const float THRUST_REACH = 2.5f;
        private const int THRUST_WEIGHT = 3;
        private const int THRUST_COOLDOWN_TICKS = 60;
        private const float CHARGE_MIN_DISTANCE = 3f;
        private const float CHARGE_REACH = 8f;
        private const int CHARGE_WEIGHT = 2;

        /// <summary>Рывок открывает бой: ждёт столько после любой своей атаки, вплотную тычок его откладывает.</summary>
        private const int CHARGE_TICKS_AFTER_ANY_ATTACK = 180;

        /// <summary>Задняя кисть берёт древко ближе к торцу на эту длину модели от ведущей.</summary>
        private const float SPEAR_OFF_HAND_GRIP = 0.7f;

        /// <summary>Наготове тело довёрнуто к копью справа: оно ближе к середине корпуса.</summary>
        private const float GUARD_STANCE_DEGREES = 20f;

        /// <summary>Трость: копьё почти вертикально, торец у земли под опущенной кистью — сдвиг вверх по древку от хвата.</summary>
        private static readonly Vector3 _staffOffset = new Vector3(0f, 0.55f, 0f);
        private static readonly Vector3 _staffDirection = new Vector3(0f, 1f, 0.12f);

        /// <summary>Хват ведущей кисти — у тряпки под наконечником, в вокселях модели (X, длина, Y файла).</summary>
        private static readonly Vector3 _spearGripVoxels = new Vector3(3f, 40f, 3f);

        // Коробки гоблина сняты с модели в позе покоя: торс и череп с рылом, без ушей — те же, что у лучника.
        private static readonly BodyBox _torsoBox = new BodyBox(new float3(0f, 0.63f, 0f), new float3(0.36f, 0.54f, 0.36f));
        private static readonly BodyBox _headBox = new BodyBox(new float3(0f, 1.08f, 0.045f), new float3(0.54f, 0.54f, 0.54f));

        public static void Create(MobSettings settings, MobVisualCatalog visuals)
        {
            CombatCatalog catalog = ContentAssetStore.LoadRequired<CombatCatalog>(COMBAT_PATH, SPEARMAN_DEPENDENCY);
            CombatActionDefinition thrust = RequireAction(catalog, THRUST_ID);
            CombatActionDefinition charge = RequireAction(catalog, CHARGE_ID);
            CombatActionDefinition bounce = RequireAction(catalog, BOUNCE_ID);
            CreatureWeaponDefinition spear = catalog.Definitions.WeaponById(SPEAR_ID) as CreatureWeaponDefinition;

            if (spear == null)
                throw new InvalidOperationException("Нет копья " + SPEAR_ID + " в боевом каталоге: сначала создай его ассет.");

            MobSpeciesDefinition species = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPECIES_PATH);

            if (species == null)
            {
                species = ScriptableObject.CreateInstance<MobSpeciesDefinition>();
                species.WithFaction(MobFaction.Creatures).WithPackAttackLimit(PACK_ATTACK_LIMIT).WithCanBeThrown();
                species.ApplyBodyForAuthoring(MOVEMENT_RADIUS, MOVEMENT_HEIGHT);
                species.ApplyHitboxForAuthoring(_torsoBox, _headBox);
                species.ApplySwimmingHitboxForAuthoring(SWIMMING_HITBOX_PIVOT_HEIGHT);
                species.ApplyAttackDistancesForAuthoring(ATTACK_WAIT_DISTANCE, ATTACK_APPROACH_DISTANCE);
                species.ApplyAttacksForAuthoring(
                    MobAttackOption.Create(thrust, THRUST_REACH).WithWeight(THRUST_WEIGHT).WithCooldownTicks(THRUST_COOLDOWN_TICKS),
                    MobAttackOption.Create(charge, CHARGE_REACH).WithMinDistance(CHARGE_MIN_DISTANCE).WithWeight(CHARGE_WEIGHT).WithTicksAfterAnyAttack(CHARGE_TICKS_AFTER_ANY_ATTACK)
                );
                AssetDatabase.CreateAsset(species, SPECIES_PATH);
            }

            MobBehaviourDefinition behaviour = AssetDatabase.LoadAssetAtPath<MobBehaviourDefinition>(BEHAVIOUR_PATH);

            if (behaviour == null)
            {
                behaviour = MobBehaviourDefaults.CreateSpearman(MobBehaviourDefaults.FindReturnHomeShield(catalog.Definitions));
                AssetDatabase.CreateAsset(behaviour, BEHAVIOUR_PATH);
            }

            species.ApplyForAuthoring(SPECIES_ID, SPECIES_NAME);
            species.ApplyBehaviourForAuthoring(behaviour);
            species.ApplyPathSettingsForAuthoring(ContentAssetStore.LoadRequired<MobPathSettings>(PATHS_PATH, "пути гоблина: сначала сборщик лучника"));
            settings.AddSpeciesForAuthoring(species);

            ApplyOwnBody(species, visuals, spear);
            CreatePoses(thrust, charge, bounce);

            EditorUtility.SetDirty(species);
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(visuals);
            AssetDatabase.SaveAssetIfDirty(species);
            AssetDatabase.SaveAssetIfDirty(settings);
            AssetDatabase.SaveAssetIfDirty(visuals);
        }

        /// <summary>Тело гоблина со своей живой походкой и копьём в руке.</summary>
        public static void ApplyOwnBody(MobSpeciesDefinition species, MobVisualCatalog visuals, CreatureWeaponDefinition spear)
        {
            CreatureSpecies body = GoblinContentBuilder.CreateWith(BODY_PATH, LoadOrCreateAnimation());
            visuals.ApplyVisualForAuthoring(species, body, CreateSpearVisual(spear));
            EditorUtility.SetDirty(visuals);
            AssetDatabase.SaveAssetIfDirty(visuals);
        }

        private static CombatActionDefinition RequireAction(CombatCatalog catalog, ushort id)
        {
            CombatActionDefinition action = catalog.Definitions.ActionById(id);

            if (action == null)
                throw new InvalidOperationException("Нет действия " + id + " в боевом каталоге: сначала создай ассеты действий копейщика.");

            return action;
        }

        /// <summary>Свои настройки анимации копейщика: копия общих гуманоидных, у которой своя только походка корпуса.</summary>
        /// <remarks>Создаются один раз; ноги, руки и боевые позы остаются общими ссылками.</remarks>
        private static CharacterAnimationSettings LoadOrCreateAnimation()
        {
            CharacterAnimationSettings animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);

            if (animation != null)
                return animation;

            CharacterAnimationSettings shared = ContentAssetStore.LoadRequired<CharacterAnimationSettings>(GoblinContentBuilder.ANIMATION_PATH, SPEARMAN_DEPENDENCY);
            animation = ContentAssetStore.CopyOf(shared, ANIMATION_PATH);
            BodyAnimationSettings body = ContentAssetStore.CopyOf(shared.Body, BODY_ANIMATION_PATH);
            GoblinSpearmanGaitSettings.ApplyLivelyWalk(body);

            SerializedObject serialized = new SerializedObject(animation);
            serialized.FindProperty("_body").objectReferenceValue = body;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(animation);
            AssetDatabase.SaveAssetIfDirty(animation);

            return animation;
        }

        private static MobWeaponVisual CreateSpearVisual(CreatureWeaponDefinition spear)
        {
            ImportSpearModel();
            WeaponVisualCatalog weapons = ContentAssetStore.LoadRequired<WeaponVisualCatalog>(WEAPONS_PATH, SPEARMAN_DEPENDENCY);

            if (weapons.TryGetWeapon(spear.Id, out WeaponVisual _) == false)
            {
                weapons.ApplyWeaponForAuthoring(SpearModelOf(spear));
                EditorUtility.SetDirty(weapons);
                AssetDatabase.SaveAssetIfDirty(weapons);
            }

            MobWeaponVisual visual = ContentAssetStore.LoadOrCreate<MobWeaponVisual>(SPEAR_VISUAL_PATH);
            visual.ApplyForAuthoring(weapons, spear);
            EditorUtility.SetDirty(visual);
            AssetDatabase.SaveAssetIfDirty(visual);

            return visual;
        }

        /// <remarks>
        /// Копьё всегда в руке: наготове — двумя руками наперевес, без врага — тростью, это его «убранное» место.
        /// </remarks>
        private static WeaponVisual SpearModelOf(CreatureWeaponDefinition spear)
        {
            Mesh mesh = ContentAssetStore.LoadRequired<Mesh>(SPEAR_MODEL_PATH, "модель копья: python Tools/Vox/build_weapon_models.py");
            Vector3 rotation = Quaternion.FromToRotation(Vector3.up, GoblinSpearTracks.GuardSpear.normalized).eulerAngles;
            Vector3 staffRotation = Quaternion.FromToRotation(Vector3.up, _staffDirection.normalized).eulerAngles;
            WeaponVisualPlacement inHand = new WeaponVisualPlacement(true, CreatureBone.RightHand, Vector3.zero, rotation);
            WeaponVisualPlacement staff = new WeaponVisualPlacement(true, CreatureBone.RightHand, _staffOffset, staffRotation);
            WeaponVisualPiece shaft = new WeaponVisualPiece("Spear", mesh, inHand, staff)
                .WithIsPosed()
                .WithOffHandGripDistance(SPEAR_OFF_HAND_GRIP)
                .WithGuardHandLocalPosition(GoblinSpearTracks.GuardHand);

            return new WeaponVisual(spear, "Goblin spear", shaft).WithTwoHandedGuard(GUARD_STANCE_DEGREES);
        }

        /// <remarks>Мелкий воксель оружия, как у катаны и дубины; пивот — хват ведущей кисти.</remarks>
        private static void ImportSpearModel()
        {
            AssetDatabase.ImportAsset(SPEAR_MODEL_PATH);
            VoxImporter importer = AssetImporter.GetAtPath(SPEAR_MODEL_PATH) as VoxImporter;

            if (importer == null)
                throw new InvalidOperationException("Нет модели " + SPEAR_MODEL_PATH + ": сначала python Tools/Vox/build_weapon_models.py.");

            bool hasChanged = importer.ApplyForAuthoring(VoxDetail.Double, VoxPivot.Custom, _spearGripVoxels);

            if (hasChanged == false)
                return;

            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
        }

        /// <summary>Позы тычка, рывка и отскока в каталоге отображения действий; уже подобранные не переписывает.</summary>
        private static void CreatePoses(CombatActionDefinition thrust, CombatActionDefinition charge, CombatActionDefinition bounce)
        {
            ActionPresentationCatalog presentation = ContentAssetStore.LoadRequired<ActionPresentationCatalog>(PRESENTATION_PATH, SPEARMAN_DEPENDENCY);
            presentation.ApplyPoseForAuthoring(thrust, LoadOrCreatePose(thrust, GoblinSpearTracks.Thrust));
            presentation.ApplyPoseForAuthoring(charge, LoadOrCreatePose(charge, GoblinSpearTracks.Charge));
            presentation.ApplyPoseForAuthoring(bounce, LoadOrCreatePose(bounce, GoblinSpearTracks.Bounce));
            EditorUtility.SetDirty(presentation);
            AssetDatabase.SaveAssetIfDirty(presentation);
        }

        private static StrikeAnimation LoadOrCreatePose(CombatActionDefinition action, Func<PoseTrack> recipe)
        {
            string posePath = ANIMATIONS_FOLDER + action.name + ASSET_EXTENSION;
            StrikeAnimation pose = AssetDatabase.LoadAssetAtPath<StrikeAnimation>(posePath);

            if (pose != null)
                return pose;

            PoseTrack track = recipe();
            AssetDatabase.CreateAsset(track, TRACKS_FOLDER + action.name + ASSET_EXTENSION);
            pose = StrikeAnimation.Create(track).WithIsTwoHandedGrip();
            AssetDatabase.CreateAsset(pose, posePath);

            return pose;
        }
    }
}
