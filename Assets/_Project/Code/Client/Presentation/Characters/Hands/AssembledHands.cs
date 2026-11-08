using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Hands
{
    // What the assembled hand parts add to the shared rig: their own thumb turn and their claw pieces.
    public sealed class AssembledHands
    {
        private readonly List<Transform> _claws = new List<Transform>();

        private float _clawSize = 1f;

        public Quaternion LeftThumbTurn { get; private set; } = Quaternion.identity;

        public Quaternion RightThumbTurn { get; private set; } = Quaternion.identity;

        public int ClawCount => _claws.Count;

        public Quaternion ThumbTurnOf(bool isLeft)
        {
            return isLeft ? LeftThumbTurn : RightThumbTurn;
        }

        public void SetThumbTurn(bool isLeft, Vector3 degrees)
        {
            Quaternion turn = Quaternion.Euler(degrees);

            if (isLeft)
                LeftThumbTurn = turn;
            else
                RightThumbTurn = turn;
        }

        public void AddClaw(Transform claw)
        {
            _claws.Add(claw);
            claw.localScale = Vector3.one * _clawSize;
        }

        public void ResizeClaws(float size)
        {
            bool isUnchanged = Mathf.Approximately(size, _clawSize);

            if (isUnchanged)
                return;

            _clawSize = size;

            for (int index = 0; index < _claws.Count; index++)
                _claws[index].localScale = Vector3.one * size;
        }

        public void Clear()
        {
            _claws.Clear();
            LeftThumbTurn = Quaternion.identity;
            RightThumbTurn = Quaternion.identity;
        }
    }
}
