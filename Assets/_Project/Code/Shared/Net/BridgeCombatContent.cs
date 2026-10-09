using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.PlayerSimulation;

namespace _Project.Code.Shared.Net
{
    /// <summary>Боевое содержимое, которое мост получил при связывании с сущностью.</summary>
    /// <remarks>
    /// До связывания отвечает значениями по умолчанию: каталог мосту приходит только
    /// в <c>LinkEntity</c>, потому что <c>[Inject]</c> в объекты FishNet не срабатывает.
    /// </remarks>
    internal sealed class BridgeCombatContent
    {
        public static readonly BridgeCombatContent Unlinked = new BridgeCombatContent();

        /// <summary>Без стата плавания тело плывёт как бежит: доля — множитель, и пустой множитель — единица.</summary>
        private const float FULL_SPEED_SHARE = 1f;

        private readonly CombatCatalog _catalog;
        private readonly DodgeDefinition _dodge;
        private readonly HealthDefinition _health;

        private BridgeCombatContent()
        {
        }

        public BridgeCombatContent(CombatCatalog catalog)
        {
            _catalog = catalog;
            _dodge = catalog.Definitions.Dodge;
            _health = catalog.Definitions.Health;
            Katana = catalog.Definitions.MeleeWeaponById((ushort)CombatActionId.Katana);
            Bow = catalog.Definitions.BowWeaponById((ushort)CombatActionId.Bow);
            Aim = catalog.Aim;
            SwimSpeedShare = CombatStatBuffer.FromDefinitions(catalog.Definitions.Stats).MultiplierOf(CombatStatKind.SwimSpeedShare);
        }

        public MeleeWeaponDefinition Katana { get; }

        public BowWeaponDefinition Bow { get; }

        public CombatAimParams Aim { get; }

        /// <summary>Доля скорости бега в воде до первого снимка: база стата из каталога.</summary>
        public float SwimSpeedShare { get; } = FULL_SPEED_SHARE;

        public DodgeDefinition Dodge => _dodge ?? DodgeDefinition.Default;

        public HealthDefinition Health => _health ?? HealthDefinition.Default;

        public int InputBufferTicks => _catalog != null
            ? _catalog.Definitions.InputBufferTicks
            : CombatCatalogData.DEFAULT_INPUT_BUFFER_TICKS;

        /// <summary>Настройки шага с текущими слотами: набор может измениться после связывания моста.</summary>
        public PlayerCombatContent CreatePlayerContent(GameEntity entity, IAimTargetFilter aimTargets)
        {
            return new PlayerCombatContent(Dodge)
                .WithKatana(Katana)
                .WithBow(Bow)
                .WithAbilities(AbilitiesOf(entity))
                .WithInputBufferTicks((uint)InputBufferTicks)
                .WithAimTargets(aimTargets);
        }

        /// <summary>Способности сущности по её набору: сервер и клиент читают один каталог.</summary>
        public AbilitySlots AbilitiesOf(GameEntity entity)
        {
            bool hasLoadout = _catalog != null
                && entity != null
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
