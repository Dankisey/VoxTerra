using _Project.Code.Shared.Combat.Targeting;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <remarks>
    /// Шаг сам других сущностей не обходит и спрашивает это снаружи. При переигрывании прошлых тиков
    /// ответ даётся по нынешним командам: они меняются редко, и откат это переживёт.
    /// </remarks>
    public interface IAimTargetFilter
    {
        bool Accepts(uint targetNetworkId, CombatTargetSide side);
    }
}
