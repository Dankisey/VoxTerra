#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    public enum CombatantShapeMode : byte
    {
        Off,
        Hitboxes,
        Collision,
        All
    }
}
#endif
