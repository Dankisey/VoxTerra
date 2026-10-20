using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Content;
using _Project.Code.Editor.Creatures;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Definitions;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Создаёт только арт гоблина и ссылки на существующий уменьшенный лук; боевые настройки собирает MobContentMenu.</summary>
    public static class GoblinContentBuilder
    {
        public const float MODEL_SCALE = 0.72f;
        public const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Goblin/Goblin.asset";
        public const string BOW_VISUAL_PATH = "Assets/_Project/Settings/Creatures/Goblin/GoblinBowVisual.asset";

        private const string PARTS_FOLDER = "Assets/_Project/Art/Parts/Goblin";
        private const string GOBLIN_DEPENDENCY = "зависимость контента гоблина";
        private const string RIG_MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PREFAB_PATH = "Assets/_Project/Art/Rigs/GoblinRig.prefab";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        public const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const string CARRIED_TRACK_PATH = "Assets/_Project/Settings/Characters/Animation/Tracks/Carried.asset";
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
            CharacterAnimationSettings animation = ContentAssetStore.LoadRequired<CharacterAnimationSettings>(ANIMATION_PATH, GOBLIN_DEPENDENCY);

            return CreateWith(SPECIES_PATH, animation);
        }

        /// <summary>Тело гоблина в своём ассете со своими настройками анимации: виды гоблинов различаются походкой.</summary>
        /// <remarks>Настройки анимации ставятся только новому ассету тела; уже собранное их не меняет.</remarks>
        public static CreatureSpecies CreateWith(string speciesPath, CharacterAnimationSettings animation)
        {
            RequireDependencies();
            ContentAssetStore.EnsureFolder(PARTS_FOLDER);
            ContentAssetStore.EnsureFolder("Assets/_Project/Settings/Creatures/Goblin");
            CreatureRigDefinition rig = ContentAssetStore.LoadRequired<CreatureRigDefinition>(RIG_PATH, GOBLIN_DEPENDENCY);
            GameObject model = CreateRig();
            Mesh head = SaveMesh(GoblinVoxelParts.Head(), "Head");
            // Имя файла UpperTunic держит GUID ассета; в меш входит весь торс с нижней одеждой и шеей.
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
            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(speciesPath);

            if (species == null)
            {
                species = ScriptableObject.CreateInstance<CreatureSpecies>();
                Gait walk = new Gait("Walk", 0f, WALK_SWING_SHARE, 1, 0f, 0.5f);
                Gait run = new Gait("Run", RUN_MIN_SPEED, RUN_SWING_SHARE, 2, 0f, 0.5f);
                species.ApplyMotionForAuthoring(animation, new GaitSet(GAIT_SWITCH_MARGIN, walk, run));
                AssetDatabase.CreateAsset(species, speciesPath);
            }

            species.ApplyBodyForAuthoring("Goblin", rig, model, parts, BODY_FRONT, BODY_BACK, BODY_HALF_WIDTH);
            EditorUtility.SetDirty(species);
            AssetDatabase.SaveAssetIfDirty(species);
            ApplyCarriedTrack(animation);

            return species;
        }

        /// <summary>Вис и кувырок брошенного: дорожка в общих настройках тела гуманоида, гоблин делит их с игроком.</summary>
        /// <remarks>Создаётся один раз; подобранная в инспекторе не переписывается.</remarks>
        public static void ApplyCarriedTrack(CharacterAnimationSettings animation)
        {
            BodyAnimationSettings body = animation.Body;

            if (body.CarriedPose.Track != null)
                return;

            PoseTrack track = AssetDatabase.LoadAssetAtPath<PoseTrack>(CARRIED_TRACK_PATH);

            if (track == null)
            {
                track = GoblinCarriedTrack.Create();
                AssetDatabase.CreateAsset(track, CARRIED_TRACK_PATH);
            }

            body.CarriedPose.WithTrackForAuthoring(track);
            EditorUtility.SetDirty(body);
            AssetDatabase.SaveAssetIfDirty(body);
        }

        public static MobWeaponVisual CreateBowVisual(WeaponVisualCatalog weapons, BowWeaponDefinition bow)
        {
            RequireBowModel(weapons, bow);
            ContentAssetStore.EnsureFolder("Assets/_Project/Settings/Creatures/Goblin");
            MobWeaponVisual visual = AssetDatabase.LoadAssetAtPath<MobWeaponVisual>(BOW_VISUAL_PATH);

            if (visual == null)
            {
                visual = ScriptableObject.CreateInstance<MobWeaponVisual>();
                AssetDatabase.CreateAsset(visual, BOW_VISUAL_PATH);
            }

            visual.ApplyForAuthoring(weapons, bow);

            EditorUtility.SetDirty(visual);
            AssetDatabase.SaveAssetIfDirty(visual);

            return visual;
        }

        public static void RequireDependencies()
        {
            ContentAssetStore.LoadRequired<CreatureRigDefinition>(RIG_PATH, GOBLIN_DEPENDENCY);
            ContentAssetStore.LoadRequired<CharacterAnimationSettings>(ANIMATION_PATH, GOBLIN_DEPENDENCY);
            ContentAssetStore.LoadRequired<GameObject>(RIG_MODEL_PATH, GOBLIN_DEPENDENCY);
        }

        public static void RequireBowModel(WeaponVisualCatalog weapons, BowWeaponDefinition bow)
        {
            bool hasModel = weapons != null && bow != null && weapons.TryGetWeapon(bow.Id, out WeaponVisual _);

            if (hasModel == false)
                throw new InvalidOperationException("Goblin bow needs an existing bow weapon and its model in WeaponVisualCatalog.");
        }

        private static GameObject CreateRig()
        {
            GameObject source = ContentAssetStore.LoadRequired<GameObject>(RIG_MODEL_PATH, GOBLIN_DEPENDENCY);

            return CreatureArtAssets.SaveScaledRig(source, RIG_PREFAB_PATH, "GoblinRig", MODEL_SCALE);
        }

        private static Mesh SaveMesh(Mesh built, string name)
        {
            return CreatureArtAssets.SaveMesh(built, PARTS_FOLDER + "/" + name + ".asset");
        }
    }
}
