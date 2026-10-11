using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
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
        private Quaternion _appliedTurn = Quaternion.identity;
        private bool _hasAppliedTurn;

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

        /// <remarks>
        /// Зовут до обычного процедурного слоя: полёт сглаживает прошлый поворот головы, и оставленная добавка
        /// попала бы в его основу.
        /// </remarks>
        public void RestoreHead(CreatureRigView rig)
        {
            if (_hasAppliedTurn == false)
                return;

            Transform head = rig.BoneOf(CreatureBone.Head);

            if (head != null)
                head.localRotation = head.localRotation * Quaternion.Inverse(_appliedTurn);

            _appliedTurn = Quaternion.identity;
            _hasAppliedTurn = false;
        }

        public void Apply(CreatureRigView rig)
        {
            Transform head = rig.BoneOf(CreatureBone.Head);

            if (head == null || TryGetTurn(rig, out Quaternion turn) == false)
                return;

            _appliedTurn = turn;
            head.localRotation = head.localRotation * _appliedTurn;
            _hasAppliedTurn = true;
        }

        /// <summary>Поворот головы в её собственных осях на этот кадр; нет — покачивания нет.</summary>
        public bool TryGetTurn(CreatureRigView rig, out Quaternion turnInHeadAxes)
        {
            turnInHeadAxes = Quaternion.identity;

            if (Weight <= NO_WEIGHT)
                return false;

            Quaternion headRest = rig.RestRotationOf(CreatureBone.Head);
            Quaternion turn = Quaternion.Euler(_pitchDegrees, 0f, _rollDegrees);
            turnInHeadAxes = Quaternion.Inverse(headRest) * turn * headRest;

            return true;
        }

        public void Reset(CreatureRigView rig)
        {
            RestoreHead(rig);
            _cycle = 0f;
            _fadeShare = NO_WEIGHT;
            _pitchDegrees = 0f;
            _rollDegrees = 0f;
        }
    }
}
