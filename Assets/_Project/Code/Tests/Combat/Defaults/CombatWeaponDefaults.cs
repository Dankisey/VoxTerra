using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;

namespace _Project.Code.Tests.Combat.Defaults
{
    /// <summary>Рецепты оружия, его действий и общего снаряда луков.</summary>
    internal sealed class CombatWeaponDefaults
    {
        /// <remarks>
        /// Медленный замах, мгновенный рез, короткий отход, длинная фиксация: импакт берётся из контраста
        /// скоростей, фиксация в финальной позе продаёт вес.
        /// </remarks>
        private const int FIRST_WINDUP_TICKS = 6;
        private const int FIRST_ACTIVE_TICKS = 2;
        private const int FIRST_RECOVERY_TICKS = 4;
        private const int FIRST_FINISH_TICKS = 18;
        private const int SECOND_WINDUP_TICKS = 6;
        private const int SECOND_ACTIVE_TICKS = 2;
        private const int SECOND_RECOVERY_TICKS = 4;
        private const int SECOND_FINISH_TICKS = 18;
        private const int THIRD_WINDUP_TICKS = 8;
        private const int THIRD_ACTIVE_TICKS = 3;
        private const int THIRD_RECOVERY_TICKS = 5;

        /// <remarks>
        /// В фиксацию последнего удара входит ното (доля стояния — в каталоге отображения). Окно продолжения
        /// почти закрыто: связка перезапускается из ножен, и раньше, чем клинок в них лёг, модель телепортировалась бы.
        /// </remarks>
        private const int THIRD_FINISH_TICKS = 15;

        /// <remarks>
        /// Окно отсчитывается от конца фиксации: разница — тики, которые персонаж стоит в финальной позе даже
        /// при спаме. Ждать нажатие обязан буфер (<see cref="CombatCatalogData.InputBufferTicks"/>), а не окно:
        /// при широком окне удары налезают друг на друга.
        /// </remarks>
        private const int FIRST_CONTINUE_WINDOW_TICKS = 13;
        private const int SECOND_CONTINUE_WINDOW_TICKS = 13;
        private const int THIRD_CONTINUE_WINDOW_TICKS = 2;

        /// <remarks>
        /// Досягаемость считается от клинка, а не назначается на глаз: конус короче клинка
        /// означал бы меч, проходящий сквозь цель без урона. Числа сняты с активной фазы
        /// процедурного движения удара по кончику, смотрящему <b>вперёд</b>, и закреплены тестом.
        /// </remarks>
        private const float FIRST_KATANA_REACH = 1.98f;
        private const float SECOND_KATANA_REACH = 2.02f;
        private const float THIRD_KATANA_REACH = 2.11f;
        private const float FIRST_KATANA_ANGLE_DEGREES = 100f;
        private const float SECOND_KATANA_ANGLE_DEGREES = 115f;
        private const float THIRD_KATANA_ANGLE_DEGREES = 130f;
        private const float FIRST_KATANA_DAMAGE = 20f;
        private const float SECOND_KATANA_DAMAGE = 25f;
        private const float THIRD_KATANA_DAMAGE = 35f;

        /// <remarks>
        /// Высота привязана к росту персонажа: меняется рост арматуры — меняется и она.
        /// Расхождение с ассетом ловится сравнением хэшей, а не глазами.
        /// </remarks>
        private const float KATANA_HIT_HEIGHT = 1.7778f;

        /// <remarks>
        /// Одно число в двух правилах: заряд слабее него отпускание отменяет, и с него же сила
        /// выстрела начинает расти. Правила разные и могут разойтись, у лука они совпадают.
        /// </remarks>
        private const int BOW_MIN_DRAW_TICKS = 6;
        private const int BOW_MAX_DRAW_TICKS = 30;

        /// <summary>Замаха у выстрела нет: его заменяет натяжение.</summary>
        private const int BOW_WINDUP_TICKS = 0;
        private const int BOW_RELEASE_TICKS = 1;
        private const int BOW_ARROW_DELAY_TICKS = 0;
        private const int BOW_RECOVERY_TICKS = 8;
        private const float BOW_MOVEMENT_MULTIPLIER = 0.5f;

        /// <summary>Медленнее этого стрела на прямом участке выглядит плывущей.</summary>
        private const float BOW_MIN_SPEED = 40f;
        private const float BOW_MAX_SPEED = 60f;
        private const float BOW_MIN_DAMAGE_MULTIPLIER = 0.5f;
        private const float BOW_MAX_DAMAGE_MULTIPLIER = 1f;
        private const float ARROW_DAMAGE = 15f;

        /// <summary>Скорость стрелы гоблина, как полный заряд лука игрока.</summary>
        private const float ARROW_SPEED = 60f;
        private const float ARROW_GRAVITY = -9.8f;
        private const float ARROW_STRAIGHT_DISTANCE = 20f;
        private const float ARROW_RADIUS = 0.05f;
        private const int ARROW_LIFETIME_TICKS = 270;
        private const int ARROW_REST_TICKS = 600;
        private const int ARROW_MAX_RESTING_ON_BODY = 3;
        private const float ARROW_MAX_SUBSTEP = 0.5f;

        /// <summary>Сторона лука: середина кистей на полном натяжении от точки груди, вправо/вверх/вперёд, м.</summary>
        private static readonly Unity.Mathematics.float3 _arrowLaunchOffset = new Unity.Mathematics.float3(0.421f, -0.209f, 0.305f);

        private readonly CombatDefinitionFactory _factory;

        public CombatWeaponDefaults(CombatDefinitionFactory factory)
        {
            _factory = factory;
        }

        public ProjectileDefinition CreateArrow(ushort id, DamageTypeDefinition physical)
        {
            ProjectileDefinition arrow = ProjectileDefinition.Create(
                id,
                ARROW_SPEED,
                ARROW_GRAVITY,
                ARROW_RADIUS,
                new DamageCombatEffectData(ARROW_DAMAGE, physical)
            )
                .WithStraightDistance(ARROW_STRAIGHT_DISTANCE)
                .WithLifetimeTicks(ARROW_LIFETIME_TICKS)
                .WithRestTicks(ARROW_REST_TICKS)
                .WithMaxRestingOnBody(ARROW_MAX_RESTING_ON_BODY)
                .WithMaxSubstep(ARROW_MAX_SUBSTEP)
                .WithLaunchOffset(_arrowLaunchOffset);

            return _factory.AssignName(arrow, "Arrow");
        }

        public CombatActionDefinition CreateFirstKatanaStrike(ushort id, DamageTypeDefinition physical)
        {
            CombatActionDefinition strike = CombatActionDefinition.Create(
                id,
                CreateKatanaCut(FIRST_KATANA_REACH, FIRST_KATANA_ANGLE_DEGREES, FIRST_KATANA_DAMAGE, physical)
            )
                .WithWindupTicks(FIRST_WINDUP_TICKS)
                .WithActiveTicks(FIRST_ACTIVE_TICKS)
                .WithRecoveryTicks(FIRST_RECOVERY_TICKS)
                .WithFinishTicks(FIRST_FINISH_TICKS)
                .WithHoldRules(new ContinueComboHoldRuleData())
                .WithUsableInWater();

            return _factory.AssignName(strike, "KatanaStrike1");
        }

        public CombatActionDefinition CreateSecondKatanaStrike(ushort id, DamageTypeDefinition physical)
        {
            CombatActionDefinition strike = CombatActionDefinition.Create(
                id,
                CreateKatanaCut(SECOND_KATANA_REACH, SECOND_KATANA_ANGLE_DEGREES, SECOND_KATANA_DAMAGE, physical)
            )
                .WithWindupTicks(SECOND_WINDUP_TICKS)
                .WithActiveTicks(SECOND_ACTIVE_TICKS)
                .WithRecoveryTicks(SECOND_RECOVERY_TICKS)
                .WithFinishTicks(SECOND_FINISH_TICKS)
                .WithHoldRules(new ContinueComboHoldRuleData())
                .WithUsableInWater();

            return _factory.AssignName(strike, "KatanaStrike2");
        }

        public CombatActionDefinition CreateThirdKatanaStrike(ushort id, DamageTypeDefinition physical)
        {
            CombatActionDefinition strike = CombatActionDefinition.Create(
                id,
                CreateKatanaCut(THIRD_KATANA_REACH, THIRD_KATANA_ANGLE_DEGREES, THIRD_KATANA_DAMAGE, physical)
            )
                .WithWindupTicks(THIRD_WINDUP_TICKS)
                .WithActiveTicks(THIRD_ACTIVE_TICKS)
                .WithRecoveryTicks(THIRD_RECOVERY_TICKS)
                .WithFinishTicks(THIRD_FINISH_TICKS)
                .WithHoldRules(new ContinueComboHoldRuleData())
                .WithUsableInWater();

            return _factory.AssignName(strike, "KatanaStrike3");
        }

        private ActionInstructionData CreateKatanaCut(float reach, float fullAngleDegrees, float damage, DamageTypeDefinition physical)
        {
            return new ActionInstructionData(
                new WholePhaseActionTriggerData(ActionTriggerPhase.Active),
                new StrikeVolumeCombatTargetingData(CreateKatanaStrikeShape(reach, fullAngleDegrees)),
                new DamageCombatEffectData(damage, physical)
            );
        }

        public MeleeWeaponDefinition CreateKatana(
            ushort id,
            CombatActionDefinition firstStrike,
            CombatActionDefinition secondStrike,
            CombatActionDefinition thirdStrike
        )
        {
            MeleeWeaponDefinition katana = MeleeWeaponDefinition.Create(
                id,
                new ComboStrike(firstStrike, FIRST_CONTINUE_WINDOW_TICKS),
                new ComboStrike(secondStrike, SECOND_CONTINUE_WINDOW_TICKS),
                new ComboStrike(thirdStrike, THIRD_CONTINUE_WINDOW_TICKS)
            );

            return _factory.AssignName(katana, "Katana");
        }

        /// <summary>Выстрел лука: нажатие натягивает, удержание копит заряд, отпускание отменяет слабый выстрел или выпускает стрелу.</summary>
        public CombatActionDefinition CreateBowShot(ushort id, ProjectileDefinition arrow)
        {
            CombatActionDefinition shot = CombatActionDefinition.Create(
                id,
                new ActionInstructionData(
                    new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, BOW_ARROW_DELAY_TICKS),
                    new SelfCombatTargetingData(),
                    new ChargedShotCombatEffectData(
                        arrow,
                        BOW_MIN_SPEED,
                        BOW_MAX_SPEED,
                        BOW_MIN_DAMAGE_MULTIPLIER,
                        BOW_MAX_DAMAGE_MULTIPLIER
                    )
                )
            )
                .WithWindupTicks(BOW_WINDUP_TICKS)
                .WithActiveTicks(BOW_RELEASE_TICKS)
                .WithRecoveryTicks(BOW_RECOVERY_TICKS)
                .WithHoldRules(new ChargeHoldRuleData(BOW_MIN_DRAW_TICKS, BOW_MAX_DRAW_TICKS, BOW_MOVEMENT_MULTIPLIER))
                .WithReleaseRules(
                    new CancelBelowChargeReleaseRuleData(BOW_MIN_DRAW_TICKS),
                    new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active)
                )
                .WithUsableInWater();

            return _factory.AssignName(shot, "BowShot");
        }

        public BowWeaponDefinition CreateBow(ushort id, CombatActionDefinition shot)
        {
            BowWeaponDefinition bow = BowWeaponDefinition.Create(id, shot);

            return _factory.AssignName(bow, "Bow");
        }

        private CombatHitShapeDefinition CreateKatanaStrikeShape(float distance, float fullAngleDegrees)
        {
            return _factory.CreateForwardSector(distance, fullAngleDegrees, KATANA_HIT_HEIGHT);
        }
    }
}
