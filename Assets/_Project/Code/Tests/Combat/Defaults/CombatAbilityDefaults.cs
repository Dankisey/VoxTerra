using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;

namespace _Project.Code.Tests.Combat.Defaults
{
    /// <summary>Рецепты способностей, их снарядов и зон.</summary>
    internal sealed class CombatAbilityDefaults
    {
        private const float KNIFE_DAMAGE = 18f;

        /// <summary>Вылет прямой, без поправки, поэтому нож быстрый и почти плоский.</summary>
        private const float KNIFE_SPEED = 30f;
        private const float KNIFE_GRAVITY = -4f;
        private const float KNIFE_RADIUS = 0.05f;
        private const int KNIFE_LIFETIME_TICKS = 144;
        private const float KNIFE_MAX_SUBSTEP = 0.5f;

        /// <remarks>
        /// Фазы способностей — по правилу ударов катаны: за треть секунды на всё действие поза не читается.
        /// Отход длиннее замаха у всех — именно он делает способность коммитной.
        /// </remarks>
        private const int KICK_WINDUP_TICKS = 5;
        private const int KICK_ACTIVE_TICKS = 2;
        private const int KICK_RECOVERY_TICKS = 12;
        private const int KICK_COOLDOWN_TICKS = 120;
        private const int KICK_CHARGES = 1;

        /// <remarks>
        /// Конус чуть дальше выноса стопы: цель засчитывается объёмом, и конус по самой стопе
        /// дал бы пинок сквозь стоящего вплотную. Покрытие конуса движением стопы стережёт тест.
        /// Высота ниже, чем у катаны: пинают в корпус.
        /// </remarks>
        private const float KICK_REACH = 1.4f;
        private const float KICK_ANGLE_DEGREES = 70f;
        private const float KICK_HIT_HEIGHT = 1.4f;
        private const float KICK_DAMAGE = 10f;
        private const int KICK_STAGGER_TICKS = 12;
        private const int KICK_MAX_TARGETS = 2;

        /// <remarks>
        /// Самое сильное отталкивание в наборе: классу с луком пинок разрывает дистанцию.
        /// </remarks>
        private const float KICK_KNOCKBACK = 23f;
        private const int KNIFE_THROW_WINDUP_TICKS = 6;
        private const int KNIFE_THROW_ACTIVE_TICKS = 1;
        private const int KNIFE_THROW_RECOVERY_TICKS = 10;
        private const int KNIFE_THROW_COOLDOWN_TICKS = 60;
        private const int KNIFE_THROW_CHARGES = 2;

        /// <remarks>
        /// Дальность прицела, а не предел броска: за близкой точкой нож уходит вбок от луча прицела.
        /// Двадцать пять метров держат линию броска почти параллельной лучу и лежат в пределах полёта ножа.
        /// </remarks>
        private const float KNIFE_THROW_DISTANCE = 25f;
        private const int BATTLE_CRY_WINDUP_TICKS = 8;
        private const int BATTLE_CRY_ACTIVE_TICKS = 1;
        private const int BATTLE_CRY_RECOVERY_TICKS = 14;
        private const int BATTLE_CRY_COOLDOWN_TICKS = 450;
        private const int BATTLE_CRY_CHARGES = 1;
        private const bool BATTLE_CRY_INCLUDES_SELF = true;

        /// <remarks>
        /// Восемь метров — примерно длина боевой площадки. Десять секунд: короче — союзник не успеет
        /// воспользоваться, длиннее — клич перестаёт быть моментом, ради которого его берегут.
        /// </remarks>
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

        /// <remarks>
        /// Метка берёт цель под перекрестием, а не узким сектором от ступней по курсу: камера сидит у плеча,
        /// и цель под прицелом в такой сектор не попадает.
        /// </remarks>
        private const float MARK_REACH = 12f;

        /// <remarks>
        /// У скачка замах короткий: это движение спасения. Отход длинный, потому что персонаж
        /// всё это время ещё летит.
        /// </remarks>
        private const int LEAP_WINDUP_TICKS = 4;
        private const int LEAP_ACTIVE_TICKS = 1;
        private const int LEAP_RECOVERY_TICKS = 12;
        private const int LEAP_COOLDOWN_TICKS = 240;
        private const int LEAP_CHARGES = 1;

        /// <remarks>
        /// Назад от прицела — уходят, глядя на противника; высоко — плоский уход читается рывком по земле.
        /// В воздухе горизонталь не затухает: апогей <c>(speed · lift)² / (2 · |g|)</c>, унос <c>2 · lift · speed² / |g|</c>.
        /// Неуязвимость на половину подъёма: без неё отскок опаздывает на удар.
        /// </remarks>
        private const float LEAP_SPEED = 14f;
        private const float LEAP_LIFT_SHARE = 0.75f;
        private const bool LEAP_AWAY_FROM_AIM = true;
        private const int SMOKE_SCREEN_WINDUP_TICKS = 4;
        private const int SMOKE_SCREEN_ACTIVE_TICKS = 1;
        private const int SMOKE_SCREEN_RECOVERY_TICKS = 11;
        private const int SMOKE_SCREEN_COOLDOWN_TICKS = 360;
        private const int SMOKE_SCREEN_CHARGES = 1;

        /// <remarks>
        /// Облако — зона без эффектов, индикатор окна неуязвимости. Зоной, а не клиентской вспышкой:
        /// зрители видят облако там, где оно стоит, а не там, где исполнитель.
        /// </remarks>
        private const float SMOKE_RADIUS = 2.5f;
        private const float SMOKE_HEIGHT = 2.5f;
        private const bool SMOKE_FIRES_ON_SPAWN = false;
        private const bool SMOKE_AFFECTS_OWNER = false;
        private const int TRAP_WINDUP_TICKS = 6;
        private const int TRAP_ACTIVE_TICKS = 1;
        private const int TRAP_RECOVERY_TICKS = 12;
        private const int TRAP_COOLDOWN_TICKS = 300;
        private const int TRAP_CHARGES = 2;

        /// <remarks>
        /// Ловушка не про урон, а про то, чтобы через неё не пошли: замедление держится чуть дольше периода зоны,
        /// и вышедший восстанавливает скорость сам. Урон непрямой — невидимость он не снимает.
        /// </remarks>
        private const float TRAP_RADIUS = 2f;
        private const float TRAP_HEIGHT = 2f;
        private const int TRAP_LIFETIME_TICKS = 300;
        private const int TRAP_PERIOD_TICKS = 15;
        private const float TRAP_DAMAGE = 6f;
        private const bool TRAP_DAMAGE_IS_INDIRECT = true;

        /// <remarks>
        /// Ловушка не ставится в точку под прицелом, а бросается снарядом и становится зоной там, куда упала.
        /// Дальность нужна лишь ради направления и на полёт не влияет.
        /// </remarks>
        private const float TRAP_THROW_DISTANCE = 10f;

        /// <summary>Вылет прямой, поэтому падение на всю дальность броска едва заметно.</summary>
        private const float TRAP_DART_SPEED = 20f;
        private const float TRAP_DART_GRAVITY = -4f;
        private const float TRAP_DART_RADIUS = 0.1f;
        private const int TRAP_DART_LIFETIME_TICKS = 270;
        private const float TRAP_DART_MAX_SUBSTEP = 0.5f;
        private const bool TRAP_DART_HITS_CHARACTERS = false;

        /// <remarks>
        /// Замах короткий — это ответ на чужой удар, — но не короче шести тиков: за три клинок
        /// выбрасывается перед собой за десятую долю секунды и читается телепортом кисти.
        /// </remarks>
        private const int PARRY_WINDUP_TICKS = 6;
        private const int PARRY_ACTIVE_TICKS = 1;

        /// <remarks>
        /// Стойка держится ровно столько, сколько открыто окно: активная фаза плюс отход.
        /// Доля стояния позы (<c>HoldShare</c> в <c>Parry.asset</c>) ходит парой с длиной отхода.
        /// </remarks>
        private const int PARRY_RECOVERY_TICKS = 29;
        private const int PARRY_COOLDOWN_TICKS = 180;
        private const int PARRY_CHARGES = 1;

        private readonly CombatDefinitionFactory _factory;

        public CombatAbilityDefaults(CombatDefinitionFactory factory)
        {
            _factory = factory;
        }

        public ProjectileDefinition CreateKnife(ushort id, DamageTypeDefinition physical)
        {
            ProjectileDefinition knife = ProjectileDefinition.Create(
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
            ZoneDefinition trapZone = ZoneDefinition.Create(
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
            ZoneDefinition smokeZone = ZoneDefinition.Create(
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
            ProjectileDefinition trapDart = ProjectileDefinition.Create(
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

            AbilityDefinition kick = AbilityDefinition.Create(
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
            AbilityDefinition knifeThrow = AbilityDefinition.Create(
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

            AbilityDefinition battleCry = AbilityDefinition.Create(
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
            AbilityDefinition secondWind = AbilityDefinition.Create(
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
            AbilityDefinition mark = AbilityDefinition.Create(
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
            AbilityDefinition leap = AbilityDefinition.Create(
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
            AbilityDefinition smokeScreen = AbilityDefinition.Create(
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
            AbilityDefinition trap = AbilityDefinition.Create(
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
            AbilityDefinition parry = AbilityDefinition.Create(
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
