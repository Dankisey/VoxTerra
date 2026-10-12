using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Переносит движения ударов и лука из прежнего формата в дорожки поз и подключает их к действиям.</summary>
    /// <remarks>
    /// Статика — вход MenuItem. Голова действия следит за взглядом, а ключ добавляет встречный наклон; стопа пинка
    /// стоит в шаге: курс и длину ноги ей даёт шагатель. Лук авторится горизонтальным и играется в пространстве
    /// прицела; у его оси дуга кончика равна дуге кисти — так ось смешивается прямо, как раньше.
    /// </remarks>
    public static class ActionTrackConverter
    {
        private const string ANIMATIONS_FOLDER = "Assets/_Project/Settings/Combat/Animations";
        private const string TRACKS_FOLDER_NAME = "Tracks";
        private const string TRACKS_FOLDER = ANIMATIONS_FOLDER + "/" + TRACKS_FOLDER_NAME;
        private const string TRACK_FIELD = "_track";
        private const string ASSET_EXTENSION = ".asset";

        [MenuItem("CubePG/Poses/Move Action Animations To Tracks")]
        public static void MoveAll()
        {
            if (AssetDatabase.IsValidFolder(TRACKS_FOLDER) == false)
                AssetDatabase.CreateFolder(ANIMATIONS_FOLDER, TRACKS_FOLDER_NAME);

            foreach (StrikeAnimation strike in AnimationsOf<StrikeAnimation>())
            {
                bool hasMotion = strike.Motion != null && strike.Motion.IsFilled;

                if (hasMotion)
                    MoveIntoTrack(strike, TrackOf(strike.Motion));
                else
                    Debug.LogError($"{strike.name}: no strike motion to move into a track");
            }

            foreach (BowAnimation bow in AnimationsOf<BowAnimation>())
            {
                bool hasMotion = bow.Motion != null && bow.Motion.IsFilled;

                if (hasMotion)
                    MoveIntoTrack(bow, TrackOf(bow.Motion));
                else
                    Debug.LogError($"{bow.name}: no bow motion to move into a track");
            }

            AssetDatabase.SaveAssets();
        }

        public static PoseTrack TrackOf(BowMotionData motion)
        {
            return PoseTrack.Create(
                PhaseOf("Draw", motion.Draw),
                PhaseOf("Hold", motion.Hold),
                PhaseOf("Release", motion.Release),
                PhaseOf("Recovery", motion.Recovery)
            );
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
                PosePartMotion.Between(
                    PosePart.Torso,
                    TorsoKeyOf(from.LeanDegrees, from.TwistDegrees),
                    TorsoKeyOf(to.LeanDegrees, to.TwistDegrees)
                ),
                PosePartMotion.Between(PosePart.Head, HeadKeyOf(from.HeadPitchDegrees), HeadKeyOf(to.HeadPitchDegrees))
                    .WithSpace(PoseSpace.Look)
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

        private static PoseTrackPhase PhaseOf(string name, BowPhaseMotion phase)
        {
            BowPose from = phase.From;
            BowPose to = phase.To;

            return PoseTrackPhase.Create(
                name,
                PosePartMotion.Between(PosePart.WeaponHand, BowHandKeyOf(from), BowHandKeyOf(to))
                    .WithSpace(PoseSpace.Aim)
                    .WithArc(phase.BowHandArc)
                    .WithTipArc(phase.BowHandArc),
                PosePartMotion.Between(PosePart.FreeHand, PosePartKey.At(from.StringHand), PosePartKey.At(to.StringHand))
                    .WithSpace(PoseSpace.Aim)
                    .WithArc(phase.StringHandArc),
                PosePartMotion.Between(PosePart.Torso, TorsoKeyOf(from.LeanDegrees, from.TwistDegrees), TorsoKeyOf(to.LeanDegrees, to.TwistDegrees))
                    .WithSpace(PoseSpace.Aim),
                PosePartMotion.Between(PosePart.Head, HeadKeyOf(from.HeadPitchDegrees), HeadKeyOf(to.HeadPitchDegrees))
                    .WithSpace(PoseSpace.Look)
            ).WithEase(phase.Ease);
        }

        private static PosePartKey BowHandKeyOf(BowPose pose)
        {
            return PosePartKey.At(pose.BowHand).WithWeapon(pose.BowUp, pose.BowRollDegrees);
        }

        private static PosePartKey WeaponHandKeyOf(StrikePose pose)
        {
            return PosePartKey.At(pose.Hand).WithWeapon(pose.BladeDirection, pose.BladeRollDegrees);
        }

        private static PosePartKey TorsoKeyOf(float leanDegrees, float twistDegrees)
        {
            return PosePartKey.At(Vector3.zero).WithLean(leanDegrees).WithTwist(twistDegrees);
        }

        private static PosePartKey HeadKeyOf(float pitchDegrees)
        {
            return PosePartKey.At(Vector3.zero).WithLean(pitchDegrees);
        }

        private static IEnumerable<T> AnimationsOf<T>() where T : ActionAnimation
        {
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { ANIMATIONS_FOLDER }))
                yield return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
        }

        private static void MoveIntoTrack(ActionAnimation animation, PoseTrack converted)
        {
            PoseTrack track = SaveTrack(animation.name, converted);
            LinkTrack(animation, track);
            Debug.Log($"[ActionTrack] {animation.name} -> {AssetDatabase.GetAssetPath(track)}");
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

        private static void LinkTrack(ActionAnimation animation, PoseTrack track)
        {
            SerializedObject serialized = new SerializedObject(animation);
            serialized.FindProperty(TRACK_FIELD).objectReferenceValue = track;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
