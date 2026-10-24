using System;
using System.Collections.Generic;
using System.IO;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Combat;
using _Project.Code.Editor.Content;
using _Project.Code.Editor.Vox;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Mob;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Creatures
{
    public sealed class WerewolfContentMenu
    {
        private const string SETTINGS_ROOT = "Assets/_Project/Settings";
        private const string PARTS_FOLDER = "Assets/_Project/Art/Parts/Werewolf";
        private const string PARTS_TABLE_PATH = PARTS_FOLDER + "/WerewolfParts.json";
        private const string RIG_MODEL_PATH = "Assets/_Project/Art/Rigs/WerewolfRig.fbx";
        private const string RIG_PATH = SETTINGS_ROOT + "/Characters/Rigs/WerewolfRig.asset";
        private const string RIG_CATALOG_PATH = SETTINGS_ROOT + "/Characters/Rigs/CreatureRigCatalog.asset";
        private const string SPECIES_FOLDER = SETTINGS_ROOT + "/Creatures/Werewolf";
        private const string SPECIES_PATH = SPECIES_FOLDER + "/Werewolf.asset";
        private const string ANIMATION_PATH = SPECIES_FOLDER + "/WerewolfAnimationSettings.asset";
        private const string WOLF_BITE_PATH = SETTINGS_ROOT + "/Combat/Actions/WolfBite.asset";
        private const string BITE_POSE_PATH = SETTINGS_ROOT + "/Combat/Animations/WolfBite.asset";
        private const string PRESENTATION_CATALOG_PATH = SETTINGS_ROOT + "/Combat/ActionPresentationCatalog.asset";
        private const string WOLF_PATH = SETTINGS_ROOT + "/Mobs/Species/Wolf.asset";
        private const string MOB_VISUAL_CATALOG_PATH = SETTINGS_ROOT + "/Mobs/MobVisualCatalog.asset";

        private const string SPECIES_NAME = "Werewolf";
        private const string RIG_NAME = "Werewolf";
        private const byte RIG_ID = 4;

        private const float BODY_FRONT = 1.375f;

        private const float BODY_BACK = -0.75f;

        private const float BODY_HALF_WIDTH = 0.3125f;

        private const float EYE_GLOW = 2.5f;

        private const string TROT_NAME = "Trot";
        private const string BOUND_NAME = "Bound";
        private const float TROT_MIN_SPEED = 0f;
        private const float BOUND_MIN_SPEED = 3f;
        private const float GAIT_SWING_SHARE = 0.5f;
        private const int GAIT_MAX_LEGS_IN_AIR = 2;
        private const float BOUND_BODY_WAVE_DEGREES = 8f;
        private const float GAIT_SWITCH_MARGIN = 0.3f;

        private const float LIFT_AT_CYCLE_START = 0f;
        private const float LIFT_AT_CYCLE_MIDDLE = 0.5f;
        private readonly ContentAssetStore _contentAssetStore = new ContentAssetStore();
        private readonly ContentAuthoringGuard _contentAuthoringGuard = new ContentAuthoringGuard();
        private readonly CreatureArtAssets _creatureArtAssets = new CreatureArtAssets();
        [MenuItem("VoxTerra/Creatures/Build Werewolf Content")]
        public static void Build()
        {
            new WerewolfContentMenu().RunBuild();
        }

        public void RunBuild()
        {
            _contentAuthoringGuard.RequireCleanScene();

            ImportParts();
            _creatureArtAssets.ImportRigModel(RIG_MODEL_PATH, "Tools/Blender/build_werewolf_rig.py");

            CreatureRigDefinition rig = BuildRig();
            CreatureSpecies werewolf = BuildSpecies(rig);

            BuildBitePose();
            LinkToTheWolf(werewolf);
            AssetDatabase.SaveAssets();

            Selection.activeObject = werewolf;
            Debug.Log("Werewolf content built: " + SPECIES_PATH + ", " + RIG_PATH + ", " + BITE_POSE_PATH + ".");
        }

        private void ImportParts()
        {
            AssetDatabase.ImportAsset(PARTS_FOLDER, ImportAssetOptions.ImportRecursive);

            foreach (WerewolfPartImport part in ReadPartsTable())
            {
                string path = PartPathOf(part.Name);
                VoxImporter importer = AssetImporter.GetAtPath(path) as VoxImporter;

                if (importer == null)
                    throw new InvalidOperationException("Missing part " + path + ": first run python Tools/Vox/build_werewolf_parts.py.");

                bool hasChanged = importer.ApplyForAuthoring(VoxDetail.Base, VoxPivot.Custom, part.Pivot);

                if (hasChanged == false)
                    continue;

                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
            }
        }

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
                CreatureBone.Hips, CreatureBone.Spine, CreatureBone.Chest, CreatureBone.Neck, CreatureBone.Head,
                CreatureBone.Jaw, CreatureBone.Tail,
                CreatureBone.LeftUpperLeg, CreatureBone.LeftLowerLeg, CreatureBone.LeftFoot,
                CreatureBone.RightUpperLeg, CreatureBone.RightLowerLeg, CreatureBone.RightFoot,
                CreatureBone.LeftFrontUpperLeg, CreatureBone.LeftFrontLowerLeg, CreatureBone.LeftFrontFoot,
                CreatureBone.RightFrontUpperLeg, CreatureBone.RightFrontLowerLeg, CreatureBone.RightFrontFoot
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
                Leg("Front left leg", CreatureBodySide.Left, CreatureBone.LeftFrontUpperLeg, CreatureBone.LeftFrontLowerLeg, CreatureBone.LeftFrontFoot),
                Leg("Front right leg", CreatureBodySide.Right, CreatureBone.RightFrontUpperLeg, CreatureBone.RightFrontLowerLeg, CreatureBone.RightFrontFoot),
                Leg("Hind left leg", CreatureBodySide.Left, CreatureBone.LeftUpperLeg, CreatureBone.LeftLowerLeg, CreatureBone.LeftFoot),
                Leg("Hind right leg", CreatureBodySide.Right, CreatureBone.RightUpperLeg, CreatureBone.RightLowerLeg, CreatureBone.RightFoot)
            };
        }

        private CreatureLimb Leg(string name, CreatureBodySide side, params CreatureBone[] bones)
        {
            return new CreatureLimb(name, CreatureLimbKind.Leg, side, bones);
        }

        private CreatureSpecies BuildSpecies(CreatureRigDefinition rig)
        {
            _contentAssetStore.EnsureFolder(SPECIES_FOLDER);

            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);

            if (species == null)
            {
                CharacterAnimationSettings animation = _contentAssetStore.LoadRequired<CharacterAnimationSettings>(ANIMATION_PATH, "werewolf leg settings");

                species = ScriptableObject.CreateInstance<CreatureSpecies>();
                species.ApplyMotionForAuthoring(animation, DefaultGaits());
                AssetDatabase.CreateAsset(species, SPECIES_PATH);
            }

            GameObject model = _contentAssetStore.LoadRequired<GameObject>(RIG_MODEL_PATH, "werewolf rig");

            species.ApplyBodyForAuthoring(SPECIES_NAME, rig, model, Parts(), BODY_FRONT, BODY_BACK, BODY_HALF_WIDTH);
            EditorUtility.SetDirty(species);

            return species;
        }

        private GaitSet DefaultGaits()
        {
            Gait trot = new Gait(TROT_NAME, TROT_MIN_SPEED, GAIT_SWING_SHARE, GAIT_MAX_LEGS_IN_AIR, LIFT_AT_CYCLE_START, LIFT_AT_CYCLE_MIDDLE, LIFT_AT_CYCLE_MIDDLE, LIFT_AT_CYCLE_START);
            Gait bound = new Gait(BOUND_NAME, BOUND_MIN_SPEED, GAIT_SWING_SHARE, GAIT_MAX_LEGS_IN_AIR, LIFT_AT_CYCLE_START, LIFT_AT_CYCLE_START, LIFT_AT_CYCLE_MIDDLE, LIFT_AT_CYCLE_MIDDLE)
                .WithBodyWaveDegrees(BOUND_BODY_WAVE_DEGREES);

            return new GaitSet(GAIT_SWITCH_MARGIN, trot, bound);
        }

        private List<CreaturePart> Parts()
        {
            Color glow = new Color(EYE_GLOW, EYE_GLOW, EYE_GLOW, 1f);
            Mesh foot = PartMesh("WerewolfFoot");

            return new List<CreaturePart>
            {
                new CreaturePart("Torso", CreatureBone.Spine, PartMesh("WerewolfTorso"), Color.white),
                new CreaturePart("Neck and mane", CreatureBone.Neck, PartMesh("WerewolfNeck"), Color.white),
                new CreaturePart("Head", CreatureBone.Head, PartMesh("WerewolfHead"), Color.white),
                new CreaturePart("Eyes", CreatureBone.Head, PartMesh("WerewolfEyes"), glow),
                new CreaturePart("Lower jaw", CreatureBone.Jaw, PartMesh("WerewolfJaw"), Color.white),
                new CreaturePart("Tail", CreatureBone.Tail, PartMesh("WerewolfTail"), Color.white),
                new CreaturePart("Front left foot", CreatureBone.LeftFrontFoot, foot, Color.white),
                new CreaturePart("Front right foot", CreatureBone.RightFrontFoot, foot, Color.white),
                new CreaturePart("Hind left foot", CreatureBone.LeftFoot, foot, Color.white),
                new CreaturePart("Hind right foot", CreatureBone.RightFoot, foot, Color.white)
            };
        }

        private void BuildBitePose()
        {
            CombatActionDefinition bite = _contentAssetStore.LoadRequired<CombatActionDefinition>(WOLF_BITE_PATH, "restore the bite combat asset and add it to CombatCatalog");
            CreatureBiteAnimation pose = _contentAssetStore.LoadOrCreate<CreatureBiteAnimation>(BITE_POSE_PATH);
            ActionPresentationCatalog presentation = _contentAssetStore.LoadRequired<ActionPresentationCatalog>(PRESENTATION_CATALOG_PATH, "action presentation catalog");

            presentation.ApplyPoseForAuthoring(bite, pose);
            EditorUtility.SetDirty(presentation);
        }

        private void LinkToTheWolf(CreatureSpecies werewolf)
        {
            MobSpeciesDefinition wolf = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(WOLF_PATH);
            MobVisualCatalog visuals = AssetDatabase.LoadAssetAtPath<MobVisualCatalog>(MOB_VISUAL_CATALOG_PATH);

            if (wolf == null || visuals == null)
            {
                Debug.Log("The wolf mob does not exist yet: VoxTerra > Mobs > Create Mob Content will assign its werewolf body.");

                return;
            }

            wolf.ApplyBodyForAuthoring(MobSpeciesDefinition.DEFAULT_RADIUS, MobSpeciesDefinition.DEFAULT_HEIGHT);
            visuals.ApplyVisualForAuthoring(wolf, werewolf);
            EditorUtility.SetDirty(wolf);
            EditorUtility.SetDirty(visuals);
        }

        private WerewolfPartImport[] ReadPartsTable()
        {
            if (File.Exists(PARTS_TABLE_PATH) == false)
                throw new InvalidOperationException("Missing table " + PARTS_TABLE_PATH + ": first run python Tools/Vox/build_werewolf_parts.py.");

            WerewolfPartImportTable table = JsonUtility.FromJson<WerewolfPartImportTable>(File.ReadAllText(PARTS_TABLE_PATH));

            return table.Parts;
        }

        private Mesh PartMesh(string partName)
        {
            return _contentAssetStore.LoadRequired<Mesh>(PartPathOf(partName), "werewolf part");
        }

        private string PartPathOf(string partName)
        {
            return PARTS_FOLDER + "/" + partName + ".vox";
        }

        [Serializable]
        private sealed class WerewolfPartImport
        {
            [SerializeField] private string _name;
            [SerializeField] private Vector3 _pivot;

            public string Name => _name;
            public Vector3 Pivot => _pivot;
        }

        [Serializable]
        private sealed class WerewolfPartImportTable
        {
            [SerializeField] private WerewolfPartImport[] _parts;

            public WerewolfPartImport[] Parts => _parts;
        }
    }
}
