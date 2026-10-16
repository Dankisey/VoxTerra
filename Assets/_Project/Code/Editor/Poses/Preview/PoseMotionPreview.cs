using System;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Preview
{
    public enum PosePreviewMotionKind
    {
        None = 0,
        Swim = 1,
        Glide = 2,
        Climb = 3
    }

    /// <summary>Условия на стенде: меняют вход настоящего исполнителя, не числа игровой дорожки.</summary>
    [Serializable]
    public sealed class PoseMotionPreview
    {
        [SerializeField] private float _swimSpeed;
        [SerializeField] private float _pitchDegrees;
        [SerializeField] private float _bankDegrees;
        [SerializeField] private bool _isUnderWater;
        [SerializeField] private bool _showsAttack;

        public float SwimSpeed { get => _swimSpeed; set => _swimSpeed = Mathf.Max(0f, value); }

        public float PitchDegrees { get => _pitchDegrees; set => _pitchDegrees = value; }

        public float BankDegrees { get => _bankDegrees; set => _bankDegrees = value; }

        public bool IsUnderWater { get => _isUnderWater; set => _isUnderWater = value; }

        public bool ShowsAttack { get => _showsAttack; set => _showsAttack = value; }
    }
}
