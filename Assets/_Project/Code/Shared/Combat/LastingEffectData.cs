using System;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Как длящийся эффект зависит от числа стаков статуса, в котором лежит.</summary>
    /// <remarks>
    /// Список расширяемый: новое правило — новое значение и одна ветка в
    /// <see cref="LastingEffectStackScaler"/>, больше нигде стаки длящихся эффектов не считаются.
    /// </remarks>
    public enum LastingEffectStackPolicy : byte
    {
        None,
        Multiply
    }

    /// <summary>Эффект, который живёт на цели, пока живёт статус, в котором он лежит.</summary>
    /// <remarks>
    /// Отдельный базовый класс, а не наследник <see cref="CombatEffectData"/>: выбор в инспекторе
    /// обязан предлагать только то, что умеет длиться. Своего срока у длящегося эффекта нет —
    /// срок, стаки и снятие принадлежат статусу.
    /// </remarks>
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

    /// <summary>Пока статус висит, цель нельзя ранить.</summary>
    /// <remarks>
    /// Срок читают фильтр урона на сервере и клиент, решающий про косметику попадания, — оба из
    /// <c>CombatInvulnerability</c>. Снятие ударом носителя — поле, а не правило механики:
    /// дым защищает, но бить из-под защиты не даёт, а защита появления и кадры рывка
    /// от собственного удара не пропадают.
    /// </remarks>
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

    /// <summary>Пока статус висит, цель не замечают.</summary>
    /// <remarks>Прошедший урон в любую сторону снимает статус целиком — правило механики, а не поле.</remarks>
    [Serializable]
    public sealed class InvisibilityLastingEffectData : LastingEffectData
    {
    }

    /// <summary>Пока статус висит, первый пришедший удар гаснет, а атакующий получает ответ.</summary>
    /// <remarks>
    /// Окно начинается в тик наложения статуса и ловит один удар: пойманный удар снимает статус.
    /// Ответ — отдельный набор эффектов; пустая ссылка законна, такое парирование просто гасит удар.
    /// </remarks>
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

    /// <summary>Пока статус висит, носитель возвращает себе долю нанесённого урона.</summary>
    /// <remarks>
    /// Окно на носителе, а не свойство пачки эффектов: урон залпа стрел приходит через несколько
    /// тиков, и мгновенный эффект к этому моменту исчез бы.
    /// </remarks>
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
