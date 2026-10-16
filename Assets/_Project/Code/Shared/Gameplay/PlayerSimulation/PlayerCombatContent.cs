using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Ability;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    /// <summary>Боевые определения и правила ввода для одного шага игрока.</summary>
    /// <remarks>
    /// Создаётся явно с определением рывка; default не задаёт рабочие настройки.
    /// Копия хранит ссылки на определения, а не игровой state. Каталог во время сессии не меняется,
    /// но слоты берутся из актуального набора игрока перед каждым шагом, включая replay.
    /// </remarks>
    public readonly struct PlayerCombatContent
    {
        public PlayerCombatContent(DodgeDefinition dodge)
        {
            Dodge = dodge;
            Katana = null;
            Bow = null;
            Abilities = default(AbilitySlots);
            InputBufferTicks = (uint)CombatCatalogData.DEFAULT_INPUT_BUFFER_TICKS;
            AimTargets = null;
        }

        private PlayerCombatContent(
            DodgeDefinition dodge,
            MeleeWeaponDefinition katana,
            BowWeaponDefinition bow,
            AbilitySlots abilities,
            uint inputBufferTicks,
            IAimTargetFilter aimTargets
        )
        {
            Dodge = dodge;
            Katana = katana;
            Bow = bow;
            Abilities = abilities;
            InputBufferTicks = inputBufferTicks;
            AimTargets = aimTargets;
        }

        public DodgeDefinition Dodge { get; }

        public MeleeWeaponDefinition Katana { get; }

        public BowWeaponDefinition Bow { get; }

        public AbilitySlots Abilities { get; }

        public uint InputBufferTicks { get; }

        public IAimTargetFilter AimTargets { get; }

        public PlayerCombatContent WithKatana(MeleeWeaponDefinition katana)
        {
            return new PlayerCombatContent(Dodge, katana, Bow, Abilities, InputBufferTicks, AimTargets);
        }

        public PlayerCombatContent WithBow(BowWeaponDefinition bow)
        {
            return new PlayerCombatContent(Dodge, Katana, bow, Abilities, InputBufferTicks, AimTargets);
        }

        public PlayerCombatContent WithAbilities(AbilitySlots abilities)
        {
            return new PlayerCombatContent(Dodge, Katana, Bow, abilities, InputBufferTicks, AimTargets);
        }

        public PlayerCombatContent WithInputBufferTicks(uint inputBufferTicks)
        {
            return new PlayerCombatContent(Dodge, Katana, Bow, Abilities, inputBufferTicks, AimTargets);
        }

        public PlayerCombatContent WithAimTargets(IAimTargetFilter aimTargets)
        {
            return new PlayerCombatContent(Dodge, Katana, Bow, Abilities, InputBufferTicks, aimTargets);
        }
    }
}
