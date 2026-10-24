using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class HandReachLayer : IPoseLayer
    {
        private CreatureBone _hand;
        private HandReach _reach;

        public PoseLayerKind Kind => PoseLayerKind.HandReach;

        public void ReachFor(CreatureBone hand, in HandReach reach)
        {
            _hand = hand;
            _reach = reach;
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (_reach.IsReaching == false || bone != _hand)
                return false;

            target = new BoneTarget(_reach.Point, true, UnityEngine.Quaternion.identity, false, _reach.Weight, false);

            return true;
        }
    }
}
