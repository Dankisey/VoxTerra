using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Показывает атаку существа его телом: находит позу действия и ведёт к ней тело по кадрам.</summary>
    /// <remarks>
    /// Позу называет запись каталога отображения действий, длины фаз — боевой каталог, а где сейчас
    /// действие — поля моста: номер определения, фаза и тик её начала в общей оси сети. Поза поэтому
    /// функция от тика, и зритель, увидевший фазу на пол-пинга позже, видит тот же укус позже.
    ///
    /// Выпад тела — часть позы, а не отдельный механизм: тело сдвигается под сетевым корнем вдоль
    /// курса, и шагатель переставляет лапы по смещению, как при настоящем рывке. Целится перекрестие
    /// и бьёт сервер по сетевому корню, а не по телу.
    /// </remarks>
    public sealed class MobAttackPoser
    {
        private const int NO_TICKS = 0;

        private readonly CombatCatalog _combat;
        private readonly ActionPresentationCatalog _presentation;
        private readonly ISimulationClock _clock;
        private readonly MobAttackPoseSettings _settings;

        public MobAttackPoser(
            CombatCatalog combat,
            ActionPresentationCatalog presentation,
            ISimulationClock clock,
            MobAttackPoseSettings settings
        )
        {
            _combat = combat;
            _presentation = presentation;
            _clock = clock;
            _settings = settings;
        }

        /// <summary>Ведёт тело к позе текущего действия. Зовётся до шагателя: он берёт скорость по смещению тела.</summary>
        public void Advance(
            CreatureBody body,
            ushort actionDefinitionId,
            CombatActionPhase phase,
            uint phaseStartedAtTick,
            float deltaTime
        )
        {
            CreatureActionPose wanted = WantedPoseOf(actionDefinitionId, phase, phaseStartedAtTick, _clock.Tick, _clock.Alpha);

            body.ActionPose = CreatureActionPose.Smoothed(body.ActionPose, wanted, deltaTime, _settings.TimeConstant);
            body.Root.transform.localPosition = Vector3.forward * body.ActionPose.BodyForward;
        }

        /// <summary>Поза, в которой тело должно быть на этом тике. Нет позы у действия — стойка.</summary>
        public CreatureActionPose WantedPoseOf(
            ushort actionDefinitionId,
            CombatActionPhase phase,
            uint phaseStartedAtTick,
            uint tick,
            float alpha
        )
        {
            bool isShown = _combat != null && _presentation != null && CreatureBiteMotion.IsShownIn(phase);

            if (isShown == false)
                return CreatureActionPose.Stance;

            CombatActionDefinition action = _combat.Definitions.ActionById(actionDefinitionId);
            bool hasPose = _presentation.TryGetPose(action, out CreatureBiteAnimation bite) && bite.HasMotion;
            int phaseTicks = ActionMotionFinder.PhaseTicksOf(action, phase);

            if (hasPose == false || phaseTicks <= NO_TICKS)
                return CreatureActionPose.Stance;

            float progress = math.saturate(ElapsedSince(phaseStartedAtTick, tick, alpha) / phaseTicks);

            return CreatureBiteMotion.Evaluate(bite, phase, progress);
        }

        /// <remarks>Тик раньше начала фазы — обычное дело у зрителя: поза стоит в её начале.</remarks>
        private static float ElapsedSince(uint startTick, uint tick, float alpha)
        {
            return tick < startTick ? 0f : tick - startTick + math.saturate(alpha);
        }
    }
}
