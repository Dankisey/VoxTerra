using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    /// <summary>Сравнивает типовые признаки существ, которые могут пользоваться общей очередью.</summary>
    /// <remarks>Чистый расчёт над настройками вида; фактические габариты и временная посадка класс стаи не меняют.</remarks>
    public static class PackCompatibility
    {
        public static bool AreCompatible(MobSpeciesDefinition left, MobSpeciesDefinition right)
        {
            bool hasBehaviours = left != null && right != null && left.Behaviour != null && right.Behaviour != null;

            if (hasBehaviours == false)
                return false;

            bool hasSameMovement = left.Locomotion == right.Locomotion;
            bool hasSameBox = left.TypicalBox == right.TypicalBox;
            bool hasSameReach = left.Behaviour.AttackReach == right.Behaviour.AttackReach;
            bool needsSwimming = left.Locomotion == MobLocomotion.Ground;
            bool hasSameSwimming = needsSwimming == false || left.CanSwim == right.CanSwim;

            return hasSameMovement && hasSameBox && hasSameReach && hasSameSwimming;
        }
    }
}
