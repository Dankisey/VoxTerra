using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Stagger
{
    /// <summary>Косметическое покачивание головы: плавно включается и возвращает обычную позу.</summary>
    public sealed class StaggerHeadMotion
    {
        private const float FULL_TURN = 2f * math.PI;
        private const float FULL_WEIGHT = 1f;
        private const float NO_WEIGHT = 0f;
        private const float MIN_SECONDS = 0.01f;

        private float _cycle;
        private float _fadeShare;
        private float _pitchDegrees;
        private float _rollDegrees;

        public float Weight => math.smoothstep(NO_WEIGHT, FULL_WEIGHT, _fadeShare);
        public float PitchDegrees => _pitchDegrees;
        public float RollDegrees => _rollDegrees;

        public void Advance(bool isStaggered, float deltaTime, StaggerHeadSettings settings)
        {
            float frameSeconds = math.max(deltaTime, 0f);
            float wantedShare = isStaggered ? FULL_WEIGHT : NO_WEIGHT;
            float fadeSeconds = isStaggered ? settings.FadeInSeconds : settings.FadeOutSeconds;
            float fadeStep = frameSeconds / math.max(fadeSeconds, MIN_SECONDS);

            _fadeShare = Mathf.MoveTowards(_fadeShare, wantedShare, fadeStep);

            if (_fadeShare <= NO_WEIGHT)
            {
                _cycle = 0f;
                _pitchDegrees = 0f;
                _rollDegrees = 0f;

                return;
            }

            _cycle = math.frac(_cycle + frameSeconds / math.max(settings.CycleSeconds, MIN_SECONDS));

            float cycleRadians = FULL_TURN * _cycle;
            float weight = Weight;

            _pitchDegrees = math.cos(cycleRadians) * settings.PitchDegrees * weight;
            _rollDegrees = math.sin(cycleRadians) * settings.RollDegrees * weight;
        }

        /// <summary>Поворот головы в её собственных осях на этот кадр; нет — покачивания нет.</summary>
        public bool TryGetTurn(CreatureRigView rig, out Quaternion turnInHeadAxes)
        {
            turnInHeadAxes = Quaternion.identity;

            bool hasHeadPose = Weight > NO_WEIGHT && rig.BoneOf(CreatureBone.Head) != null;

            if (hasHeadPose == false)
                return false;

            Quaternion headRest = rig.RestRotationOf(CreatureBone.Head);
            Quaternion turn = Quaternion.Euler(_pitchDegrees, 0f, _rollDegrees);
            turnInHeadAxes = Quaternion.Inverse(headRest) * turn * headRest;

            return true;
        }

        /// <summary>Сбрасывает часы покачивания; кости изменит только следующая сборка кадра.</summary>
        public void Reset()
        {
            _cycle = 0f;
            _fadeShare = NO_WEIGHT;
            _pitchDegrees = 0f;
            _rollDegrees = 0f;
        }
    }
}
