using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Годится ли тот, кто стоит под перекрестием, в цель способности этой стороны.</summary>
    /// <remarks>
    /// Шаг сам других сущностей не обходит и спрашивает это снаружи: у владельца ответ дают зеркала, куда стороны кладёт репликатор. При переигрывании
    /// прошлых тиков ответ даётся по нынешним командам: они меняются редко, и откат это переживёт.
    /// </remarks>
    public interface IAimTargetFilter
    {
        bool Accepts(uint targetNetworkId, CombatTargetSide side);
    }
}
