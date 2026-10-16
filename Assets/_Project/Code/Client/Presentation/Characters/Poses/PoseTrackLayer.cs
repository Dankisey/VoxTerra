using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Играет дорожку позы: на кость отдаёт цель её части тела на нынешней доле фазы с весом дорожки.</summary>
    /// <remarks>
    /// Время, вес, кисти и прицел даёт владелец — посадка, удар, лук; сама дорожка о них не знает. Голову, которая
    /// следит за взглядом, слой не ставит, а отдаёт её наклон движению тела.
    /// </remarks>
    public sealed class PoseTrackLayer : IPoseLayer
    {
        private readonly SampledTrack _track = new SampledTrack();
        private readonly TrackPointFinder _points = new TrackPointFinder();
        private readonly TrackTorsoPlacer _torso;
        private readonly TrackHandPlacer _hands;
        private readonly TrackFootPlacer _feet;

        private bool _hasReportedBrokenTrack;

        /// <param name="walker">Шагатель: от него стопа в шаге берёт курс и тазовую точку.</param>
        public PoseTrackLayer(PoseLayerKind kind, FootPlacement walker)
        {
            Kind = kind;
            _torso = new TrackTorsoPlacer(_track, _points);
            _hands = new TrackHandPlacer(_track, _points);
            _feet = new TrackFootPlacer(_track, _points, walker);
        }

        public PoseLayerKind Kind { get; }

        public float Weight => _track.Weight;

        public bool IsShown => _track.IsShown;

        /// <summary>Наклон, который дорожка добавляет к взгляду головы, радианы с весом.</summary>
        public float HeadLookPitch => _track.IsHeadFollowingLook ? math.radians(_track.Head.LeanDegrees) * Weight : 0f;

        /// <param name="phaseShare">Доля фазы от нуля до единицы.</param>
        /// <param name="weight">Ноль — дорожка не видна и костей не трогает.</param>
        public void ShowAt(PoseTrack track, int phaseIndex, float phaseShare, float weight, in PoseTrackHands hands)
        {
            _track.Hide();
            _points.ForgetAim();

            if (weight <= 0f)
                return;

            if (track == null || track.TryGetPhase(phaseIndex, out PoseTrackPhase phase) == false)
            {
                ReportBrokenTrack(track, phaseIndex);

                return;
            }

            _track.Show(phase, phaseShare, weight, hands);
        }

        /// <summary>Поворачивает части в пространстве прицела; без вызова прицел совпадает с телом.</summary>
        /// <remarks>Зовётся после <see cref="ShowAt"/>: поворот на прицел часто считают по самой выборке.</remarks>
        public void AimAt(in PoseTrackAim aim)
        {
            _points.AimAt(aim);
        }

        /// <summary>Ведёт ли видимая дорожка эту часть тела.</summary>
        public bool IsPosed(PosePart part)
        {
            return IsShown && _track.Of(part).IsPosed;
        }

        /// <summary>Лук в нынешней выборке: кисть с луком, тянущая кисть, корпус и голова.</summary>
        public BowSample BowShape()
        {
            return _track.BowShape();
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (IsShown == false)
                return false;

            return _torso.TryGetTarget(bone, frame, out target)
                || _hands.TryGetTarget(bone, frame, out target)
                || _feet.TryGetTarget(bone, frame, out target);
        }

        private void ReportBrokenTrack(PoseTrack track, int phaseIndex)
        {
            if (_hasReportedBrokenTrack)
                return;

            _hasReportedBrokenTrack = true;
            string trackName = track == null ? "no track" : track.name;
            Debug.LogError($"Pose layer {Kind}: {trackName} has no phase {phaseIndex}, the pose is not shown");
        }
    }
}
