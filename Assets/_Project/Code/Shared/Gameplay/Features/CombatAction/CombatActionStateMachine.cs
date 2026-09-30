using _Project.Code.Shared.Combat;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>Фазы действия, общие для игрока и моба: старт, смена фазы, конец, прерывание и смерть.</summary>
    /// <remarks>
    /// Машина не решает, что начать и когда, — это дело того, кто её зовёт. У игрока это буфер
    /// ввода, стамина и связка (<c>PlayerCombatActions</c>), у моба — его поведение.
    /// </remarks>
    public static class CombatActionStateMachine
    {
        private const ushort NO_DEFINITION = 0;

        public static CombatActionState Idle => default(CombatActionState);

        /// <summary>Можно ли начать новое действие с чистого листа, никого не отменяя.</summary>
        public static bool CanStartAction(CombatActionState action)
        {
            bool hasNoAction = action.ActionId == (ushort)CombatActionId.None;

            return hasNoAction && IsStaggered(action) == false && IsDead(action) == false;
        }

        public static bool IsStaggered(CombatActionState action)
        {
            return action.PhaseIndex == (byte)CombatActionPhase.Stagger;
        }

        public static bool IsDead(CombatActionState action)
        {
            return action.PhaseIndex == (byte)CombatActionPhase.Dead;
        }

        /// <remarks>Фаза считается прошедшей в свой последний тик: следующая начинается со следующего.</remarks>
        public static bool IsPhaseOver(CombatActionState action, uint tick)
        {
            return tick + 1u >= action.PhaseEndsAtTick;
        }

        /// <summary>Новое действие с первой фазой; номер запуска растёт.</summary>
        public static CombatActionState Started(
            CombatActionState action,
            CombatActionId actionId,
            CombatActionPhase phase,
            uint tick,
            uint phaseEndsAtTick
        )
        {
            return new CombatActionState
            {
                ActionId = (ushort)actionId,
                PhaseIndex = (byte)phase,
                PhaseStartedAtTick = tick,
                PhaseEndsAtTick = phaseEndsAtTick,
                ActionStartedAtTick = tick,
                ActionInstanceId = action.ActionInstanceId + 1u,
                ClaimedTick = tick
            };
        }

        /// <summary>Какое боевое действие идёт: по номеру его определение находит любой.</summary>
        public static CombatActionState WithDefinitionId(this CombatActionState action, ushort definitionId)
        {
            action.DefinitionId = definitionId;

            return action;
        }

        public static CombatActionState WithComboIndex(this CombatActionState action, byte comboIndex)
        {
            action.ComboIndex = comboIndex;

            return action;
        }

        public static CombatActionState WithLockedYaw(this CombatActionState action, float lockedYaw)
        {
            action.LockedYaw = lockedYaw;

            return action;
        }

        public static CombatActionState WithRequestId(this CombatActionState action, ushort requestId)
        {
            action.RequestId = requestId;

            return action;
        }

        public static CombatActionState WithPhase(CombatActionState action, CombatActionPhase phase, uint startedAtTick, int durationTicks)
        {
            action.PhaseIndex = (byte)phase;
            action.PhaseStartedAtTick = startedAtTick;
            action.PhaseEndsAtTick = startedAtTick + (uint)durationTicks;

            return action;
        }

        /// <summary>Замах, активная фаза, отход — и конец действия.</summary>
        public static CombatActionState AdvanceStrike(CombatActionState action, uint tick, int activeTicks, int recoveryTicks)
        {
            if (IsPhaseOver(action, tick) == false)
                return action;

            uint nextTick = tick + 1u;

            return (CombatActionPhase)action.PhaseIndex switch
            {
                CombatActionPhase.Windup => WithPhase(action, CombatActionPhase.Active, nextTick, activeTicks),

                CombatActionPhase.Active => WithPhase(action, CombatActionPhase.Recovery, nextTick, recoveryTicks),

                _ => Ended(action)
            };
        }

        /// <summary>Фазы боевого действия по его definition: замах, активная фаза, отход, фиксация — и конец.</summary>
        /// <remarks>Фиксации с нулём тиков нет: такое действие кончается отходом.</remarks>
        public static CombatActionState AdvanceAction(CombatActionState action, uint tick, CombatActionDefinition definition)
        {
            if (definition == null)
                return Ended(action);

            bool isRecoveryOver = action.PhaseIndex == (byte)CombatActionPhase.Recovery && IsPhaseOver(action, tick);
            bool hasFinish = CombatActionTimeline.HasPhase(definition, ActionTriggerPhase.Finish);

            if (isRecoveryOver && hasFinish)
                return WithPhase(action, CombatActionPhase.Finish, tick + 1u, definition.FinishTicks);

            return AdvanceStrike(action, tick, definition.ActiveTicks, definition.RecoveryTicks);
        }

        /// <summary>Снимает прерывание, когда его срок вышел.</summary>
        public static CombatActionState AdvanceStagger(CombatActionState action, uint tick)
        {
            bool isStaggerOver = IsStaggered(action) && IsPhaseOver(action, tick);

            return isStaggerOver ? Ended(action) : action;
        }

        /// <summary>Действие кончилось своим чередом: покой, и помнится только номер запуска.</summary>
        public static CombatActionState Ended(CombatActionState action)
        {
            return new CombatActionState
            {
                ActionInstanceId = action.ActionInstanceId
            };
        }

        /// <summary>Действие оборвано до конца, и новое можно начать сразу.</summary>
        /// <remarks>
        /// Прежний запуск, курс и заявленный тик остаются: по ним отображение узнаёт, какую позу
        /// оборвали, и гасит её, а не бросает на одном кадре.
        /// </remarks>
        public static CombatActionState EndedEarly(CombatActionState action, uint tick)
        {
            return Interrupted(action, CombatActionPhase.Neutral, tick, tick);
        }

        /// <summary>Действие оборвано, и до конца срока новое начать нельзя.</summary>
        /// <remarks>Повторное прерывание срок не укорачивает: выигрывает более позднее окончание.</remarks>
        public static CombatActionState Staggered(CombatActionState action, uint tick, int durationTicks)
        {
            uint endsAtTick = tick + (uint)durationTicks;

            if (IsStaggered(action))
                endsAtTick = math.max(endsAtTick, action.PhaseEndsAtTick);

            return Interrupted(action, CombatActionPhase.Stagger, tick, endsAtTick);
        }

        public static CombatActionState Died(CombatActionState action, uint tick)
        {
            return new CombatActionState
            {
                PhaseIndex = (byte)CombatActionPhase.Dead,
                PhaseStartedAtTick = tick,
                ActionInstanceId = action.ActionInstanceId
            };
        }

        private static CombatActionState Interrupted(CombatActionState action, CombatActionPhase phase, uint tick, uint endsAtTick)
        {
            action.ActionId = (ushort)CombatActionId.None;
            action.DefinitionId = NO_DEFINITION;
            action.PhaseIndex = (byte)phase;
            action.PhaseStartedAtTick = tick;
            action.PhaseEndsAtTick = endsAtTick;
            action.ComboIndex = 0;

            return action;
        }
    }
}
