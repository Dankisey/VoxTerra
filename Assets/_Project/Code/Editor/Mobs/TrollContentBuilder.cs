using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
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
    public sealed class TrollContentBuilder
    {
        public const float MODEL_SCALE = 2f;

        public const string SPECIES_PATH = SETTINGS_FOLDER + "/Troll.asset";
        public const string CLUB_VISUAL_PATH = TrollActionPresentationBuilder.CLUB_VISUAL_PATH;

        private const string SETTINGS_FOLDER = "Assets/_Project/Settings/Creatures/Troll";
        private const string PARTS_FOLDER = "Assets/_Project/Art/Parts/Troll";
        private const string RIG_MODEL_PATH = "Assets/_Project/Art/Rigs/TrollRig.fbx";
        private const string RIG_PREFAB_PATH = "Assets/_Project/Art/Rigs/TrollRig.prefab";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/TrollRig.asset";
        private const string RIG_CATALOG_PATH = "Assets/_Project/Settings/Characters/Rigs/CreatureRigCatalog.asset";
        private const string PLAYER_ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const string ANIMATION_PATH = SETTINGS_FOLDER + "/TrollAnimationSettings.asset";
        private const string LEGS_PATH = SETTINGS_FOLDER + "/TrollLegAnimationSettings.asset";
        private const string ARMS_PATH = SETTINGS_FOLDER + "/TrollArmAnimationSettings.asset";
        private const string BODY_PATH = SETTINGS_FOLDER + "/TrollBodyAnimationSettings.asset";
        private const string TROLL_DEPENDENCY = "troll art dependency";

        private const string SPECIES_NAME = "Troll";
        private const string RIG_NAME = "Troll";
        private const byte RIG_ID = 5;

        private const float BODY_FRONT = 1.05f;
        private const float BODY_BACK = -0.95f;
        private const float BODY_HALF_WIDTH = 1.25f;

        private const string WALK_NAME = "Walk";
        private const float WALK_SWING_SHARE = 0.4f;
        private const float GAIT_SWITCH_MARGIN = 0.3f;

        private const float HEALTH_BAR_SCALE = 1.6f;
        private readonly ContentAssetStore _contentAssetStore = new ContentAssetStore();
        private readonly CreatureArtAssets _creatureArtAssets = new CreatureArtAssets();
        private readonly TrollActionPresentationBuilder _trollActionPresentationBuilder = new TrollActionPresentationBuilder();
        private readonly TrollGaitSettings _trollGaitSettings = new TrollGaitSettings();
        private readonly TrollVoxelParts _trollVoxelParts = new TrollVoxelParts();
        public CreatureSpecies Create()
        {
            _creatureArtAssets.ImportRigModel(RIG_MODEL_PATH, "Tools/Blender/build_troll_rig.py");
            _contentAssetStore.EnsureFolder(PARTS_FOLDER);
            _contentAssetStore.EnsureFolder(SETTINGS_FOLDER);

            CreatureRigDefinition rig = BuildRig();
            GameObject source = _contentAssetStore.LoadRequired<GameObject>(RIG_MODEL_PATH, TROLL_DEPENDENCY);
            GameObject model = _creatureArtAssets.SaveScaledRig(source, RIG_PREFAB_PATH, "TrollRig", MODEL_SCALE);
            Mesh hand = SaveMesh(_trollVoxelParts.Hand(), "Hand");
            Mesh foot = SaveMesh(_trollVoxelParts.Foot(), "Foot");
            List<CreaturePart> parts = new List<CreaturePart>
            {
                new CreaturePart("Head", CreatureBone.Head, SaveMesh(_trollVoxelParts.Head(), "Head"), Color.white),
                new CreaturePart("Jaw and tusks", CreatureBone.Jaw, SaveMesh(_trollVoxelParts.Jaw(), "Jaw"), Color.white),
                new CreaturePart("Torso and loincloth", CreatureBone.Hips, SaveMesh(_trollVoxelParts.Torso(), "Torso"), Color.white)
                    .WithBinding(CreaturePartBinding.FittedHumanoidTorso),
                new CreaturePart("Belly", CreatureBone.Belly, SaveMesh(_trollVoxelParts.Belly(), "Belly"), Color.white),
                new CreaturePart("Left hand", CreatureBone.LeftHand, hand, Color.white),
                new CreaturePart("Right hand", CreatureBone.RightHand, hand, Color.white),
                new CreaturePart("Left foot", CreatureBone.LeftFoot, foot, Color.white),
                new CreaturePart("Right foot", CreatureBone.RightFoot, foot, Color.white)
            };
            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);

            if (species == null)
            {
                species = ScriptableObject.CreateInstance<CreatureSpecies>();
                Gait walk = new Gait(WALK_NAME, 0f, WALK_SWING_SHARE, 1, 0f, 0.5f);
                species.ApplyMotionForAuthoring(LoadOrCreateAnimation(), new GaitSet(GAIT_SWITCH_MARGIN, walk));
                AssetDatabase.CreateAsset(species, SPECIES_PATH);
            }

            species.ApplyBodyForAuthoring(SPECIES_NAME, rig, model, parts, BODY_FRONT, BODY_BACK, BODY_HALF_WIDTH);
            EditorUtility.SetDirty(species);
            AssetDatabase.SaveAssetIfDirty(species);
            _trollActionPresentationBuilder.ApplyStaggerSeat(species.Animation.Body);

            return species;
        }

        public MobWeaponVisual CreateClubVisual(CreatureWeaponDefinition club)
        {
            return _trollActionPresentationBuilder.CreateClubVisual(club);
        }

        public void CreateStrikePose(CombatActionDefinition strike)
        {
            _trollActionPresentationBuilder.CreateStrikePose(strike);
        }

        public void CreateMovePoses(CombatActionDefinition sweep, CombatActionDefinition flop, CombatActionDefinition tornado, CombatActionDefinition longTornado)
        {
            _trollActionPresentationBuilder.CreateMovePoses(sweep, flop, tornado, longTornado);
        }

        public void CreateThrowPoses(CombatActionDefinition goblinThrow, CombatActionDefinition emptyHand)
        {
            _trollActionPresentationBuilder.CreateThrowPoses(goblinThrow, emptyHand);
        }

        public void CreateRoarPose(CombatActionDefinition roar)
        {
            _trollActionPresentationBuilder.CreateRoarPose(roar);
        }

        public MobHealthBarLook HealthBar => new MobHealthBarLook(HEALTH_BAR_SCALE, true);

        private CreatureRigDefinition BuildRig()
        {
            CreatureRigDefinition rig = _contentAssetStore.LoadOrCreate<CreatureRigDefinition>(RIG_PATH);
            rig.ApplyForAuthoring(RIG_ID, RIG_NAME, CreatureBone.Hips, RigSlots(), RigLimbs());
            EditorUtility.SetDirty(rig);

            CreatureRigCatalog catalog = _contentAssetStore.LoadRequired<CreatureRigCatalog>(RIG_CATALOG_PATH, "creature rig catalog");
            catalog.AddRigForAuthoring(rig);
            EditorUtility.SetDirty(catalog);

            return rig;
        }

        private List<CreatureRigSlot> RigSlots()
        {
            CreatureBone[] bones =
            {
                CreatureBone.Hips, CreatureBone.Spine, CreatureBone.Chest, CreatureBone.UpperChest, CreatureBone.Neck, CreatureBone.Head, CreatureBone.Jaw,
                CreatureBone.LeftShoulder, CreatureBone.LeftUpperArm, CreatureBone.LeftLowerArm, CreatureBone.LeftHand,
                CreatureBone.RightShoulder, CreatureBone.RightUpperArm, CreatureBone.RightLowerArm, CreatureBone.RightHand,
                CreatureBone.LeftUpperLeg, CreatureBone.LeftLowerLeg, CreatureBone.LeftFoot,
                CreatureBone.RightUpperLeg, CreatureBone.RightLowerLeg, CreatureBone.RightFoot,
                CreatureBone.WeaponSocket, CreatureBone.Belly
            };

            List<CreatureRigSlot> slots = new List<CreatureRigSlot>(bones.Length);

            foreach (CreatureBone bone in bones)
                slots.Add(new CreatureRigSlot(bone, bone.ToString()));

            return slots;
        }

        private List<CreatureLimb> RigLimbs()
        {
            return new List<CreatureLimb>
            {
                Limb("Left leg", CreatureLimbKind.Leg, CreatureBodySide.Left, CreatureBone.LeftUpperLeg, CreatureBone.LeftLowerLeg, CreatureBone.LeftFoot),
                Limb("Right leg", CreatureLimbKind.Leg, CreatureBodySide.Right, CreatureBone.RightUpperLeg, CreatureBone.RightLowerLeg, CreatureBone.RightFoot),
                Limb("Left arm", CreatureLimbKind.Arm, CreatureBodySide.Left, CreatureBone.LeftUpperArm, CreatureBone.LeftLowerArm, CreatureBone.LeftHand),
                Limb("Right arm", CreatureLimbKind.Arm, CreatureBodySide.Right, CreatureBone.RightUpperArm, CreatureBone.RightLowerArm, CreatureBone.RightHand)
            };
        }

        private CreatureLimb Limb(string name, CreatureLimbKind kind, CreatureBodySide side, params CreatureBone[] bones)
        {
            return new CreatureLimb(name, kind, side, bones);
        }

        private CharacterAnimationSettings LoadOrCreateAnimation()
        {
            CharacterAnimationSettings animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);

            if (animation != null)
                return animation;

            CharacterAnimationSettings player = _contentAssetStore.LoadRequired<CharacterAnimationSettings>(PLAYER_ANIMATION_PATH, TROLL_DEPENDENCY);
            LegAnimationSettings legs = _contentAssetStore.CopyOf(player.Legs, LEGS_PATH);
            ArmAnimationSettings arms = _contentAssetStore.CopyOf(player.Arms, ARMS_PATH);
            BodyAnimationSettings body = _contentAssetStore.CopyOf(player.Body, BODY_PATH);
            _trollGaitSettings.ApplyHeavyGait(legs, arms, body);

            animation = ScriptableObject.CreateInstance<CharacterAnimationSettings>();
            AssetDatabase.CreateAsset(animation, ANIMATION_PATH);

            SerializedObject serialized = new SerializedObject(animation);
            serialized.FindProperty(CharacterAnimationSettings.LEGS_FIELD).objectReferenceValue = legs;
            serialized.FindProperty(CharacterAnimationSettings.ARMS_FIELD).objectReferenceValue = arms;
            serialized.FindProperty(CharacterAnimationSettings.BODY_FIELD).objectReferenceValue = body;
            serialized.FindProperty(CharacterAnimationSettings.POSE_FIELD).objectReferenceValue = player.Pose;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(animation);
            AssetDatabase.SaveAssetIfDirty(animation);

            return animation;
        }

        private Mesh SaveMesh(Mesh built, string name)
        {
            return _creatureArtAssets.SaveMesh(built, PARTS_FOLDER + "/" + name + ".asset");
        }
    }
}
