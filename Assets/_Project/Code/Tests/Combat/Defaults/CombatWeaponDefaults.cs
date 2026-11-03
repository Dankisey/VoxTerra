using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat.Defaults
{
    internal sealed class CombatWeaponDefaults
    {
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

        private const int THIRD_FINISH_TICKS = 15;

        private const int FIRST_CONTINUE_WINDOW_TICKS = 13;
        private const int SECOND_CONTINUE_WINDOW_TICKS = 13;
        private const int THIRD_CONTINUE_WINDOW_TICKS = 2;

        private const float FIRST_KATANA_REACH = 2.11f;
        private const float SECOND_KATANA_REACH = 2.24f;
        private const float THIRD_KATANA_REACH = 2.27f;
        private const float FIRST_KATANA_ANGLE_DEGREES = 100f;
        private const float SECOND_KATANA_ANGLE_DEGREES = 115f;
        private const float THIRD_KATANA_ANGLE_DEGREES = 130f;
        private const float FIRST_KATANA_DAMAGE = 20f;
        private const float SECOND_KATANA_DAMAGE = 25f;
        private const float THIRD_KATANA_DAMAGE = 35f;

        private const float KATANA_HIT_HEIGHT = 1.9498f;

        private const int BOW_MIN_DRAW_TICKS = 6;
        private const int BOW_MAX_DRAW_TICKS = 30;

        private const int BOW_WINDUP_TICKS = 0;
        private const int BOW_RELEASE_TICKS = 1;
        private const int BOW_ARROW_DELAY_TICKS = 0;
        private const int BOW_RECOVERY_TICKS = 8;
        private const float BOW_MOVEMENT_MULTIPLIER = 0.5f;

        private const float BOW_MIN_SPEED = 40f;
        private const float BOW_MAX_SPEED = 60f;
        private const float BOW_MIN_DAMAGE_MULTIPLIER = 0.5f;
        private const float BOW_MAX_DAMAGE_MULTIPLIER = 1f;
        private const float ARROW_DAMAGE = 15f;

        private const float ARROW_SPEED = 60f;
        private const float ARROW_GRAVITY = -9.8f;
        private const float ARROW_STRAIGHT_DISTANCE = 20f;
        private const float ARROW_RADIUS = 0.05f;
        private const int ARROW_LIFETIME_TICKS = 270;
        private const int ARROW_REST_TICKS = 600;
        private const int ARROW_MAX_RESTING_ON_BODY = 3;
        private const float ARROW_MAX_SUBSTEP = 0.5f;

        private readonly Unity.Mathematics.float3 _arrowLaunchOffset = new Unity.Mathematics.float3(0.525f, -0.1625f, 0.3813f);

        private readonly CombatDefinitionFactory _factory;
        private readonly BowWeaponDefinition.BowWeaponDefinitionCreator _bowWeaponDefinitionCreator;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly MeleeWeaponDefinition.MeleeWeaponDefinitionCreator _meleeWeaponDefinitionCreator;
        private readonly ProjectileDefinition.ProjectileDefinitionCreator _projectileDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatWeaponDefaults(CombatDefinitionFactory factory)
        {
            _bowWeaponDefinitionCreator = _testComposition.Get<BowWeaponDefinition.BowWeaponDefinitionCreator>();
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _meleeWeaponDefinitionCreator = _testComposition.Get<MeleeWeaponDefinition.MeleeWeaponDefinitionCreator>();
            _projectileDefinitionCreator = _testComposition.Get<ProjectileDefinition.ProjectileDefinitionCreator>();
            _factory = factory;
        }

        public ProjectileDefinition CreateArrow(ushort id, DamageTypeDefinition physical)
        {
            ProjectileDefinition arrow = _projectileDefinitionCreator.Create(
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
            CombatActionDefinition strike = _combatActionDefinitionCreator.Create(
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
            CombatActionDefinition strike = _combatActionDefinitionCreator.Create(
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
            CombatActionDefinition strike = _combatActionDefinitionCreator.Create(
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
            MeleeWeaponDefinition katana = _meleeWeaponDefinitionCreator.Create(
                id,
                new ComboStrike(firstStrike, FIRST_CONTINUE_WINDOW_TICKS),
                new ComboStrike(secondStrike, SECOND_CONTINUE_WINDOW_TICKS),
                new ComboStrike(thirdStrike, THIRD_CONTINUE_WINDOW_TICKS)
            );

            return _factory.AssignName(katana, "Katana");
        }

        public CombatActionDefinition CreateBowShot(ushort id, ProjectileDefinition arrow)
        {
            CombatActionDefinition shot = _combatActionDefinitionCreator.Create(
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
            BowWeaponDefinition bow = _bowWeaponDefinitionCreator.Create(id, shot);

            return _factory.AssignName(bow, "Bow");
        }

        private CombatHitShapeDefinition CreateKatanaStrikeShape(float distance, float fullAngleDegrees)
        {
            return _factory.CreateForwardSector(distance, fullAngleDegrees, KATANA_HIT_HEIGHT);
        }
    }
}
