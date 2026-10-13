using System;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Владелец заполняет якоря ключей в готовых буферах; постановщик только читает их.</summary>
    public sealed class PoseTrackAnchorPoints
    {
        private readonly PoseAnchorPoint[] _from = new PoseAnchorPoint[PoseTrackSampler.PartCount];
        private readonly PoseAnchorPoint[] _to = new PoseAnchorPoint[PoseTrackSampler.PartCount];

        public void Set(PosePart part, PoseTrackKey key, in PoseAnchorPoint point)
        {
            PointsOf(key)[(int)part] = point;
        }

        public bool TryGet(PosePart part, PoseTrackKey key, out PoseAnchorPoint point)
        {
            point = PointsOf(key)[(int)part];

            return point.IsDefined;
        }

        public void Clear()
        {
            Array.Clear(_from, 0, _from.Length);
            Array.Clear(_to, 0, _to.Length);
        }

        private PoseAnchorPoint[] PointsOf(PoseTrackKey key)
        {
            return key switch
            {
                PoseTrackKey.From => _from,
                PoseTrackKey.To => _to,
                _ => throw new ArgumentOutOfRangeException(nameof(key), key, "An anchor must describe an endpoint")
            };
        }
    }
}
