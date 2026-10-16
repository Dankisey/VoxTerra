using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Tests.Combat.Defaults
{
    /// <summary>Собирает боевой каталог для тестов из тематических рецептов с едиными ID и ссылками.</summary>
    /// <remarks>Статическая фабрика задаёт изолированные тестовые данные без зависимости от рабочего баланса.</remarks>
    public static class CombatCatalogDefaults
    {
        /// <summary>Имя статуса в тестовом наборе определений.</summary>
        public const string RETURN_HOME_SHIELD_NAME = "ReturnHomeShield";

        /// <summary>Собирает весь боевой контент в памяти и связывает его ссылками.</summary>
        /// <remarks>
        /// Порядок — порядок зависимостей: снаряд существует раньше лука, который его выпускает,
        /// зона — раньше снаряда, который её ставит. Тесты получают один связанный граф в памяти.
        /// </remarks>
        public static CombatCatalogData CreateBaseline()
        {
            CombatDefinitionFactory factory = new CombatDefinitionFactory();
            CombatStatDefaults stats = new CombatStatDefaults(factory);
            CombatStatusDefaults statuses = new CombatStatusDefaults(factory);
            CombatWeaponDefaults weapons = new CombatWeaponDefaults(factory);
            CombatAbilityDefaults abilities = new CombatAbilityDefaults(factory);
            CreatureCombatDefaults creatures = new CreatureCombatDefaults(factory);

            DamageTypeDefinition physical = factory.AssignName(
                DamageTypeDefinition.Create(CombatContentIds.DamageTypes.PHYSICAL),
                "Physical"
            );

            StatDefinition health = stats.CreateHealth(CombatContentIds.Stats.HEALTH);
            StatDefinition stamina = stats.CreateStamina(CombatContentIds.Stats.STAMINA);
            StatDefinition moveSpeed = stats.CreateMoveSpeed(CombatContentIds.Stats.MOVE_SPEED);
            StatDefinition damageDealt = stats.CreateDamageDealt(CombatContentIds.Stats.DAMAGE_DEALT);
            StatDefinition damageTaken = stats.CreateDamageTaken(CombatContentIds.Stats.DAMAGE_TAKEN);
            StatDefinition swimSpeedShare = stats.CreateSwimSpeedShare(CombatContentIds.Stats.SWIM_SPEED_SHARE);
            StatDefinition maxBreath = stats.CreateMaxBreath(CombatContentIds.Stats.MAX_BREATH);

            EffectSetDefinition parryStagger = statuses.CreateParryReply(CombatContentIds.EffectSets.PARRY_STAGGER);
            EffectSetDefinition gliderHitStagger = statuses.CreateGliderHitReply(CombatContentIds.EffectSets.GLIDER_HIT_STAGGER);

            StatusDefinition burn = statuses.CreateBurn(CombatContentIds.Statuses.BURN, physical);
            StatusDefinition inspiration = statuses.CreateInspiration(CombatContentIds.Statuses.INSPIRATION, damageDealt, moveSpeed);
            StatusDefinition markStatus = statuses.CreateMarkStatus(CombatContentIds.Statuses.MARK, damageTaken);
            StatusDefinition leapInvulnerability = statuses.CreateLeapInvulnerability(CombatContentIds.Statuses.LEAP_INVULNERABILITY);
            StatusDefinition smokeInvulnerability = statuses.CreateSmokeInvulnerability(CombatContentIds.Statuses.SMOKE_INVULNERABILITY);
            StatusDefinition invisibility = statuses.CreateInvisibility(CombatContentIds.Statuses.INVISIBILITY);
            StatusDefinition parryWindow = statuses.CreateParryWindow(CombatContentIds.Statuses.PARRY_WINDOW, parryStagger);
            StatusDefinition slow = statuses.CreateSlow(CombatContentIds.Statuses.SLOW, moveSpeed);
            StatusDefinition dodgeIframes = statuses.CreateDodgeIframes(CombatContentIds.Statuses.DODGE_IFRAMES);
            StatusDefinition spawnProtection = statuses.CreateSpawnProtection(CombatContentIds.Statuses.SPAWN_PROTECTION);
            StatusDefinition returnHomeShield = statuses.CreateReturnHomeShield(
                CombatContentIds.Statuses.RETURN_HOME_SHIELD,
                RETURN_HOME_SHIELD_NAME
            );

            ProjectileDefinition arrow = weapons.CreateArrow(CombatContentIds.Projectiles.ARROW, physical);
            ProjectileDefinition knife = abilities.CreateKnife(CombatContentIds.Projectiles.KNIFE, physical);
            ZoneDefinition trapZone = abilities.CreateTrapZone(CombatContentIds.Zones.TRAP, physical, slow);
            ZoneDefinition smokeZone = abilities.CreateSmokeZone(CombatContentIds.Zones.SMOKE, smokeInvulnerability.DurationTicks);
            ProjectileDefinition trapDart = abilities.CreateTrapDart(CombatContentIds.Projectiles.TRAP_DART, trapZone);

            AbilityDefinition kick = abilities.CreateKick(CombatContentIds.Actions.Abilities.KICK, physical);
            AbilityDefinition knifeThrow = abilities.CreateKnifeThrow(CombatContentIds.Actions.Abilities.KNIFE_THROW, knife);
            AbilityDefinition battleCry = abilities.CreateBattleCry(CombatContentIds.Actions.Abilities.BATTLE_CRY, inspiration);
            AbilityDefinition secondWind = abilities.CreateSecondWind(CombatContentIds.Actions.Abilities.SECOND_WIND);
            AbilityDefinition mark = abilities.CreateMark(CombatContentIds.Actions.Abilities.MARK, markStatus);
            AbilityDefinition leap = abilities.CreateLeap(CombatContentIds.Actions.Abilities.LEAP, leapInvulnerability);
            AbilityDefinition smokeScreen = abilities.CreateSmokeScreen(
                CombatContentIds.Actions.Abilities.SMOKE_SCREEN,
                smokeInvulnerability,
                invisibility,
                smokeZone
            );
            AbilityDefinition trap = abilities.CreateTrap(CombatContentIds.Actions.Abilities.TRAP, trapDart);
            AbilityDefinition parry = abilities.CreateParry(CombatContentIds.Actions.Abilities.PARRY, parryWindow);

            CombatActionDefinition firstStrike = weapons.CreateFirstKatanaStrike(CombatContentIds.Actions.Katana.FIRST_STRIKE, physical);
            CombatActionDefinition secondStrike = weapons.CreateSecondKatanaStrike(CombatContentIds.Actions.Katana.SECOND_STRIKE, physical);
            CombatActionDefinition thirdStrike = weapons.CreateThirdKatanaStrike(CombatContentIds.Actions.Katana.THIRD_STRIKE, physical);
            MeleeWeaponDefinition katana = weapons.CreateKatana(CombatContentIds.Weapons.KATANA, firstStrike, secondStrike, thirdStrike);
            CombatActionDefinition bowShot = weapons.CreateBowShot(CombatContentIds.Actions.Bow.SHOT, arrow);
            BowWeaponDefinition bow = weapons.CreateBow(CombatContentIds.Weapons.BOW, bowShot);
            CombatActionDefinition wolfBite = creatures.CreateWolfBite(CombatContentIds.Actions.Creatures.WOLF_BITE, physical);
            CombatActionDefinition goblinBowShot = creatures.CreateGoblinBowShot(CombatContentIds.Actions.Creatures.GOBLIN_BOW_SHOT, arrow);

            StatusDefinition[] allStatuses =
            {
                burn,
                inspiration,
                markStatus,
                leapInvulnerability,
                smokeInvulnerability,
                invisibility,
                parryWindow,
                slow,
                dodgeIframes,
                spawnProtection,
                returnHomeShield
            };

            return new CombatCatalogData(
                new[] { kick, knifeThrow, battleCry, secondWind, mark, leap, smokeScreen, trap, parry },
                allStatuses,
                new[] { health, stamina, moveSpeed, damageDealt, damageTaken, swimSpeedShare, maxBreath },
                new[] { physical },
                new WeaponDefinition[] { katana, bow },
                new[] { arrow, knife, trapDart },
                new[] { trapZone, smokeZone },
                new DodgeDefinition().WithIframeStatus(dodgeIframes),
                new HealthDefinition().WithSpawnProtectionStatus(spawnProtection)
            )
                .WithEffectSets(parryStagger, gliderHitStagger)
                .WithActions(firstStrike, secondStrike, thirdStrike, bowShot, wolfBite, goblinBowShot);
        }
    }
}
