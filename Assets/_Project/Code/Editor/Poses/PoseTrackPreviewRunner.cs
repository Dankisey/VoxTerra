using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Ведёт стенд игрока или гоблина до нужного кадра действия, которое играет дорожку.</summary>
    /// <remarks>
    /// Поза зависит от всех прошлых кадров — шагатель, сглаживание, вес, — поэтому назад стенд не отматывается:
    /// он собирается заново и проходит путь от стойки. Правка дорожки так же требует пройти путь заново.
    /// </remarks>
    public sealed class PoseTrackPreviewRunner : IDisposable
    {
        private const int SETTLE_FRAMES = PoseTrackPlay.SETTLE_TICKS * HumanoidPoseStand.FRAMES_PER_TICK;
        private const float PLAYER_FOCUS_HEIGHT = 1f;
        private const float GOBLIN_FOCUS_HEIGHT = 0.7f;

        private readonly PoseTrackPlay _play;
        private readonly Action<GameObject> _place;
        private readonly PoseStandGround _ground = new PoseStandGround();
        private readonly List<GameObject> _courseObjects = new List<GameObject>();
        private readonly List<ClimbClockWindow> _climbWindows = new List<ClimbClockWindow>();

        private HumanoidPoseStand _player;
        private GoblinPoseStand _goblin;
        private GameObject _root;
        private uint _startTick;
        private int _ranFrames;
        private int _shownFrame;
        private Material _courseMaterial;

        private sealed class ClimbClockWindow
        {
            public readonly List<PoseTrackPreviewTime> Times = new List<PoseTrackPreviewTime>();

            public int PhaseIndex;
            public int StartFrame;
            public int EndFrame;
            public PoseTrackPreviewTime[] Timeline;
        }

        /// <param name="place">Переносит тело в сцену, где его рисуют; удаляет тело проигрыватель.</param>
        public PoseTrackPreviewRunner(PoseTrackPlay play, Action<GameObject> place)
        {
            _play = play;
            _place = place;
        }

        /// <summary>Сколько кадров видно на шкале: всё действие и возврат в стойку.</summary>
        public int ShownFrames => _play.ShownTicks * HumanoidPoseStand.FRAMES_PER_TICK;

        /// <summary>Куда смотрит камера: середина тела.</summary>
        public Vector3 FocusPoint => (_root == null ? Vector3.zero : _root.transform.position)
            + new Vector3(0f, _play is GoblinTrackPlay ? GOBLIN_FOCUS_HEIGHT : PLAYER_FOCUS_HEIGHT, 0f);

        public bool IsBow => _play is PlayerBowPlay || _play is GoblinShotPlay;

        public bool HasAnchoredMotion => _play.MotionKind == PosePreviewMotionKind.Climb;

        public PoseTrackPreviewTime ShownTime
        {
            get
            {
                HumanoidPose pose = _player != null ? _player.Pose : _goblin?.Pose;

                if (pose == null || HasAnchoredMotion == false)
                    return default;

                CharacterClimbPose climb = pose.ClimbPose;

                if (climb.Track == null || climb.Track.TryGetPhase(climb.PhaseIndex, out PoseTrackPhase phase) == false)
                    return default;

                return new PoseTrackPreviewTime(phase, climb.PhaseShare, climb.Clocks);
            }
        }

        public PoseTrackPreviewCycle Cycle
        {
            get
            {
                HumanoidPose pose = _player != null ? _player.Pose : _goblin?.Pose;

                if (pose == null)
                    return default(PoseTrackPreviewCycle);

                if (HasAnchoredMotion)
                {
                    CharacterClimbPose climb = pose.ClimbPose;

                    if (climb.IsShown == false)
                        return default;

                    ClimbClockWindow chosen = null;

                    foreach (ClimbClockWindow window in _climbWindows)
                    {
                        if (window.PhaseIndex != climb.PhaseIndex)
                            continue;

                        chosen = window;

                        if (_shownFrame >= window.StartFrame && _shownFrame < window.EndFrame)
                            break;
                    }

                    return chosen == null ? default : new PoseTrackPreviewCycle(chosen.Timeline);
                }

                if (_play.MotionKind == PosePreviewMotionKind.Swim)
                {
                    CharacterSwimPose swim = pose.SwimPose;

                    if (swim.IsShown == false)
                        return default(PoseTrackPreviewCycle);

                    return CycleOf(swim.Track, swim.FirstPhase, swim.SecondPhase, swim.Blend, swim.MainCycle, swim.SecondaryCycle, swim.MainPeriodSeconds, swim.SecondaryPeriodSeconds);
                }

                if (_play.MotionKind == PosePreviewMotionKind.Glide)
                {
                    CharacterGlidePose glide = pose.GlidePose;

                    if (glide.IsShown == false)
                        return default(PoseTrackPreviewCycle);

                    return CycleOf(glide.Track, glide.FirstPhase, glide.SecondPhase, glide.Blend, glide.MainCycle, glide.SecondaryCycle, glide.MainPeriodSeconds, glide.SecondaryPeriodSeconds);
                }

                return default(PoseTrackPreviewCycle);
            }
        }

        /// <param name="frame">Кадр от начала действия.</param>
        public void ShowFrame(int frame)
        {
            _ground.HasWater = _play.MotionKind == PosePreviewMotionKind.Swim;
            _ground.IsUnderWater = _play.PreviewMotion?.IsUnderWater ?? false;
            int wantedFrames = SETTLE_FRAMES + frame + 1;
            bool needsRestart = _root == null || wantedFrames < _ranFrames;

            if (needsRestart)
                Build();

            while (_ranFrames < wantedFrames)
                RunFrame();

            _shownFrame = frame;
        }

        /// <summary>Оси ключей снимаются с настоящего кадра и общей геометрии лука, а не с отдельной позы редактора.</summary>
        public PoseTrackPreviewSpace SpaceOf(PoseTrack track, PosePartMotion motion)
        {
            HumanoidPose pose = _player != null ? _player.Pose : _goblin.Pose;
            PoseFrame frame = _player != null ? _player.PreviewFrame : _goblin.PreviewFrame;
            PoseTrackAim aim = default(PoseTrackAim);

            if (_play.MotionKind == PosePreviewMotionKind.Swim && pose.SwimPose.TryGetPointSpace(motion, out PoseAnchorSpace swimSpace))
                return new PoseTrackPreviewSpace(swimSpace);

            if (_play.MotionKind == PosePreviewMotionKind.Glide && pose.GlidePose.TryGetPointSpace(motion, out PoseAnchorSpace glideSpace))
                return new PoseTrackPreviewSpace(glideSpace);

            if (IsBow && TryGetBowShape(track, out BowSample shape) && pose.Equipment.TryGetHeldPiece(out CreatureBone bone, out Quaternion placement))
            {
                Transform hand = pose.Rig.BoneOf(bone);
                Quaternion weapon = hand.rotation * Quaternion.Inverse(pose.Rig.RestRotationOf(bone)) * placement;
                Quaternion rotation = weapon * Quaternion.Inverse((Quaternion)BowMotion.WeaponRotation(shape));
                aim = new PoseTrackAim(rotation, frame.BodyYaw);
            }

            return new PoseTrackPreviewSpace(motion.Space, motion.Part, frame, aim);
        }

        public bool TryGetSpaceOf(PoseTrack track, PosePartMotion motion, out PoseTrackPreviewSpace space)
        {
            if (HasAnchoredMotion == false)
            {
                space = SpaceOf(track, motion);

                return true;
            }

            HumanoidPose pose = _player != null ? _player.Pose : _goblin.Pose;
            CharacterClimbPose climb = pose.ClimbPose;
            PoseAnchorSpace from = default;
            PoseAnchorSpace to = default;
            PoseAnchorSpace arc = default;
            bool hasSpaces = climb.TryGetPointSpace(motion, PoseTrackKey.From, out from)
                && climb.TryGetPointSpace(motion, PoseTrackKey.To, out to)
                && climb.TryGetPointSpace(motion, PoseTrackKey.Arc, out arc);

            if (hasSpaces)
            {
                space = new PoseTrackPreviewSpace(from, to, arc);

                return true;
            }

            space = default;

            return false;
        }

        private static PoseTrackPreviewCycle CycleOf(PoseTrack track, int firstIndex, int secondIndex, float blend, float main, float secondary, float mainPeriod, float secondaryPeriod)
        {
            if (track == null || track.TryGetPhase(firstIndex, out PoseTrackPhase first) == false)
                return default(PoseTrackPreviewCycle);

            track.TryGetPhase(secondIndex, out PoseTrackPhase second);
            float secondarySpan = secondaryPeriod > 0f ? mainPeriod / secondaryPeriod : 0f;

            return new PoseTrackPreviewCycle(first, second, blend, new PoseCycleTime(main, secondary), new PoseCycleTime(1f, secondarySpan));
        }

        private bool TryGetBowShape(PoseTrack track, out BowSample shape)
        {
            float tick = _shownFrame / (float)HumanoidPoseStand.FRAMES_PER_TICK;

            foreach (PosePhaseMark mark in _play.Phases)
            {
                bool isInPhase = tick >= mark.StartTick && tick < mark.EndTick;

                if (isInPhase == false || track.TryGetPhase(_play.TrackPhaseOf(mark.Phase), out PoseTrackPhase phase) == false)
                    continue;

                PosePartSample[] samples = new PosePartSample[PoseTrackSampler.PartCount];
                PoseTrackSampler.Sample(phase, (tick - mark.StartTick) / mark.Ticks, samples);
                shape = BowSample.Of(samples[(int)PosePart.WeaponHand], samples[(int)PosePart.FreeHand], samples[(int)PosePart.Torso], samples[(int)PosePart.Head]);

                return true;
            }

            shape = default(BowSample);

            return false;
        }

        /// <summary>Следующий показ соберёт стенд заново: дорожку поправили.</summary>
        public void Restart()
        {
            Clear();
        }

        public void Dispose()
        {
            Clear();
        }

        private void Build()
        {
            Clear();
            _play.Prepare();
            CreateStand();
            CreateCourse();

            if (HasAnchoredMotion)
            {
                RecordClimbClocks();
                ClearStand();
                CreateStand();
            }
        }

        private void CreateStand()
        {
            IWorld world = _play.PreviewWorld ?? _ground;

            if (_play is GoblinTrackPlay)
            {
                _goblin = new GoblinPoseStand(world);
                _root = _goblin.Root.gameObject;
                _startTick = _goblin.Tick + PoseTrackPlay.SETTLE_TICKS + 1;
            }
            else
            {
                _player = new HumanoidPoseStand(world);
                _player.AssembleBody();
                _root = _player.Root;
                _startTick = _player.Tick + PoseTrackPlay.SETTLE_TICKS + 1;
            }

            _place(_root);
        }

        private void CreateCourse()
        {
            if (_play.PreviewWorld is not PoseClimbCourse course)
                return;

            _courseMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.HideAndDontSave };
            _courseMaterial.color = new Color(0.36f, 0.37f, 0.35f);

            foreach (BoundsInt box in course.Boxes)
            {
                GameObject visible = UnityEditor.EditorUtility.CreateGameObjectWithHideFlags("Climb course", HideFlags.HideAndDontSave, typeof(MeshFilter), typeof(MeshRenderer));
                visible.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
                visible.GetComponent<MeshRenderer>().sharedMaterial = _courseMaterial;
                visible.transform.SetPositionAndRotation(box.center, Quaternion.identity);
                visible.transform.localScale = box.size;
                _courseObjects.Add(visible);
                _place(visible);
            }
        }

        /// <remarks>Кадровые часы читаются с настоящего владельца. Rise, Forward и сглаживание перехода редактор не повторяет.</remarks>
        private void RecordClimbClocks()
        {
            int frames = SETTLE_FRAMES + ShownFrames;
            ClimbClockWindow current = null;

            for (int frame = 0; frame < frames; frame++)
            {
                RunFrame();
                int shown = frame - SETTLE_FRAMES;

                if (shown < 0)
                    continue;

                HumanoidPose pose = _player != null ? _player.Pose : _goblin.Pose;
                CharacterClimbPose climb = pose.ClimbPose;
                PoseTrackPhase phase = null;
                bool hasPhase = climb.IsShown && climb.Track != null && climb.Track.TryGetPhase(climb.PhaseIndex, out phase);

                if (hasPhase == false)
                {
                    current = null;

                    continue;
                }

                if (current == null || current.PhaseIndex != climb.PhaseIndex)
                {
                    current = new ClimbClockWindow { PhaseIndex = climb.PhaseIndex, StartFrame = shown };
                    _climbWindows.Add(current);
                }

                current.EndFrame = shown + 1;
                current.Times.Add(new PoseTrackPreviewTime(phase, climb.PhaseShare, climb.Clocks));
            }

            foreach (ClimbClockWindow window in _climbWindows)
                window.Timeline = window.Times.ToArray();
        }

        private void RunFrame()
        {
            if (_play is PlayerTrackPlay player)
                _player.RunFrame((uint tick, ref HumanoidPoseInput input) => player.Write(tick, _startTick, ref input), null);
            else if (_play is GoblinTrackPlay goblin)
                _goblin.RunFrame((uint tick, ref GoblinPoseFrame frame) => goblin.Write(tick, _startTick, _root.transform, ref frame), null);

            _ranFrames++;
        }

        /// <remarks>Тело перенесено из сцены стенда, поэтому закрытие её сцены его не удаляет.</remarks>
        private void Clear()
        {
            ClearStand();
            _climbWindows.Clear();

            foreach (GameObject visible in _courseObjects)
                Object.DestroyImmediate(visible);

            _courseObjects.Clear();

            if (_courseMaterial != null)
                Object.DestroyImmediate(_courseMaterial);

            _courseMaterial = null;
        }

        private void ClearStand()
        {
            if (_root != null)
                Object.DestroyImmediate(_root);

            _player?.Dispose();
            _goblin?.Dispose();
            _player = null;
            _goblin = null;
            _root = null;
            _ranFrames = 0;
        }
    }
}
