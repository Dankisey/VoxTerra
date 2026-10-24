using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Editor.Poses.Preview;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Editing
{
    public sealed class PoseTrackCycleCurve
    {
        private const int CURVE_SEGMENTS = 64;
        private const float LINE_WIDTH = 2f;

        private readonly Color _pointColor = new Color(0.35f, 0.85f, 1f);
        private readonly Color _cycleColor = new Color(1f, 0.45f, 0.85f);
        private readonly Color _tipColor = new Color(1f, 0.8f, 0.25f);

        private readonly PosePartSample[] _first = new PosePartSample[new PoseTrackSampler(
            motionCurveDependency: new MotionCurve(),
            posePartGeometryBlenderDependency: new PosePartGeometryBlender(),
            posePartGeometryFactoryDependency: new PosePartGeometryFactory()
        ).PartCount];
        private readonly PosePartSample[] _second = new PosePartSample[new PoseTrackSampler(
            motionCurveDependency: new MotionCurve(),
            posePartGeometryBlenderDependency: new PosePartGeometryBlender(),
            posePartGeometryFactoryDependency: new PosePartGeometryFactory()
        ).PartCount];
        private readonly PosePartSample[] _mixed = new PosePartSample[new PoseTrackSampler(
            motionCurveDependency: new MotionCurve(),
            posePartGeometryBlenderDependency: new PosePartGeometryBlender(),
            posePartGeometryFactoryDependency: new PosePartGeometryFactory()
        ).PartCount];
        private readonly Vector3[] _points = new Vector3[CURVE_SEGMENTS + 1];
        private readonly Vector3[] _tips = new Vector3[CURVE_SEGMENTS + 1];
        private readonly PoseTrackSampler _poseTrackSampler = new PoseTrackSampler(
            motionCurveDependency: new MotionCurve(),
            posePartGeometryBlenderDependency: new PosePartGeometryBlender(),
            posePartGeometryFactoryDependency: new PosePartGeometryFactory()
        );

        public void Draw(
            Rect view,
            Camera camera,
            PosePart part,
            PoseTrackPhase phase,
            in PoseTrackPreviewSpace space,
            in PoseTrackPreviewCycle cycle,
            bool hasWeapon
        )
        {
            bool hasPointCurve = true;
            bool hasTipCurve = hasWeapon;

            for (int index = 0; index <= CURVE_SEGMENTS; index++)
            {
                float share = index / (float)CURVE_SEGMENTS;
                PosePartSample sample = SampleAt(part, phase, cycle, share);

                if (sample.IsPosed == false)
                    return;

                Vector3 world = space.WorldPoint(sample);
                hasPointCurve &= TryProject(view, camera, world, out _points[index]);

                if (hasWeapon)
                {
                    Vector3 tip = (Vector3)sample.Point + (Vector3)sample.WeaponDirection * PoseTrackSampler.WEAPON_TIP_DISTANCE;
                    Vector3 tipOffset = space.WorldPoint(tip) - space.WorldPoint(sample.Point);
                    hasTipCurve &= TryProject(view, camera, world + tipOffset, out _tips[index]);
                }
            }

            if (hasPointCurve)
            {
                Handles.color = cycle.IsActive ? _cycleColor : _pointColor;
                Handles.DrawAAPolyLine(LINE_WIDTH, _points);
            }

            if (hasTipCurve)
            {
                Handles.color = _tipColor;
                Handles.DrawAAPolyLine(LINE_WIDTH, _tips);
            }
        }

        public PosePartSample SampleAt(PosePart part, PoseTrackPhase phase, in PoseTrackPreviewCycle cycle, float share)
        {
            if (cycle.HasTimeline)
            {
                PoseTrackPreviewTime time = cycle.TimeAt(share);
                _poseTrackSampler.Sample(time.Phase, time.PhaseShare, time.Clocks, _first);

                return _first[(int)part];
            }

            if (cycle.IsActive == false)
            {
                _poseTrackSampler.Sample(phase, share, _first);

                return _first[(int)part];
            }

            PoseCycleTime clocks = new PoseCycleTime(
                cycle.StartClocks.Main + cycle.ClockSpan.Main * share,
                cycle.StartClocks.Secondary + cycle.ClockSpan.Secondary * share
            );
            _poseTrackSampler.Sample(cycle.FirstPhase, 0f, clocks, _first);

            if (cycle.SecondPhase == null)
                return _first[(int)part];

            _poseTrackSampler.Sample(cycle.SecondPhase, 0f, clocks, _second);
            _poseTrackSampler.Blend(_first, _second, cycle.Blend, _mixed);

            return _mixed[(int)part];
        }

        private bool TryProject(Rect view, Camera camera, Vector3 world, out Vector3 point)
        {
            Vector3 viewport = camera.WorldToViewportPoint(world);
            Vector2 gui = new Vector2(view.x + viewport.x * view.width, view.y + (1f - viewport.y) * view.height);
            point = new Vector3(gui.x, gui.y, 0f);

            return viewport.z > 0f && view.Contains(gui);
        }
    }
}
