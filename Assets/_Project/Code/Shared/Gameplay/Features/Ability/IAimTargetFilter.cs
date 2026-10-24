using _Project.Code.Shared.Combat.Targeting;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    public interface IAimTargetFilter
    {
        bool Accepts(uint targetNetworkId, CombatTargetSide side);
    }
}
