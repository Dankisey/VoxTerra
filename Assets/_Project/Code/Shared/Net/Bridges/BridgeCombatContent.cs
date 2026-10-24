using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.PlayerSimulation;

namespace _Project.Code.Shared.Net.Bridges
{
    internal sealed class BridgeCombatContent
    {
        private readonly CombatCatalog _catalog;
        private readonly DodgeDefinition _dodge;

        public BridgeCombatContent(CombatCatalog catalog)
        {
            _catalog = catalog;
            _dodge = catalog.Definitions.Dodge;
            Katana = catalog.Definitions.MeleeWeaponById((ushort)CombatActionId.Katana);
            Bow = catalog.Definitions.BowWeaponById((ushort)CombatActionId.Bow);
            Aim = catalog.Aim;
        }

        public MeleeWeaponDefinition Katana { get; }

        public BowWeaponDefinition Bow { get; }

        public CombatAimParams Aim { get; }

        public DodgeDefinition Dodge => _dodge ?? DodgeDefinition.Default;

        public int InputBufferTicks => _catalog.Definitions.InputBufferTicks;

        public PlayerCombatContent CreatePlayerContent(GameEntity entity, IAimTargetFilter aimTargets)
        {
            return new PlayerCombatContent(Dodge)
                .WithKatana(Katana)
                .WithBow(Bow)
                .WithAbilities(AbilitiesOf(entity))
                .WithInputBufferTicks((uint)InputBufferTicks)
                .WithAimTargets(aimTargets);
        }

        public AbilitySlots AbilitiesOf(GameEntity entity)
        {
            bool hasLoadout = entity != null
                && entity.isEnabled
                && entity.hasAbilityLoadout;

            if (hasLoadout == false)
                return default(AbilitySlots);

            AbilityLoadoutComponent loadout = entity.abilityLoadout;

            return AbilitySlots.FromCatalog(
                _catalog.Definitions,
                loadout.AbilityOneId,
                loadout.AbilityTwoId,
                loadout.AbilityThreeId
            );
        }
    }
}
