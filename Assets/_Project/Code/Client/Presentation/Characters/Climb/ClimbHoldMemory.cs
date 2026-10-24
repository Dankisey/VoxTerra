using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    internal sealed class ClimbHoldMemory
    {
        public const int LIMB_COUNT = 4;

        private const float FULL_WEIGHT = 1f;
        private const float REGRAB_SECONDS = 0.12f;

        private const float FORGET_HOLD_DISTANCE = 0.8f;

        private const float RELEASE_REACH_SHARE = 1.15f;

        private readonly ClimbHold[] _holds = new ClimbHold[LIMB_COUNT];
        private readonly bool[] _hasHolds = new bool[LIMB_COUNT];
        private readonly ClimbHold[] _swingStarts = new ClimbHold[LIMB_COUNT];
        private readonly bool[] _hasSwingStarts = new bool[LIMB_COUNT];
        private readonly Vector3[] _regrabStarts = new Vector3[LIMB_COUNT];
        private readonly float[] _regrabSecondsLeft = new float[LIMB_COUNT];

        public void Forget()
        {
            for (int limb = 0; limb < LIMB_COUNT; limb++)
            {
                _hasHolds[limb] = false;
                _hasSwingStarts[limb] = false;
                _regrabSecondsLeft[limb] = 0f;
            }
        }

        public void Tick(float deltaTime)
        {
            for (int limb = 0; limb < LIMB_COUNT; limb++)
                _regrabSecondsLeft[limb] = Mathf.Max(0f, _regrabSecondsLeft[limb] - Mathf.Max(deltaTime, 0f));
        }

        public ClimbHold Follow(int limb, Vector3 start, bool hasNewHold, ClimbHold newHold, ClimbHold aim, bool isPlanted, float swingShare)
        {
            bool isHoldLost = _hasHolds[limb] && Vector3.Distance(_holds[limb].Point, start) > FORGET_HOLD_DISTANCE;

            if (isHoldLost)
                _hasHolds[limb] = false;

            if (isPlanted)
            {
                if (_hasHolds[limb] == false && hasNewHold)
                {
                    _holds[limb] = newHold;
                    _hasHolds[limb] = true;
                }

                _hasSwingStarts[limb] = false;

                return _hasHolds[limb] ? _holds[limb] : aim;
            }

            if (_hasHolds[limb])
            {
                _swingStarts[limb] = _holds[limb];
                _hasSwingStarts[limb] = true;
                _hasHolds[limb] = false;
            }

            if (_hasSwingStarts[limb] == false)
                return aim;

            return ClimbHold.Between(_swingStarts[limb], aim, Mathf.SmoothStep(0f, 1f, swingShare));
        }

        public ClimbHold WithRegrab(int limb, ClimbHold aim)
        {
            if (_regrabSecondsLeft[limb] <= 0f)
                return aim;

            float regrab = FULL_WEIGHT - _regrabSecondsLeft[limb] / REGRAB_SECONDS;
            ClimbHold released = new ClimbHold(_regrabStarts[limb], aim.ToSurface);

            return ClimbHold.Between(released, aim, Mathf.SmoothStep(0f, 1f, regrab));
        }

        public void ReleaseIfOutOfReach(int limb, Vector3 hold, Vector3 joint, float reach, Vector3 placed)
        {
            bool isOutOfReach = Vector3.Distance(hold, joint) > reach * RELEASE_REACH_SHARE;

            if (isOutOfReach == false || _hasHolds[limb] == false)
                return;

            _hasHolds[limb] = false;
            _regrabStarts[limb] = placed;
            _regrabSecondsLeft[limb] = REGRAB_SECONDS;
        }
    }
}
