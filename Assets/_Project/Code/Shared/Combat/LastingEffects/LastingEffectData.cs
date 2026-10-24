using System;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using UnityEngine;

namespace _Project.Code.Shared.Combat.LastingEffects
{
    public enum LastingEffectStackPolicy : byte
    {
        None,
        Multiply
    }

    [Serializable]
    public abstract class LastingEffectData
    {
    }

    [Serializable]
    public sealed class ModifyStatLastingEffectData : LastingEffectData
    {
        private const float NEUTRAL_MULTIPLIER = 1f;

        [Tooltip("Stat this modifier changes.")]
        [SerializeField] private StatDefinition _stat;

        [Tooltip("Added to the stat before the multipliers are applied.")]
        [SerializeField] private float _add;

        [Tooltip("Multiplies the stat after every addition. One leaves it alone.")]
        [SerializeField] private float _multiply = NEUTRAL_MULTIPLIER;

        [Tooltip("How the modifier grows with the stacks of its status. None: the same at any stack count. Multiply: the multiplier is raised to the stack count, the addition is multiplied by it.")]
        [SerializeField] private LastingEffectStackPolicy _stackPolicy;

        public ModifyStatLastingEffectData()
        {
        }

        public ModifyStatLastingEffectData(
            StatDefinition stat,
            float add,
            float multiply,
            LastingEffectStackPolicy stackPolicy = LastingEffectStackPolicy.None
        )
        {
            _stat = stat;
            _add = add;
            _multiply = multiply;
            _stackPolicy = stackPolicy;
        }

        public StatDefinition Stat => _stat;
        public float Add => _add;
        public float Multiply => _multiply;
        public LastingEffectStackPolicy StackPolicy => _stackPolicy;
    }

    [Serializable]
    public sealed class InvulnerabilityLastingEffectData : LastingEffectData
    {
        private const bool BROKEN_BY_ATTACKING = true;

        [Tooltip("Whether direct damage dealt by the carrier takes the whole status off. On for smoke: it protects, but you cannot strike from under it.")]
        [SerializeField] private bool _isBrokenByAttacking = BROKEN_BY_ATTACKING;

        public InvulnerabilityLastingEffectData()
        {
        }

        public InvulnerabilityLastingEffectData(bool isBrokenByAttacking)
        {
            _isBrokenByAttacking = isBrokenByAttacking;
        }

        public bool IsBrokenByAttacking => _isBrokenByAttacking;
    }

    [Serializable]
    public sealed class InvisibilityLastingEffectData : LastingEffectData
    {
    }

    [Serializable]
    public sealed class ParryWindowLastingEffectData : LastingEffectData
    {
        [Tooltip("What the attacker gets when its hit is parried. Lands one tick after the parry. Empty means the parry only stops the hit.")]
        [SerializeField] private EffectSetDefinition _reply;

        public ParryWindowLastingEffectData()
        {
        }

        public ParryWindowLastingEffectData(EffectSetDefinition reply)
        {
            _reply = reply;
        }

        public EffectSetDefinition Reply => _reply;
    }

    [Serializable]
    public sealed class LifestealLastingEffectData : LastingEffectData
    {
        [Tooltip("Share of the damage dealt that comes back as health.")]
        [Range(0f, 1f)] [SerializeField] private float _fraction;

        public LifestealLastingEffectData()
        {
        }

        public LifestealLastingEffectData(float fraction)
        {
            _fraction = fraction;
        }

        public float Fraction => _fraction;
    }
}
