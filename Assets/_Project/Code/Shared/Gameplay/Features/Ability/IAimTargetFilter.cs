using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Годится ли тот, кто стоит под перекрестием, в цель способности этой стороны.</summary>
    /// <remarks>
    /// Шаг владельца других сущностей не видит, поэтому спрашивает это у моста. При переигрывании
    /// прошлых тиков ответ даётся по нынешним командам: они меняются редко, и откат это переживёт.
    /// </remarks>
    public interface IAimTargetFilter
    {
        bool Accepts(uint targetNetworkId, CombatTargetSide side);
    }
}
