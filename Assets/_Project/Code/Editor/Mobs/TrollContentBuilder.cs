using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Scatter;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Content;
using _Project.Code.Editor.Creatures;
using _Project.Code.Editor.Vox;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.Movement;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Mobs
{
    public static class TrollContentBuilder
    {
        public const float MODEL_SCALE = 2f;

        public const string SPECIES_PATH = SETTINGS_FOLDER + "/Troll.asset";
        public const string CLUB_VISUAL_PATH = SETTINGS_FOLDER + "/TrollClubVisual.asset";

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
        private const string MOVEMENT_PATH = "Assets/_Project/Settings/Movement/MovementSettings.asset";
        private const string STAGGER_SEAT_PATH = SETTINGS_FOLDER + "/TrollStaggerSeat.asset";
        private const string CLUB_MODEL_PATH = "Assets/_Project/Art/Weapons/Club.vox";
        private const string WEAPONS_PATH = "Assets/_Project/Settings/Combat/WeaponModels/WeaponVisualCatalog.asset";
        private const string STRIKE_POSE_PATH = "Assets/_Project/Settings/Combat/Animations/TrollOverheadStrike.asset";
        private const string STRIKE_TRACK_PATH = "Assets/_Project/Settings/Combat/Animations/Tracks/TrollOverheadStrike.asset";
        private const string ANIMATIONS_FOLDER = "Assets/_Project/Settings/Combat/Animations/";
        private const string TRACKS_FOLDER = ANIMATIONS_FOLDER + "Tracks/";
        private const string ASSET_EXTENSION = ".asset";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string TROLL_DEPENDENCY = "зависимость арта тролля";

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

        private const int SLAM_DEBRIS_CUBES = 36;
        private const float SLAM_DEBRIS_CUBE_SIZE = 0.15f;
        private const float SLAM_DEBRIS_SPREAD_RADIUS = 0.4f;
        private const float SLAM_DEBRIS_MIN_OUTWARD_SPEED = 1.5f;
        private const float SLAM_DEBRIS_MAX_OUTWARD_SPEED = 4.5f;
        private const float SLAM_DEBRIS_MIN_UP_SPEED = 2.5f;
        private const float SLAM_DEBRIS_MAX_UP_SPEED = 5.5f;
        private const float SLAM_DEBRIS_SECONDS = 2f;
        private const float SLAM_DEBRIS_SPREAD_SECONDS = 0.6f;

        private static readonly Vector3 _slamDebrisOffset = new Vector3(0f, -1.1f, 3.3f);

        private static readonly Vector3 _clubGuardHand = new Vector3(0.55f, 1.3f, 0.55f);
        private static readonly Vector3 _clubGuardDirection = new Vector3(0.14f, 0.42f, -0.9f);

        private const float GRIP_REACH_SECONDS = 0.3f;

        private static readonly Vector3 _gripReachArc = new Vector3(-0.6f, 0.25f, 0.9f);

        private static readonly Vector3 _tornadoGripReachArc = new Vector3(0f, 0.35f, 1.2f);

        private const float CLUB_OFF_HAND_GRIP = 0.3f;

        private static readonly Vector3 _clubGripVoxels = new Vector3(7f, 16f, 7f);

        public static CreatureSpecies Create()
        {
            CreatureArtAssets.ImportRigModel(RIG_MODEL_PATH, "Tools/Blender/build_troll_rig.py");
            ContentAssetStore.EnsureFolder(PARTS_FOLDER);
            ContentAssetStore.EnsureFolder(SETTINGS_FOLDER);

            CreatureRigDefinition rig = BuildRig();
            GameObject source = ContentAssetStore.LoadRequired<GameObject>(RIG_MODEL_PATH, TROLL_DEPENDENCY);
            GameObject model = CreatureArtAssets.SaveScaledRig(source, RIG_PREFAB_PATH, "TrollRig", MODEL_SCALE);
            Mesh hand = SaveMesh(TrollVoxelParts.Hand(), "Hand");
            Mesh foot = SaveMesh(TrollVoxelParts.Foot(), "Foot");
            List<CreaturePart> parts = new List<CreaturePart>
            {
                new CreaturePart("Head", CreatureBone.Head, SaveMesh(TrollVoxelParts.Head(), "Head"), Color.white),
                new CreaturePart("Jaw and tusks", CreatureBone.Jaw, SaveMesh(TrollVoxelParts.Jaw(), "Jaw"), Color.white),
                new CreaturePart("Torso and loincloth", CreatureBone.Hips, SaveMesh(TrollVoxelParts.Torso(), "Torso"), Color.white)
                    .WithBinding(CreaturePartBinding.FittedHumanoidTorso),
                new CreaturePart("Belly", CreatureBone.Belly, SaveMesh(TrollVoxelParts.Belly(), "Belly"), Color.white),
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
            UseOwnStaggerSeat(species.Animation.Body);

            return species;
        }

        private static void UseOwnStaggerSeat(BodyAnimationSettings body)
        {
            PoseTrack seat = AssetDatabase.LoadAssetAtPath<PoseTrack>(STAGGER_SEAT_PATH);

            if (seat == null)
            {
                seat = TrollMoveTracks.StaggerSeat();
                AssetDatabase.CreateAsset(seat, STAGGER_SEAT_PATH);
            }

            SerializedObject settings = new SerializedObject(body);
            settings.FindProperty("_staggerPose._seat").objectReferenceValue = seat;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(body);
            AssetDatabase.SaveAssetIfDirty(body);
        }

        public static MobWeaponVisual CreateClubVisual(CreatureWeaponDefinition club)
        {
            ImportClubModel();
            WeaponVisualCatalog weapons = ContentAssetStore.LoadRequired<WeaponVisualCatalog>(WEAPONS_PATH, TROLL_DEPENDENCY);

            if (weapons.TryGetWeapon(club.Id, out WeaponVisual _) == false)
            {
                weapons.ApplyWeaponForAuthoring(ClubModelOf(club));
                EditorUtility.SetDirty(weapons);
                AssetDatabase.SaveAssetIfDirty(weapons);
            }

            MobWeaponVisual visual = ContentAssetStore.LoadOrCreate<MobWeaponVisual>(CLUB_VISUAL_PATH);
            visual.ApplyForAuthoring(weapons, club);
            EditorUtility.SetDirty(visual);
            AssetDatabase.SaveAssetIfDirty(visual);

            return visual;
        }

        public static void CreateStrikePose(CombatActionDefinition strike)
        {
            StrikeAnimation pose = AssetDatabase.LoadAssetAtPath<StrikeAnimation>(STRIKE_POSE_PATH);

            if (pose == null)
            {
                PoseTrack track = TrollStrikeTrack.Create();
                AssetDatabase.CreateAsset(track, STRIKE_TRACK_PATH);
                pose = StrikeAnimation.Create(track).WithIsTwoHandedGrip().WithGripReach(GRIP_REACH_SECONDS, _gripReachArc);
                AssetDatabase.CreateAsset(pose, STRIKE_POSE_PATH);
            }

            ActionPresentationCatalog presentation = ContentAssetStore.LoadRequired<ActionPresentationCatalog>(PRESENTATION_PATH, TROLL_DEPENDENCY);
            presentation.ApplyPoseForAuthoring(strike, pose);

            if (presentation.TryGetPresentation(strike, out ActionPresentation entry) && entry.Visuals.Count == 0)
                entry.WithVisuals(SlamDebris());

            EditorUtility.SetDirty(presentation);
            AssetDatabase.SaveAssetIfDirty(presentation);
        }

        public static void CreateMovePoses(CombatActionDefinition sweep, CombatActionDefinition flop, CombatActionDefinition tornado, CombatActionDefinition longTornado)
        {
            ActionPresentationCatalog presentation = ContentAssetStore.LoadRequired<ActionPresentationCatalog>(PRESENTATION_PATH, TROLL_DEPENDENCY);
            presentation.ApplyPoseForAuthoring(sweep, LoadOrCreatePose(sweep, TrollMoveTracks.Sweep, true));
            presentation.ApplyPoseForAuthoring(flop, LoadOrCreatePose(flop, () => TrollMoveTracks.BellyFlop(LaunchShareOf(flop)), false));
            presentation.ApplyStrikeMarkerForAuthoring(flop);
            presentation.ApplyPoseForAuthoring(tornado, TornadoGrip(LoadOrCreatePose(tornado, () => TrollMoveTracks.Tornado(true), true)));
            presentation.ApplyPoseForAuthoring(longTornado, TornadoGrip(LoadOrCreatePose(longTornado, () => TrollMoveTracks.Tornado(false), true)));
            EditorUtility.SetDirty(presentation);
            AssetDatabase.SaveAssetIfDirty(presentation);
        }

        public static void CreateThrowPoses(CombatActionDefinition goblinThrow, CombatActionDefinition emptyHand)
        {
            ActionPresentationCatalog presentation = ContentAssetStore.LoadRequired<ActionPresentationCatalog>(PRESENTATION_PATH, TROLL_DEPENDENCY);
            presentation.ApplyPoseForAuthoring(goblinThrow, LoadOrCreatePose(goblinThrow, TrollThrowTracks.Throw, false));
            presentation.ApplyPoseForAuthoring(emptyHand, LoadOrCreatePose(emptyHand, TrollThrowTracks.EmptyHand, false));
            EditorUtility.SetDirty(presentation);
            AssetDatabase.SaveAssetIfDirty(presentation);
        }

        public static void CreateRoarPose(CombatActionDefinition roar)
        {
            ActionPresentationCatalog presentation = ContentAssetStore.LoadRequired<ActionPresentationCatalog>(PRESENTATION_PATH, TROLL_DEPENDENCY);
            presentation.ApplyPoseForAuthoring(roar, LoadOrCreatePose(roar, TrollRoarTrack.Create, false));
            EditorUtility.SetDirty(presentation);
            AssetDatabase.SaveAssetIfDirty(presentation);
        }

        private static float LaunchShareOf(CombatActionDefinition flop)
        {
            MovementSettings movement = ContentAssetStore.LoadRequired<MovementSettings>(MOVEMENT_PATH, TROLL_DEPENDENCY);
            uint launchTick = ActionLeap.LaunchTickOf(0u, flop, movement.Gravity);

            return launchTick / (float)flop.WindupTicks;
        }

        private static StrikeAnimation TornadoGrip(StrikeAnimation pose)
        {
            pose.WithOneHandedPhases(TrollMoveTracks.TornadoOneHandedPhases).WithGripReach(GRIP_REACH_SECONDS, _tornadoGripReachArc);
            EditorUtility.SetDirty(pose);
            AssetDatabase.SaveAssetIfDirty(pose);

            return pose;
        }

        private static StrikeAnimation LoadOrCreatePose(CombatActionDefinition action, Func<PoseTrack> recipe, bool isTwoHanded)
        {
            string posePath = ANIMATIONS_FOLDER + action.name + ASSET_EXTENSION;
            StrikeAnimation pose = AssetDatabase.LoadAssetAtPath<StrikeAnimation>(posePath);

            if (pose != null)
                return pose;

            PoseTrack track = recipe();
            AssetDatabase.CreateAsset(track, TRACKS_FOLDER + action.name + ASSET_EXTENSION);
            pose = StrikeAnimation.Create(track);

            if (isTwoHanded)
                pose = pose.WithIsTwoHandedGrip().WithGripReach(GRIP_REACH_SECONDS, _gripReachArc);

            AssetDatabase.CreateAsset(pose, posePath);

            return pose;
        }

        private static ActionVisualInstructionData SlamDebris()
        {
            ActionVisualPoint clubEnd = new ActionVisualPoint(CreatureBone.RightHand, _slamDebrisOffset);
            VoxelScatterMotion motion = new VoxelScatterMotion()
                .WithOutwardSpeed(SLAM_DEBRIS_MIN_OUTWARD_SPEED, SLAM_DEBRIS_MAX_OUTWARD_SPEED)
                .WithUpSpeed(SLAM_DEBRIS_MIN_UP_SPEED, SLAM_DEBRIS_MAX_UP_SPEED)
                .WithLifetimeSeconds(SLAM_DEBRIS_SECONDS, SLAM_DEBRIS_SPREAD_SECONDS);
            GroundScatterActionVisualData debris = new GroundScatterActionVisualData(clubEnd, SLAM_DEBRIS_CUBES, SLAM_DEBRIS_CUBE_SIZE)
                .WithSpreadRadius(SLAM_DEBRIS_SPREAD_RADIUS)
                .WithMotion(motion);
            ActionTriggerData landing = new PhaseDelayActionTriggerData(ActionTriggerPhase.Recovery, 0);

            return new ActionVisualInstructionData(landing, debris);
        }

        public static MobHealthBarLook HealthBar => MobHealthBarLook.Create(HEALTH_BAR_SCALE, true);

        private static CreatureRigDefinition BuildRig()
        {
            CreatureRigDefinition rig = ContentAssetStore.LoadOrCreate<CreatureRigDefinition>(RIG_PATH);
            rig.ApplyForAuthoring(RIG_ID, RIG_NAME, CreatureBone.Hips, RigSlots(), RigLimbs());
            EditorUtility.SetDirty(rig);

            CreatureRigCatalog catalog = ContentAssetStore.LoadRequired<CreatureRigCatalog>(RIG_CATALOG_PATH, "каталог арматур существ");
            catalog.AddRigForAuthoring(rig);
            EditorUtility.SetDirty(catalog);

            return rig;
        }

        private static List<CreatureRigSlot> RigSlots()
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

        private static List<CreatureLimb> RigLimbs()
        {
            return new List<CreatureLimb>
            {
                Limb("Left leg", CreatureLimbKind.Leg, CreatureBodySide.Left, CreatureBone.LeftUpperLeg, CreatureBone.LeftLowerLeg, CreatureBone.LeftFoot),
                Limb("Right leg", CreatureLimbKind.Leg, CreatureBodySide.Right, CreatureBone.RightUpperLeg, CreatureBone.RightLowerLeg, CreatureBone.RightFoot),
                Limb("Left arm", CreatureLimbKind.Arm, CreatureBodySide.Left, CreatureBone.LeftUpperArm, CreatureBone.LeftLowerArm, CreatureBone.LeftHand),
                Limb("Right arm", CreatureLimbKind.Arm, CreatureBodySide.Right, CreatureBone.RightUpperArm, CreatureBone.RightLowerArm, CreatureBone.RightHand)
            };
        }

        private static CreatureLimb Limb(string name, CreatureLimbKind kind, CreatureBodySide side, params CreatureBone[] bones)
        {
            return new CreatureLimb(name, kind, side, bones);
        }

        private static CharacterAnimationSettings LoadOrCreateAnimation()
        {
            CharacterAnimationSettings animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);

            if (animation != null)
                return animation;

            CharacterAnimationSettings player = ContentAssetStore.LoadRequired<CharacterAnimationSettings>(PLAYER_ANIMATION_PATH, TROLL_DEPENDENCY);
            LegAnimationSettings legs = ContentAssetStore.CopyOf(player.Legs, LEGS_PATH);
            ArmAnimationSettings arms = ContentAssetStore.CopyOf(player.Arms, ARMS_PATH);
            BodyAnimationSettings body = ContentAssetStore.CopyOf(player.Body, BODY_PATH);
            TrollGaitSettings.ApplyHeavyGait(legs, arms, body);

            animation = ScriptableObject.CreateInstance<CharacterAnimationSettings>();
            AssetDatabase.CreateAsset(animation, ANIMATION_PATH);

            SerializedObject serialized = new SerializedObject(animation);
            serialized.FindProperty("_legs").objectReferenceValue = legs;
            serialized.FindProperty("_arms").objectReferenceValue = arms;
            serialized.FindProperty("_body").objectReferenceValue = body;
            serialized.FindProperty("_pose").objectReferenceValue = player.Pose;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(animation);
            AssetDatabase.SaveAssetIfDirty(animation);

            return animation;
        }

        private static WeaponVisual ClubModelOf(CreatureWeaponDefinition club)
        {
            Mesh mesh = ContentAssetStore.LoadRequired<Mesh>(CLUB_MODEL_PATH, "модель дубины: python Tools/Vox/build_weapon_models.py");
            Vector3 rotation = Quaternion.FromToRotation(Vector3.up, _clubGuardDirection.normalized).eulerAngles;
            WeaponVisualPlacement inHand = new WeaponVisualPlacement(true, CreatureBone.RightHand, Vector3.zero, rotation);
            WeaponVisualPlacement putAway = new WeaponVisualPlacement(true, CreatureBone.RightHand, Vector3.zero, rotation);
            WeaponVisualPiece trunk = new WeaponVisualPiece("Club", mesh, inHand, putAway)
                .WithIsPosed()
                .WithOffHandGripDistance(CLUB_OFF_HAND_GRIP)
                .WithGuardHandLocalPosition(_clubGuardHand)
                .WithCalmHandLocalPosition(_clubGuardHand);

            return new WeaponVisual(club, "Troll club", trunk);
        }

        private static void ImportClubModel()
        {
            AssetDatabase.ImportAsset(CLUB_MODEL_PATH);
            VoxImporter importer = AssetImporter.GetAtPath(CLUB_MODEL_PATH) as VoxImporter;

            if (importer == null)
                throw new InvalidOperationException("Нет модели " + CLUB_MODEL_PATH + ": сначала python Tools/Vox/build_weapon_models.py.");

            bool hasChanged = importer.ApplyForAuthoring(VoxDetail.Double, VoxPivot.Custom, _clubGripVoxels);

            if (hasChanged == false)
                return;

            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
        }

        private static Mesh SaveMesh(Mesh built, string name)
        {
            return CreatureArtAssets.SaveMesh(built, PARTS_FOLDER + "/" + name + ".asset");
        }
    }
}
