using System;
using _Project.Code.Client.Presentation.Combat.Combatants;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
    /// <summary>Клиентские длительности и амплитуды отклика на попадание, видимых состояний тела и полоски здоровья.</summary>
    [Serializable]
    public sealed class CombatFeedbackSettings
    {
        [Tooltip("How long the attacker freezes on a landed hit, in seconds.")]
        [Min(0f)] [SerializeField] private float _hitStopSeconds = 0.05f;

        [Tooltip("How far the camera of the victim kicks, in degrees.")]
        [Min(0f)] [SerializeField] private float _cameraKickDegrees = 1.75f;

        [Tooltip("How long the camera kick takes to settle, in seconds.")]
        [Min(0f)] [SerializeField] private float _cameraKickSeconds = 0.14f;

        [Tooltip("How long a damage number stays on screen, in seconds.")]
        [Min(0.001f)] [SerializeField] private float _damageNumberLifetimeSeconds = 0.9f;

        [Tooltip("How far a damage number floats up over its life, in meters.")]
        [Min(0f)] [SerializeField] private float _damageNumberRise = 0.45f;

        [Tooltip("Colour of an ordinary damage number.")]
        [SerializeField] private Color _damageNumberColor = new Color(1f, 0.72f, 0.08f, 1f);

        [Tooltip("Colour of a damage number from a hit to a weak spot, like the head of a large creature.")]
        [SerializeField] private Color _weakSpotNumberColor = new Color(0.95f, 0.12f, 0.08f, 1f);

        [Tooltip("How long the body of the victim reacts to a hit, in seconds.")]
        [Min(0.001f)] [SerializeField] private float _reactionSeconds = 0.3f;

        [Tooltip("How far the body of the victim leans away from a hit, in degrees.")]
        [Min(0f)] [SerializeField] private float _reactionLeanDegrees = 9f;

        [Tooltip("Strength of the colour flash on a hit. One is a full flash.")]
        [Range(0f, 1f)] [SerializeField] private float _flashPeak = 1f;

        [Tooltip("Colour the character flashes when hit.")]
        [SerializeField] private Color _flashColor = new Color(1f, 0.05f, 0.02f, 1f);

        [Header("States the body itself shows")]
        [Tooltip("Width of the outline around a character in a state worth seeing, in meters. Zero turns it off.")]
        [Min(0f)] [SerializeField] private float _stateOutlineWidth = 0.035f;

        [Tooltip("Colour of the outline around a character that cannot be hurt.")]
        [SerializeField] private Color _invulnerableOutlineColor = Color.white;

        [Tooltip("Colour of the outline while the parry window is open.")]
        [SerializeField] private Color _parryOutlineColor = new Color(0.35f, 0.8f, 1f, 1f);

        [Tooltip("Colour of the outline around a character somebody has marked.")]
        [SerializeField] private Color _markedOutlineColor = new Color(1f, 0.35f, 0.05f, 1f);

        [Tooltip("How ghostly an unseen character looks: grey and see-through. One is the full ghost.")]
        [Range(0f, 1f)] [SerializeField] private float _invisibleGhost = 1f;

        [Header("Health bar over anybody hit a moment ago")]
        [Tooltip("The same bar over players and creatures. The own character shows its health in the HUD instead.")]
        [SerializeField] private HealthBarSettings _healthBar = new HealthBarSettings();

        public float HitStopSeconds => _hitStopSeconds;
        public float CameraKickDegrees => _cameraKickDegrees;
        public float CameraKickSeconds => _cameraKickSeconds;
        public float DamageNumberLifetimeSeconds => _damageNumberLifetimeSeconds;
        public float DamageNumberRise => _damageNumberRise;
        public Color DamageNumberColor => _damageNumberColor;
        public Color WeakSpotNumberColor => _weakSpotNumberColor;
        public float ReactionSeconds => _reactionSeconds;
        public float ReactionLeanDegrees => _reactionLeanDegrees;
        public float FlashPeak => _flashPeak;
        public Color FlashColor => _flashColor;

        /// <summary>Одна ширина на все состояния — их различает цвет.</summary>
        public float StateOutlineWidth => _stateOutlineWidth;

        /// <remarks>
        /// Означает ровно «неуязвим», а не «применил дым»: у трёх источников неуязвимости одна картинка,
        /// потому что правило одно.
        /// </remarks>
        public Color InvulnerableOutlineColor => _invulnerableOutlineColor;

        public Color ParryOutlineColor => _parryOutlineColor;
        public Color MarkedOutlineColor => _markedOutlineColor;
        public float InvisibleGhost => _invisibleGhost;
        public HealthBarSettings HealthBar => _healthBar;
    }
}
