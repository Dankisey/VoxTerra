using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Переносит движения ударов из прежнего формата в дорожки поз и подключает их к ударам.</summary>
    /// <remarks>
    /// Статика — вход MenuItem. Голова удара следит за взглядом, а ключ добавляет встречный наклон; стопа пинка
    /// стоит в шаге: курс и длину ноги ей даёт шагатель, вторая стопа держит вес.
    /// </remarks>
    public static class StrikeTrackConverter
    {
        private const string ANIMATIONS_FOLDER = "Assets/_Project/Settings/Combat/Animations";
        private const string TRACKS_FOLDER_NAME = "Tracks";
        private const string TRACKS_FOLDER = ANIMATIONS_FOLDER + "/" + TRACKS_FOLDER_NAME;
        private const string TRACK_FIELD = "_track";
        private const string ASSET_EXTENSION = ".asset";

        [MenuItem("CubePG/Poses/Move Strike Animations To Tracks")]
        public static void MoveAll()
        {
            if (AssetDatabase.IsValidFolder(TRACKS_FOLDER) == false)
                AssetDatabase.CreateFolder(ANIMATIONS_FOLDER, TRACKS_FOLDER_NAME);

            string[] guids = AssetDatabase.FindAssets("t:" + nameof(StrikeAnimation), new[] { ANIMATIONS_FOLDER });

            foreach (string guid in guids)
            {
                StrikeAnimation strike = AssetDatabase.LoadAssetAtPath<StrikeAnimation>(AssetDatabase.GUIDToAssetPath(guid));
                bool hasMotion = strike.Motion != null && strike.Motion.IsFilled;

                if (hasMotion == false)
                {
                    Debug.LogError($"{strike.name}: no strike motion to move into a track");

                    continue;
                }

                PoseTrack track = SaveTrack(strike.name, TrackOf(strike.Motion));
                LinkTrack(strike, track);
                Debug.Log($"[StrikeTrack] {strike.name} -> {AssetDatabase.GetAssetPath(track)}");
            }

            AssetDatabase.SaveAssets();
        }

        public static PoseTrack TrackOf(StrikeMotionData motion)
        {
            return PoseTrack.Create(
                PhaseOf("Windup", motion.Windup, motion),
                PhaseOf("Active", motion.Active, motion),
                PhaseOf("Recovery", motion.Recovery, motion),
                PhaseOf("Finish", motion.Finish, motion)
            );
        }

        private static PoseTrackPhase PhaseOf(string name, StrikePhaseMotion phase, StrikeMotionData motion)
        {
            StrikePose from = phase.From;
            StrikePose to = phase.To;
            List<PosePartMotion> parts = new List<PosePartMotion>
            {
                PosePartMotion.Between(PosePart.WeaponHand, WeaponHandKeyOf(from), WeaponHandKeyOf(to))
                    .WithArc(phase.HandArc)
                    .WithTipArc(phase.TipArc),
                PosePartMotion.Between(PosePart.Torso, TorsoKeyOf(from), TorsoKeyOf(to)),
                PosePartMotion.Between(PosePart.Head, HeadKeyOf(from), HeadKeyOf(to)).WithSpace(PoseSpace.Look)
            };

            if (motion.UsesOffHand)
            {
                parts.Add(
                    PosePartMotion.Between(PosePart.FreeHand, PosePartKey.At(from.OffHand), PosePartKey.At(to.OffHand))
                        .WithArc(phase.OffHandArc)
                );
            }

            bool hasDrivenFoot = motion.FootSide != StrikeFootSide.None;

            if (hasDrivenFoot)
            {
                PosePart foot = motion.FootSide == StrikeFootSide.Left ? PosePart.LeftFoot : PosePart.RightFoot;
                PosePartKey footFrom = PosePartKey.At(phase.FootFrom).WithLean(phase.FootPitchFromDegrees);
                PosePartKey footTo = PosePartKey.At(phase.FootTo).WithLean(phase.FootPitchToDegrees);

                parts.Add(
                    PosePartMotion.Between(foot, footFrom, footTo)
                        .WithArc(phase.FootArc)
                        .WithReachLimit()
                        .WithWalkerStance()
                );
            }

            return PoseTrackPhase.Create(name, parts.ToArray())
                .WithEase(phase.Ease)
                .WithHoldShare(phase.HoldShare);
        }

        private static PosePartKey WeaponHandKeyOf(StrikePose pose)
        {
            return PosePartKey.At(pose.Hand).WithWeapon(pose.BladeDirection, pose.BladeRollDegrees);
        }

        private static PosePartKey TorsoKeyOf(StrikePose pose)
        {
            return PosePartKey.At(Vector3.zero).WithLean(pose.LeanDegrees).WithTwist(pose.TwistDegrees);
        }

        private static PosePartKey HeadKeyOf(StrikePose pose)
        {
            return PosePartKey.At(Vector3.zero).WithLean(pose.HeadPitchDegrees);
        }

        /// <remarks>Дорожка уже есть — её содержимое заменяется, а ссылки на неё остаются целыми.</remarks>
        private static PoseTrack SaveTrack(string name, PoseTrack track)
        {
            string path = TRACKS_FOLDER + "/" + name + ASSET_EXTENSION;
            PoseTrack existing = AssetDatabase.LoadAssetAtPath<PoseTrack>(path);

            if (existing == null)
            {
                AssetDatabase.CreateAsset(track, path);

                return track;
            }

            EditorUtility.CopySerialized(track, existing);
            existing.name = name;
            Object.DestroyImmediate(track);
            EditorUtility.SetDirty(existing);

            return existing;
        }

        private static void LinkTrack(StrikeAnimation strike, PoseTrack track)
        {
            SerializedObject serialized = new SerializedObject(strike);
            serialized.FindProperty(TRACK_FIELD).objectReferenceValue = track;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
