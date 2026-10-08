using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Создаёт только арт гоблина и ссылки на существующий уменьшенный лук; боевые настройки собирает MobContentMenu.</summary>
    public static class GoblinContentBuilder
    {
        public const float MODEL_SCALE = 0.72f;
        public const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Goblin/Goblin.asset";
        public const string BOW_VISUAL_PATH = "Assets/_Project/Settings/Creatures/Goblin/GoblinBowVisual.asset";

        private const string PARTS_FOLDER = "Assets/_Project/Art/Parts/Goblin";
        private const string RIG_MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PREFAB_PATH = "Assets/_Project/Art/Rigs/GoblinRig.prefab";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const float BODY_FRONT = 0.45f * MODEL_SCALE;
        private const float BODY_BACK = -0.3f * MODEL_SCALE;
        private const float BODY_HALF_WIDTH = 0.65f * MODEL_SCALE;
        private const float WALK_SWING_SHARE = 0.35f;
        private const float RUN_MIN_SPEED = 2.5f;
        private const float RUN_SWING_SHARE = 0.5f;
        private const float GAIT_SWITCH_MARGIN = 0.3f;

        /// <summary>Обновляет геометрию с сохранением GUID; уже настроенные походки не переписывает.</summary>
        public static CreatureSpecies Create()
        {
            RequireDependencies();
            EnsureFolder(PARTS_FOLDER);
            EnsureFolder("Assets/_Project/Settings/Creatures/Goblin");
            CreatureRigDefinition rig = Required<CreatureRigDefinition>(RIG_PATH);
            CharacterAnimationSettings animation = Required<CharacterAnimationSettings>(ANIMATION_PATH);
            GameObject model = CreateRig();
            Mesh head = SaveMesh(GoblinVoxelParts.Head(), "Head");
            // Сохраняем GUID бывшего верхнего торса; нижняя одежда и шея теперь входят в этот меш.
            Mesh torso = SaveMesh(GoblinVoxelParts.Torso(), "UpperTunic");
            Mesh hand = SaveMesh(GoblinVoxelParts.Hand(), "Hand");
            Mesh boot = SaveMesh(GoblinVoxelParts.Boot(), "Boot");
            List<CreaturePart> parts = new List<CreaturePart>
            {
                new CreaturePart("Head and ears", CreatureBone.Head, head, Color.white),
                new CreaturePart("Torso and belt", CreatureBone.Hips, torso, Color.white)
                    .WithBinding(CreaturePartBinding.FittedHumanoidTorso),
                new CreaturePart("Left hand", CreatureBone.LeftHand, hand, Color.white),
                new CreaturePart("Right hand", CreatureBone.RightHand, hand, Color.white),
                new CreaturePart("Left boot", CreatureBone.LeftFoot, boot, Color.white),
                new CreaturePart("Right boot", CreatureBone.RightFoot, boot, Color.white)
            };
            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);

            if (species == null)
            {
                species = ScriptableObject.CreateInstance<CreatureSpecies>();
                Gait walk = new Gait("Walk", 0f, WALK_SWING_SHARE, 1, 0f, 0.5f);
                Gait run = new Gait("Run", RUN_MIN_SPEED, RUN_SWING_SHARE, 2, 0f, 0.5f);
                species.ApplyMotionForAuthoring(animation, new GaitSet(GAIT_SWITCH_MARGIN, walk, run));
                AssetDatabase.CreateAsset(species, SPECIES_PATH);
            }

            species.ApplyBodyForAuthoring("Goblin", rig, model, parts, BODY_FRONT, BODY_BACK, BODY_HALF_WIDTH);
            EditorUtility.SetDirty(species);
            AssetDatabase.SaveAssetIfDirty(species);

            return species;
        }

        public static MobBowVisual CreateBowVisual(WeaponVisualCatalog weapons, BowWeaponDefinition bow)
        {
            RequireBowModel(weapons, bow);
            EnsureFolder("Assets/_Project/Settings/Creatures/Goblin");
            MobBowVisual visual = AssetDatabase.LoadAssetAtPath<MobBowVisual>(BOW_VISUAL_PATH);

            if (visual == null)
            {
                visual = ScriptableObject.CreateInstance<MobBowVisual>();
                AssetDatabase.CreateAsset(visual, BOW_VISUAL_PATH);
            }

            visual.ApplyForAuthoring(weapons, bow, MODEL_SCALE);

            EditorUtility.SetDirty(visual);
            AssetDatabase.SaveAssetIfDirty(visual);

            return visual;
        }

        public static void RequireDependencies()
        {
            Required<CreatureRigDefinition>(RIG_PATH);
            Required<CharacterAnimationSettings>(ANIMATION_PATH);
            Required<GameObject>(RIG_MODEL_PATH);
        }

        public static void RequireBowModel(WeaponVisualCatalog weapons, BowWeaponDefinition bow)
        {
            bool hasModel = weapons != null && bow != null && weapons.TryGetWeapon(bow.Id, out WeaponVisual _);

            if (hasModel == false)
                throw new InvalidOperationException("Goblin bow needs an existing bow weapon and its model in WeaponVisualCatalog.");
        }

        private static GameObject CreateRig()
        {
            GameObject source = Required<GameObject>(RIG_MODEL_PATH);
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            GameObject instance = null;

            try
            {
                instance = (GameObject)PrefabUtility.InstantiatePrefab(source, previewScene);
                instance.name = "GoblinRig";
                instance.transform.localScale = Vector3.one * MODEL_SCALE;

                return PrefabUtility.SaveAsPrefabAsset(instance, RIG_PREFAB_PATH);
            }
            finally
            {
                if (instance != null)
                    Object.DestroyImmediate(instance);

                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static Mesh SaveMesh(Mesh built, string name)
        {
            string path = PARTS_FOLDER + "/" + name + ".asset";
            Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            if (saved == null)
            {
                AssetDatabase.CreateAsset(built, path);

                return built;
            }

            EditorUtility.CopySerialized(built, saved);
            Object.DestroyImmediate(built);
            EditorUtility.SetDirty(saved);
            AssetDatabase.SaveAssetIfDirty(saved);
            // CopySerialized не обновляет уже загруженную в видеокарту геометрию: без перезагрузки редактор рисует старый меш.
            Resources.UnloadAsset(saved);

            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }

        private static T Required<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);

            if (asset == null)
                throw new InvalidOperationException("Missing goblin content dependency: " + path);

            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
