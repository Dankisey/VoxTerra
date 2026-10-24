using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat.Defaults
{
    internal sealed class CombatStatusDefaults
    {
        private const int RETURN_HOME_SHIELD_TICKS = 1800;

        private const int LASTING_ONLY_PERIOD_TICKS = 1;

        private const int SINGLE_SOURCE_INSTANCE = 1;
        private const bool BROKEN_BY_ATTACKING = true;
        private const bool KEPT_WHILE_ATTACKING = false;
        private const float NO_ADDITION = 0f;
        private const int BURN_DURATION_TICKS = 90;
        private const int BURN_PERIOD_TICKS = 15;
        private const int BURN_MAX_STACKS = 10;
        private const int BURN_MAX_SOURCES = 4;
        private const float BURN_DAMAGE = 2f;
        private const bool BURN_REMOVED_ON_DEATH = true;
        private const int BATTLE_CRY_DURATION_TICKS = 300;
        private const float BATTLE_CRY_DAMAGE_MULTIPLIER = 1.2f;
        private const float BATTLE_CRY_SPEED_MULTIPLIER = 1.15f;
        private const int MARK_DURATION_TICKS = 240;
        private const float MARK_DAMAGE_TAKEN_MULTIPLIER = 1.3f;
        private const int LEAP_INVULNERABLE_TICKS = 12;

        private const int SMOKE_SCREEN_INVULNERABLE_TICKS = 60;

        private const int SMOKE_SCREEN_INVISIBLE_TICKS = 900;
        private const float TRAP_SLOW_MULTIPLIER = 0.5f;
        private const int TRAP_SLOW_TICKS = 18;

        private const int PARRY_WINDOW_TICKS = 30;
        private const int PARRY_STAGGER_TICKS = 30;
        private const int GLIDER_HIT_STAGGER_TICKS = 30;

        private const int DODGE_IFRAME_TICKS = 7;
        private const int SPAWN_PROTECTION_TICKS = 60;

        private readonly CombatDefinitionFactory _factory;
        private readonly EffectSetDefinition.EffectSetDefinitionCreator _effectSetDefinitionCreator;
        private readonly StatusDefinition.StatusDefinitionCreator _statusDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatStatusDefaults(CombatDefinitionFactory factory)
        {
            _effectSetDefinitionCreator = _testComposition.Get<EffectSetDefinition.EffectSetDefinitionCreator>();
            _statusDefinitionCreator = _testComposition.Get<StatusDefinition.StatusDefinitionCreator>();
            _factory = factory;
        }

        public StatusDefinition CreateLeapInvulnerability(ushort id)
        {
            return CreateInvulnerability(id, LEAP_INVULNERABLE_TICKS, BROKEN_BY_ATTACKING, "LeapInvulnerability");
        }

        public StatusDefinition CreateSmokeInvulnerability(ushort id)
        {
            return CreateInvulnerability(id, SMOKE_SCREEN_INVULNERABLE_TICKS, BROKEN_BY_ATTACKING, "SmokeInvulnerability");
        }

        public StatusDefinition CreateDodgeIframes(ushort id)
        {
            return CreateInvulnerability(id, DODGE_IFRAME_TICKS, KEPT_WHILE_ATTACKING, "DodgeIframes");
        }

        public StatusDefinition CreateSpawnProtection(ushort id)
        {
            return CreateInvulnerability(id, SPAWN_PROTECTION_TICKS, KEPT_WHILE_ATTACKING, "SpawnProtection");
        }

        public StatusDefinition CreateReturnHomeShield(ushort id, string name)
        {
            return CreateInvulnerability(id, RETURN_HOME_SHIELD_TICKS, KEPT_WHILE_ATTACKING, name);
        }

        public EffectSetDefinition CreateParryReply(ushort id)
        {
            return _factory.AssignName(_effectSetDefinitionCreator.Create(id, new StaggerCombatEffectData(PARRY_STAGGER_TICKS)), "ParryStagger");
        }

        public EffectSetDefinition CreateGliderHitReply(ushort id)
        {
            return _factory.AssignName(_effectSetDefinitionCreator.Create(id, new StaggerCombatEffectData(GLIDER_HIT_STAGGER_TICKS)), "GliderHitStagger");
        }

        public StatusDefinition CreateBurn(ushort id, DamageTypeDefinition physical)
        {
            StatusDefinition burn = _statusDefinitionCreator.Create(
                id,
                BURN_DURATION_TICKS,
                BURN_PERIOD_TICKS,
                new DamageCombatEffectData(BURN_DAMAGE, physical)
            )
                .WithMaxStacks(BURN_MAX_STACKS)
                .WithStackPolicy(StatusStackPolicy.AddStack)
                .WithStackScope(StatusStackScope.PerSource)
                .WithRemoveOnDeath(BURN_REMOVED_ON_DEATH)
                .WithMaximumSourceInstances(BURN_MAX_SOURCES);

            return _factory.AssignName(burn, "Burn");
        }

        public StatusDefinition CreateInspiration(ushort id, StatDefinition damageDealt, StatDefinition moveSpeed)
        {
            StatusDefinition inspiration = CreateLastingStatus(id, BATTLE_CRY_DURATION_TICKS)
                .WithLastingEffects(
                    new ModifyStatLastingEffectData(damageDealt, NO_ADDITION, BATTLE_CRY_DAMAGE_MULTIPLIER),
                    new ModifyStatLastingEffectData(moveSpeed, NO_ADDITION, BATTLE_CRY_SPEED_MULTIPLIER)
                );

            return _factory.AssignName(inspiration, "Inspiration");
        }

        public StatusDefinition CreateMarkStatus(ushort id, StatDefinition damageTaken)
        {
            StatusDefinition mark = CreateLastingStatus(id, MARK_DURATION_TICKS)
                .WithLastingEffects(new ModifyStatLastingEffectData(damageTaken, NO_ADDITION, MARK_DAMAGE_TAKEN_MULTIPLIER));

            return _factory.AssignName(mark, "Marked");
        }

        public StatusDefinition CreateInvisibility(ushort id)
        {
            StatusDefinition invisibility = CreateLastingStatus(id, SMOKE_SCREEN_INVISIBLE_TICKS)
                .WithLastingEffects(new InvisibilityLastingEffectData());

            return _factory.AssignName(invisibility, "Invisibility");
        }

        public StatusDefinition CreateParryWindow(ushort id, EffectSetDefinition reply)
        {
            StatusDefinition parryWindow = CreateLastingStatus(id, PARRY_WINDOW_TICKS)
                .WithLastingEffects(new ParryWindowLastingEffectData(reply));

            return _factory.AssignName(parryWindow, "ParryWindow");
        }

        public StatusDefinition CreateSlow(ushort id, StatDefinition moveSpeed)
        {
            StatusDefinition slow = CreateLastingStatus(id, TRAP_SLOW_TICKS)
                .WithLastingEffects(new ModifyStatLastingEffectData(moveSpeed, NO_ADDITION, TRAP_SLOW_MULTIPLIER));

            return _factory.AssignName(slow, "Slow");
        }

        private StatusDefinition CreateInvulnerability(ushort id, int durationTicks, bool isBrokenByAttacking, string name)
        {
            StatusDefinition invulnerability = CreateLastingStatus(id, durationTicks)
                .WithLastingEffects(new InvulnerabilityLastingEffectData(isBrokenByAttacking));

            return _factory.AssignName(invulnerability, name);
        }

        private StatusDefinition CreateLastingStatus(ushort id, int durationTicks)
        {
            return _statusDefinitionCreator.Create(id, durationTicks, LASTING_ONLY_PERIOD_TICKS)
                .WithStackPolicy(StatusStackPolicy.RefreshDuration)
                .WithStackScope(StatusStackScope.PerSource)
                .WithMaximumSourceInstances(SINGLE_SOURCE_INSTANCE);
        }
    }
}
