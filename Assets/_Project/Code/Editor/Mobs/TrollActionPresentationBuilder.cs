using System;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Scatter;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Content;
using _Project.Code.Editor.Vox;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.Movement;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    public sealed class TrollActionPresentationBuilder
    {
        public const string CLUB_VISUAL_PATH = "Assets/_Project/Settings/Creatures/Troll" + "/TrollClubVisual.asset";
        private const string STAGGER_SEAT_PATH = "Assets/_Project/Settings/Creatures/Troll" + "/TrollStaggerSeat.asset";
        private const string CLUB_MODEL_PATH = "Assets/_Project/Art/Weapons/Club.vox";
        private const string WEAPONS_PATH = "Assets/_Project/Settings/Combat/WeaponModels/WeaponVisualCatalog.asset";
        private const string STRIKE_POSE_PATH = "Assets/_Project/Settings/Combat/Animations/TrollOverheadStrike.asset";
        private const string STRIKE_TRACK_PATH = "Assets/_Project/Settings/Combat/Animations/Tracks/TrollOverheadStrike.asset";
        private const string ANIMATIONS_FOLDER = "Assets/_Project/Settings/Combat/Animations/";
        private const string TRACKS_FOLDER = ANIMATIONS_FOLDER + "Tracks/";
        private const string ASSET_EXTENSION = ".asset";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string MOVEMENT_PATH = "Assets/_Project/Settings/Movement/MovementSettings.asset";
        private const int SLAM_DEBRIS_CUBES = 36;
        private const float SLAM_DEBRIS_CUBE_SIZE = 0.15f;
        private const float SLAM_DEBRIS_SPREAD_RADIUS = 0.4f;
        private const float SLAM_DEBRIS_MIN_OUTWARD_SPEED = 1.5f;
        private const float SLAM_DEBRIS_MAX_OUTWARD_SPEED = 4.5f;
        private const float SLAM_DEBRIS_MIN_UP_SPEED = 2.5f;
        private const float SLAM_DEBRIS_MAX_UP_SPEED = 5.5f;
        private const float SLAM_DEBRIS_SECONDS = 2f;
        private const float SLAM_DEBRIS_SPREAD_SECONDS = 0.6f;
        private const float GRIP_REACH_SECONDS = 0.3f;
        private const float CLUB_OFF_HAND_GRIP = 0.3f;
        private const string TROLL_DEPENDENCY = "troll art dependency";

        private readonly Vector3 _slamDebrisOffset = new Vector3(0f, -1.1f, 3.3f);
        private readonly Vector3 _clubGuardHand = new Vector3(0.55f, 1.3f, 0.55f);
        private readonly Vector3 _clubGuardDirection = new Vector3(0.14f, 0.42f, -0.9f);
        private readonly Vector3 _gripReachArc = new Vector3(-0.6f, 0.25f, 0.9f);
        private readonly Vector3 _tornadoGripReachArc = new Vector3(0f, 0.35f, 1.2f);
        private readonly Vector3 _clubGripVoxels = new Vector3(7f, 16f, 7f);
        private readonly ActionLeap _actionLeap = new ActionLeap();
        private readonly ContentAssetStore _contentAssetStore = new ContentAssetStore();
        private readonly StrikeAnimationFactory _strikeAnimationFactory = new StrikeAnimationFactory();
        private readonly TrollMoveTracks _trollMoveTracks = new TrollMoveTracks();
        private readonly TrollRoarTrack _trollRoarTrack = new TrollRoarTrack();
        private readonly TrollStrikeTrack _trollStrikeTrack = new TrollStrikeTrack();
        private readonly TrollThrowTracks _trollThrowTracks = new TrollThrowTracks();
        public void ApplyStaggerSeat(BodyAnimationSettings body)
        {
            PoseTrack seat = AssetDatabase.LoadAssetAtPath<PoseTrack>(STAGGER_SEAT_PATH);

            if (seat == null)
            {
                seat = _trollMoveTracks.StaggerSeat();
                AssetDatabase.CreateAsset(seat, STAGGER_SEAT_PATH);
            }

            SerializedObject settings = new SerializedObject(body);
            settings.FindProperty(BodyAnimationSettings.STAGGER_POSE_FIELD + "." + CharacterStaggerPoseSettings.SEAT_FIELD).objectReferenceValue = seat;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(body);
            AssetDatabase.SaveAssetIfDirty(body);
        }

        public MobWeaponVisual CreateClubVisual(CreatureWeaponDefinition club)
        {
            ImportClubModel();
            WeaponVisualCatalog weapons = _contentAssetStore.LoadRequired<WeaponVisualCatalog>(WEAPONS_PATH, TROLL_DEPENDENCY);

            if (weapons.TryGetWeapon(club.Id, out WeaponVisual _) == false)
            {
                weapons.ApplyWeaponForAuthoring(ClubModelOf(club));
                EditorUtility.SetDirty(weapons);
                AssetDatabase.SaveAssetIfDirty(weapons);
            }

            MobWeaponVisual visual = _contentAssetStore.LoadOrCreate<MobWeaponVisual>(CLUB_VISUAL_PATH);
            visual.ApplyForAuthoring(weapons, club);
            EditorUtility.SetDirty(visual);
            AssetDatabase.SaveAssetIfDirty(visual);

            return visual;
        }

        public void CreateStrikePose(CombatActionDefinition strike)
        {
            StrikeAnimation pose = AssetDatabase.LoadAssetAtPath<StrikeAnimation>(STRIKE_POSE_PATH);

            if (pose == null)
            {
                PoseTrack track = _trollStrikeTrack.Create();
                AssetDatabase.CreateAsset(track, STRIKE_TRACK_PATH);
                pose = _strikeAnimationFactory.Create(track).WithIsTwoHandedGrip().WithGripReach(GRIP_REACH_SECONDS, _gripReachArc);
                AssetDatabase.CreateAsset(pose, STRIKE_POSE_PATH);
            }

            ActionPresentationCatalog presentation = _contentAssetStore.LoadRequired<ActionPresentationCatalog>(PRESENTATION_PATH, TROLL_DEPENDENCY);
            presentation.ApplyPoseForAuthoring(strike, pose);

            if (presentation.TryGetPresentation(strike, out ActionPresentation entry) && entry.Visuals.Count == 0)
                entry.WithVisuals(SlamDebris());

            EditorUtility.SetDirty(presentation);
            AssetDatabase.SaveAssetIfDirty(presentation);
        }

        public void CreateMovePoses(CombatActionDefinition sweep, CombatActionDefinition flop, CombatActionDefinition tornado, CombatActionDefinition longTornado)
        {
            ActionPresentationCatalog presentation = _contentAssetStore.LoadRequired<ActionPresentationCatalog>(PRESENTATION_PATH, TROLL_DEPENDENCY);
            presentation.ApplyPoseForAuthoring(sweep, LoadOrCreatePose(sweep, _trollMoveTracks.Sweep, true));
            presentation.ApplyPoseForAuthoring(flop, LoadOrCreatePose(flop, () => _trollMoveTracks.BellyFlop(LaunchShareOf(flop)), false));
            presentation.ApplyStrikeMarkerForAuthoring(flop);
            presentation.ApplyPoseForAuthoring(tornado, TornadoGrip(LoadOrCreatePose(tornado, () => _trollMoveTracks.Tornado(true), true)));
            presentation.ApplyPoseForAuthoring(longTornado, TornadoGrip(LoadOrCreatePose(longTornado, () => _trollMoveTracks.Tornado(false), true)));
            EditorUtility.SetDirty(presentation);
            AssetDatabase.SaveAssetIfDirty(presentation);
        }

        public void CreateThrowPoses(CombatActionDefinition goblinThrow, CombatActionDefinition emptyHand)
        {
            ActionPresentationCatalog presentation = _contentAssetStore.LoadRequired<ActionPresentationCatalog>(PRESENTATION_PATH, TROLL_DEPENDENCY);
            presentation.ApplyPoseForAuthoring(goblinThrow, LoadOrCreatePose(goblinThrow, _trollThrowTracks.Throw, false));
            presentation.ApplyPoseForAuthoring(emptyHand, LoadOrCreatePose(emptyHand, _trollThrowTracks.EmptyHand, false));
            EditorUtility.SetDirty(presentation);
            AssetDatabase.SaveAssetIfDirty(presentation);
        }

        public void CreateRoarPose(CombatActionDefinition roar)
        {
            ActionPresentationCatalog presentation = _contentAssetStore.LoadRequired<ActionPresentationCatalog>(PRESENTATION_PATH, TROLL_DEPENDENCY);
            presentation.ApplyPoseForAuthoring(roar, LoadOrCreatePose(roar, _trollRoarTrack.Create, false));
            EditorUtility.SetDirty(presentation);
            AssetDatabase.SaveAssetIfDirty(presentation);
        }

        private float LaunchShareOf(CombatActionDefinition flop)
        {
            MovementSettings movement = _contentAssetStore.LoadRequired<MovementSettings>(MOVEMENT_PATH, TROLL_DEPENDENCY);
            uint launchTick = _actionLeap.LaunchTickOf(0u, flop, movement.Gravity);

            return launchTick / (float)flop.WindupTicks;
        }

        private StrikeAnimation TornadoGrip(StrikeAnimation pose)
        {
            pose.WithOneHandedPhases(_trollMoveTracks.TornadoOneHandedPhases).WithGripReach(GRIP_REACH_SECONDS, _tornadoGripReachArc);
            EditorUtility.SetDirty(pose);
            AssetDatabase.SaveAssetIfDirty(pose);

            return pose;
        }

        private StrikeAnimation LoadOrCreatePose(CombatActionDefinition action, Func<PoseTrack> recipe, bool isTwoHanded)
        {
            string posePath = ANIMATIONS_FOLDER + action.name + ASSET_EXTENSION;
            StrikeAnimation pose = AssetDatabase.LoadAssetAtPath<StrikeAnimation>(posePath);

            if (pose != null)
                return pose;

            PoseTrack track = recipe();
            AssetDatabase.CreateAsset(track, TRACKS_FOLDER + action.name + ASSET_EXTENSION);
            pose = _strikeAnimationFactory.Create(track);

            if (isTwoHanded)
                pose = pose.WithIsTwoHandedGrip().WithGripReach(GRIP_REACH_SECONDS, _gripReachArc);

            AssetDatabase.CreateAsset(pose, posePath);

            return pose;
        }

        private ActionVisualInstructionData SlamDebris()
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

        private WeaponVisual ClubModelOf(CreatureWeaponDefinition club)
        {
            Mesh mesh = _contentAssetStore.LoadRequired<Mesh>(CLUB_MODEL_PATH, "club model: python Tools/Vox/build_weapon_models.py");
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

        private void ImportClubModel()
        {
            AssetDatabase.ImportAsset(CLUB_MODEL_PATH);
            VoxImporter importer = AssetImporter.GetAtPath(CLUB_MODEL_PATH) as VoxImporter;

            if (importer == null)
                throw new InvalidOperationException("Missing model " + CLUB_MODEL_PATH + ": first run python Tools/Vox/build_weapon_models.py.");

            bool hasChanged = importer.ApplyForAuthoring(VoxDetail.Double, VoxPivot.Custom, _clubGripVoxels);

            if (hasChanged == false)
                return;

            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
        }
    }
}
