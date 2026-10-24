using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class TrackPointFinder
    {
        private const float GROUND_PROBE_DOWN = 0.5f;

        private PoseTrackAim _aim;
        private readonly PairGroundProbe _pairGroundProbe;

        public TrackPointFinder(PairGroundProbe pairGroundProbeDependency)
        {
            _pairGroundProbe = pairGroundProbeDependency;
        }

        public void AimAt(in PoseTrackAim aim)
        {
            _aim = aim;
        }

        public void ForgetAim()
        {
            _aim = default(PoseTrackAim);
        }

        public Vector3 PointOf(in PosePartSample sample, float side, in PoseFrame frame)
        {
            Vector3 authored = sample.Point;

            switch (sample.Space)
            {
                case PoseSpace.Ground:
                    return GroundPointOf(authored, frame);

                case PoseSpace.StanceFoot:
                    return frame.PosePoint(StanceFootOf(side, frame) + authored);

                case PoseSpace.Aim:
                    return AimedPoint(frame.PosePoint(authored), frame);

                default:
                    return frame.PosePoint(authored);
            }
        }

        public Quaternion AimRotationOf(in PoseFrame frame)
        {
            return _aim.IsSet ? _aim.Rotation : frame.RigTransform.rotation;
        }

        public float AimYawOf(in PoseFrame frame)
        {
            return _aim.IsSet ? _aim.Yaw : frame.BodyYaw;
        }

        public Vector3 AimedPoint(Vector3 point, in PoseFrame frame)
        {
            if (_aim.IsSet == false)
                return point;

            Transform rigTransform = frame.RigTransform;
            Vector3 shoulder = rigTransform.position + rigTransform.rotation * new Vector3(0f, frame.Body.ShoulderHeight, 0f);
            Quaternion aimTurn = _aim.Rotation * Quaternion.Inverse(rigTransform.rotation);

            return shoulder + aimTurn * (point - shoulder);
        }

        private Vector3 GroundPointOf(Vector3 authored, in PoseFrame frame)
        {
            Vector3 point = frame.PosePoint(authored);

            if (frame.World == null)
                return point;

            float scale = frame.Body.Scale;
            float ground = _pairGroundProbe.GroundBelow(frame.World, point, GROUND_PROBE_DOWN * scale, frame.RigTransform.position.y);
            point.y = ground + authored.y * scale;

            return point;
        }

        private Vector3 StanceFootOf(float side, in PoseFrame frame)
        {
            CharacterProportions body = frame.Body;

            return new Vector3(side * body.StanceHalfWidth / body.Scale, body.AnkleHeight / body.Scale, 0f);
        }
    }
}
