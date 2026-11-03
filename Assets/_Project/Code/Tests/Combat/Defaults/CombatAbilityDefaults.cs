using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat.Defaults
{
    internal sealed class CombatAbilityDefaults
    {
        private const float KNIFE_DAMAGE = 18f;

        private const float KNIFE_SPEED = 30f;
        private const float KNIFE_GRAVITY = -4f;
        private const float KNIFE_RADIUS = 0.05f;
        private const int KNIFE_LIFETIME_TICKS = 144;
        private const float KNIFE_MAX_SUBSTEP = 0.5f;

        private const int KICK_WINDUP_TICKS = 5;
        private const int KICK_ACTIVE_TICKS = 2;
        private const int KICK_RECOVERY_TICKS = 12;
        private const int KICK_COOLDOWN_TICKS = 120;
        private const int KICK_CHARGES = 1;

        private const float KICK_REACH = 1.925f;
        private const float KICK_ANGLE_DEGREES = 70f;
        private const float KICK_HIT_HEIGHT = 1.5355f;
        private const float KICK_DAMAGE = 10f;
        private const int KICK_STAGGER_TICKS = 12;
        private const int KICK_MAX_TARGETS = 2;

        private const float KICK_KNOCKBACK = 23f;
        private const int KNIFE_THROW_WINDUP_TICKS = 6;
        private const int KNIFE_THROW_ACTIVE_TICKS = 1;
        private const int KNIFE_THROW_RECOVERY_TICKS = 10;
        private const int KNIFE_THROW_COOLDOWN_TICKS = 60;
        private const int KNIFE_THROW_CHARGES = 2;

        private const float KNIFE_THROW_DISTANCE = 25f;
        private const int BATTLE_CRY_WINDUP_TICKS = 8;
        private const int BATTLE_CRY_ACTIVE_TICKS = 1;
        private const int BATTLE_CRY_RECOVERY_TICKS = 14;
        private const int BATTLE_CRY_COOLDOWN_TICKS = 450;
        private const int BATTLE_CRY_CHARGES = 1;
        private const bool BATTLE_CRY_INCLUDES_SELF = true;

        private const float BATTLE_CRY_RADIUS = 8f;
        private const int SECOND_WIND_WINDUP_TICKS = 7;
        private const int SECOND_WIND_ACTIVE_TICKS = 1;
        private const int SECOND_WIND_RECOVERY_TICKS = 14;
        private const int SECOND_WIND_COOLDOWN_TICKS = 600;
        private const int SECOND_WIND_CHARGES = 1;
        private const float SECOND_WIND_HEAL = 35f;
        private const int MARK_WINDUP_TICKS = 5;
        private const int MARK_ACTIVE_TICKS = 1;
        private const int MARK_RECOVERY_TICKS = 9;
        private const int MARK_COOLDOWN_TICKS = 240;
        private const int MARK_CHARGES = 1;

        private const float MARK_REACH = 12f;

        private const int LEAP_WINDUP_TICKS = 4;
        private const int LEAP_ACTIVE_TICKS = 1;
        private const int LEAP_RECOVERY_TICKS = 12;
        private const int LEAP_COOLDOWN_TICKS = 240;
        private const int LEAP_CHARGES = 1;

        private const float LEAP_SPEED = 14f;
        private const float LEAP_LIFT_SHARE = 0.75f;
        private const bool LEAP_AWAY_FROM_AIM = true;
        private const int SMOKE_SCREEN_WINDUP_TICKS = 4;
        private const int SMOKE_SCREEN_ACTIVE_TICKS = 1;
        private const int SMOKE_SCREEN_RECOVERY_TICKS = 11;
        private const int SMOKE_SCREEN_COOLDOWN_TICKS = 360;
        private const int SMOKE_SCREEN_CHARGES = 1;

        private const float SMOKE_RADIUS = 2.5f;
        private const float SMOKE_HEIGHT = 2.5f;
        private const bool SMOKE_FIRES_ON_SPAWN = false;
        private const bool SMOKE_AFFECTS_OWNER = false;
        private const int TRAP_WINDUP_TICKS = 6;
        private const int TRAP_ACTIVE_TICKS = 1;
        private const int TRAP_RECOVERY_TICKS = 12;
        private const int TRAP_COOLDOWN_TICKS = 300;
        private const int TRAP_CHARGES = 2;

        private const float TRAP_RADIUS = 2f;
        private const float TRAP_HEIGHT = 2f;
        private const int TRAP_LIFETIME_TICKS = 300;
        private const int TRAP_PERIOD_TICKS = 15;
        private const float TRAP_DAMAGE = 6f;
        private const bool TRAP_DAMAGE_IS_INDIRECT = true;

        private const float TRAP_THROW_DISTANCE = 10f;

        private const float TRAP_DART_SPEED = 20f;
        private const float TRAP_DART_GRAVITY = -4f;
        private const float TRAP_DART_RADIUS = 0.1f;
        private const int TRAP_DART_LIFETIME_TICKS = 270;
        private const float TRAP_DART_MAX_SUBSTEP = 0.5f;
        private const bool TRAP_DART_HITS_CHARACTERS = false;

        private const int PARRY_WINDUP_TICKS = 6;
        private const int PARRY_ACTIVE_TICKS = 1;

        private const int PARRY_RECOVERY_TICKS = 29;
        private const int PARRY_COOLDOWN_TICKS = 180;
        private const int PARRY_CHARGES = 1;

        private readonly CombatDefinitionFactory _factory;
        private readonly AbilityDefinition.AbilityDefinitionCreator _abilityDefinitionCreator;
        private readonly ProjectileDefinition.ProjectileDefinitionCreator _projectileDefinitionCreator;
        private readonly ZoneDefinition.ZoneDefinitionCreator _zoneDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatAbilityDefaults(CombatDefinitionFactory factory)
        {
            _abilityDefinitionCreator = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>();
            _projectileDefinitionCreator = _testComposition.Get<ProjectileDefinition.ProjectileDefinitionCreator>();
            _zoneDefinitionCreator = _testComposition.Get<ZoneDefinition.ZoneDefinitionCreator>();
            _factory = factory;
        }

        public ProjectileDefinition CreateKnife(ushort id, DamageTypeDefinition physical)
        {
            ProjectileDefinition knife = _projectileDefinitionCreator.Create(
                id,
                KNIFE_SPEED,
                KNIFE_GRAVITY,
                KNIFE_RADIUS,
                new DamageCombatEffectData(KNIFE_DAMAGE, physical)
            )
                .WithLifetimeTicks(KNIFE_LIFETIME_TICKS)
                .WithMaxSubstep(KNIFE_MAX_SUBSTEP);

            return _factory.AssignName(knife, "Knife");
        }

        public ZoneDefinition CreateTrapZone(ushort id, DamageTypeDefinition physical, StatusDefinition slow)
        {
            ZoneDefinition trapZone = _zoneDefinitionCreator.Create(
                id,
                TRAP_RADIUS,
                TRAP_HEIGHT,
                TRAP_LIFETIME_TICKS,
                TRAP_PERIOD_TICKS
            )
                .WithStayEffects(
                    new DamageCombatEffectData(TRAP_DAMAGE, physical, TRAP_DAMAGE_IS_INDIRECT),
                    new ApplyStatusCombatEffectData(slow)
                );

            return _factory.AssignName(trapZone, "Trap");
        }

        public ZoneDefinition CreateSmokeZone(ushort id, int durationTicks)
        {
            ZoneDefinition smokeZone = _zoneDefinitionCreator.Create(
                id,
                SMOKE_RADIUS,
                SMOKE_HEIGHT,
                durationTicks,
                durationTicks
            )
                .WithFiresOnSpawn(SMOKE_FIRES_ON_SPAWN)
                .WithSide(CombatTargetSide.Enemies)
                .WithAffectsOwner(SMOKE_AFFECTS_OWNER)
                .WithMaxTargets(CombatRuntimeLimits.TARGET_CAPACITY);

            return _factory.AssignName(smokeZone, "Smoke");
        }

        public ProjectileDefinition CreateTrapDart(ushort id, ZoneDefinition trapZone)
        {
            ProjectileDefinition trapDart = _projectileDefinitionCreator.Create(
                id,
                TRAP_DART_SPEED,
                TRAP_DART_GRAVITY,
                TRAP_DART_RADIUS,
                new SpawnZoneCombatEffectData(trapZone)
            )
                .WithLifetimeTicks(TRAP_DART_LIFETIME_TICKS)
                .WithMaxSubstep(TRAP_DART_MAX_SUBSTEP)
                .WithHitsCharacters(TRAP_DART_HITS_CHARACTERS);

            return _factory.AssignName(trapDart, "TrapDart");
        }

        public AbilityDefinition CreateKick(ushort id, DamageTypeDefinition physical)
        {
            CombatHitShapeDefinition kickSector = _factory.CreateForwardSector(KICK_REACH, KICK_ANGLE_DEGREES, KICK_HIT_HEIGHT);

            AbilityDefinition kick = _abilityDefinitionCreator.Create(
                id,
                new TargetsInVolumeCombatTargetingData(kickSector, KICK_MAX_TARGETS),
                new DamageCombatEffectData(KICK_DAMAGE, physical),
                new KnockbackCombatEffectData(KICK_KNOCKBACK),
                new StaggerCombatEffectData(KICK_STAGGER_TICKS)
            )
                .WithCooldownTicks(KICK_COOLDOWN_TICKS)
                .WithMaxCharges(KICK_CHARGES)
                .WithWindupTicks(KICK_WINDUP_TICKS)
                .WithActiveTicks(KICK_ACTIVE_TICKS)
                .WithRecoveryTicks(KICK_RECOVERY_TICKS);

            return _factory.AssignName(kick, "Kick");
        }

        public AbilityDefinition CreateKnifeThrow(ushort id, ProjectileDefinition knife)
        {
            AbilityDefinition knifeThrow = _abilityDefinitionCreator.Create(
                id,
                new DirectionCombatTargetingData(KNIFE_THROW_DISTANCE),
                new SpawnProjectileCombatEffectData(knife)
            )
                .WithCooldownTicks(KNIFE_THROW_COOLDOWN_TICKS)
                .WithMaxCharges(KNIFE_THROW_CHARGES)
                .WithWindupTicks(KNIFE_THROW_WINDUP_TICKS)
                .WithActiveTicks(KNIFE_THROW_ACTIVE_TICKS)
                .WithRecoveryTicks(KNIFE_THROW_RECOVERY_TICKS);

            return _factory.AssignName(knifeThrow, "KnifeThrow");
        }

        public AbilityDefinition CreateBattleCry(ushort id, StatusDefinition inspiration)
        {
            RadialAroundSelfCombatTargetingData alliesAround = new RadialAroundSelfCombatTargetingData(
                BATTLE_CRY_RADIUS,
                CombatRuntimeLimits.TARGET_CAPACITY,
                CombatTargetSide.Allies,
                BATTLE_CRY_INCLUDES_SELF
            );

            AbilityDefinition battleCry = _abilityDefinitionCreator.Create(
                id,
                alliesAround,
                new ApplyStatusCombatEffectData(inspiration)
            )
                .WithCooldownTicks(BATTLE_CRY_COOLDOWN_TICKS)
                .WithMaxCharges(BATTLE_CRY_CHARGES)
                .WithWindupTicks(BATTLE_CRY_WINDUP_TICKS)
                .WithActiveTicks(BATTLE_CRY_ACTIVE_TICKS)
                .WithRecoveryTicks(BATTLE_CRY_RECOVERY_TICKS);

            return _factory.AssignName(battleCry, "BattleCry");
        }

        public AbilityDefinition CreateSecondWind(ushort id)
        {
            AbilityDefinition secondWind = _abilityDefinitionCreator.Create(
                id,
                new SelfCombatTargetingData(),
                new HealCombatEffectData(SECOND_WIND_HEAL),
                new CleanseCombatEffectData()
            )
                .WithCooldownTicks(SECOND_WIND_COOLDOWN_TICKS)
                .WithMaxCharges(SECOND_WIND_CHARGES)
                .WithWindupTicks(SECOND_WIND_WINDUP_TICKS)
                .WithActiveTicks(SECOND_WIND_ACTIVE_TICKS)
                .WithRecoveryTicks(SECOND_WIND_RECOVERY_TICKS);

            return _factory.AssignName(secondWind, "SecondWind");
        }

        public AbilityDefinition CreateMark(ushort id, StatusDefinition markStatus)
        {
            AbilityDefinition mark = _abilityDefinitionCreator.Create(
                id,
                new AimedTargetCombatTargetingData(MARK_REACH),
                new ApplyStatusCombatEffectData(markStatus)
            )
                .WithCooldownTicks(MARK_COOLDOWN_TICKS)
                .WithMaxCharges(MARK_CHARGES)
                .WithWindupTicks(MARK_WINDUP_TICKS)
                .WithActiveTicks(MARK_ACTIVE_TICKS)
                .WithRecoveryTicks(MARK_RECOVERY_TICKS);

            return _factory.AssignName(mark, "Mark");
        }

        public AbilityDefinition CreateLeap(ushort id, StatusDefinition leapInvulnerability)
        {
            AbilityDefinition leap = _abilityDefinitionCreator.Create(
                id,
                new SelfCombatTargetingData(),
                new ApplyStatusCombatEffectData(leapInvulnerability)
            )
                .WithCooldownTicks(LEAP_COOLDOWN_TICKS)
                .WithMaxCharges(LEAP_CHARGES)
                .WithWindupTicks(LEAP_WINDUP_TICKS)
                .WithActiveTicks(LEAP_ACTIVE_TICKS)
                .WithRecoveryTicks(LEAP_RECOVERY_TICKS)
                .WithSelfImpulse(new AbilitySelfImpulse(LEAP_SPEED, LEAP_LIFT_SHARE, LEAP_AWAY_FROM_AIM));

            return _factory.AssignName(leap, "Leap");
        }

        public AbilityDefinition CreateSmokeScreen(
            ushort id,
            StatusDefinition smokeInvulnerability,
            StatusDefinition invisibility,
            ZoneDefinition smokeZone
        )
        {
            AbilityDefinition smokeScreen = _abilityDefinitionCreator.Create(
                id,
                new SelfCombatTargetingData(),
                new ApplyStatusCombatEffectData(smokeInvulnerability),
                new ApplyStatusCombatEffectData(invisibility),
                new SpawnZoneCombatEffectData(smokeZone)
            )
                .WithCooldownTicks(SMOKE_SCREEN_COOLDOWN_TICKS)
                .WithMaxCharges(SMOKE_SCREEN_CHARGES)
                .WithWindupTicks(SMOKE_SCREEN_WINDUP_TICKS)
                .WithActiveTicks(SMOKE_SCREEN_ACTIVE_TICKS)
                .WithRecoveryTicks(SMOKE_SCREEN_RECOVERY_TICKS);

            return _factory.AssignName(smokeScreen, "SmokeScreen");
        }

        public AbilityDefinition CreateTrap(ushort id, ProjectileDefinition trapDart)
        {
            AbilityDefinition trap = _abilityDefinitionCreator.Create(
                id,
                new DirectionCombatTargetingData(TRAP_THROW_DISTANCE),
                new SpawnProjectileCombatEffectData(trapDart)
            )
                .WithCooldownTicks(TRAP_COOLDOWN_TICKS)
                .WithMaxCharges(TRAP_CHARGES)
                .WithWindupTicks(TRAP_WINDUP_TICKS)
                .WithActiveTicks(TRAP_ACTIVE_TICKS)
                .WithRecoveryTicks(TRAP_RECOVERY_TICKS);

            return _factory.AssignName(trap, "Trap");
        }

        public AbilityDefinition CreateParry(ushort id, StatusDefinition parryWindow)
        {
            AbilityDefinition parry = _abilityDefinitionCreator.Create(
                id,
                new SelfCombatTargetingData(),
                new ApplyStatusCombatEffectData(parryWindow)
            )
                .WithCooldownTicks(PARRY_COOLDOWN_TICKS)
                .WithMaxCharges(PARRY_CHARGES)
                .WithWindupTicks(PARRY_WINDUP_TICKS)
                .WithActiveTicks(PARRY_ACTIVE_TICKS)
                .WithRecoveryTicks(PARRY_RECOVERY_TICKS);

            return _factory.AssignName(parry, "Parry");
        }
    }
}
