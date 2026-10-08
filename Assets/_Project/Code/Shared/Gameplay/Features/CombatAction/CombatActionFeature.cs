using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>Боевые действия: удары и способности выпускают эффекты своих инструкций — источник эффектов после движения.</summary>
    /// <remarks>
    /// История поз для лаг-компенсации пишется первой: инструкции спрашивают её о тике своего шага,
    /// и шаг текущего тика обязан уже лежать в ней. Приземление запоминается до выпуска: инструкция
    /// на него срабатывает в тот же тик. Память попаданий снимается после выпуска, когда
    /// действие, которому она принадлежала, уже кончилось.
    /// </remarks>
    public sealed class CombatActionFeature : Feature
    {
        public CombatActionFeature(SystemsFactory systems) : base(nameof(CombatActionFeature))
        {
            Add(systems.Get<ResolvePlayerHitboxesSystem>());
            Add(systems.Get<ResolveMobHitboxesSystem>());
            Add(systems.Get<RecordCombatHistorySystem>());
            Add(systems.Get<TrackActionGroundContactSystem>());
            Add(systems.Get<AimMobRangedAttacksSystem>());
            Add(systems.Get<FireActionInstructionsSystem>());
            Add(systems.Get<DestroyExpiredActionHitRecordsSystem>());
        }
    }
}
