using System;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Hitboxes;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    /// <summary>Другие коробки попадания исполнителя на время одной фазы действия: например, голова опущена после удара.</summary>
    /// <remarks>
    /// Форма дискретная и серверная: её пишет владелец формы моба, а история и зеркало получают её
    /// как обычную реплицированную форму. Множитель слабого места остаётся от вида.
    /// </remarks>
    [Serializable]
    public sealed class ActionPhaseHitbox
    {
        [Tooltip("Phase of the action while these boxes replace the usual ones.")]
        [SerializeField] private CombatActionPhase _phase = CombatActionPhase.Recovery;

        [Tooltip("Box around the torso during the phase, from the feet in body axes.")]
        [SerializeField] private BodyBox _torso;

        [Tooltip("Box around the head during the phase, from the feet in body axes. A zero size leaves the torso only.")]
        [SerializeField] private BodyBox _head;

        public CombatActionPhase Phase => _phase;
        public BodyBox Torso => _torso;
        public BodyBox Head => _head;

        public static ActionPhaseHitbox Create(CombatActionPhase phase, BodyBox torso, BodyBox head)
        {
            return new ActionPhaseHitbox
            {
                _phase = phase,
                _torso = torso,
                _head = head
            };
        }
    }
}
