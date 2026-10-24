using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat.Defaults
{
    internal sealed class CombatStatDefaults
    {
        private const float HEALTH_BASE_VALUE = 100f;
        private const float STAMINA_BASE_VALUE = 100f;
        private const float MOVE_SPEED = 6f;
        private const float DAMAGE_MULTIPLIER_BASE = 1f;
        private const float SWIM_SPEED_SHARE = 0.8f;
        private const float MAX_BREATH_TICKS = 600f;

        private readonly CombatDefinitionFactory _factory;
        private readonly StatDefinition.StatDefinitionCreator _statDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatStatDefaults(CombatDefinitionFactory factory)
        {
            _statDefinitionCreator = _testComposition.Get<StatDefinition.StatDefinitionCreator>();
            _factory = factory;
        }

        public StatDefinition CreateHealth(ushort id)
        {
            return CreateStat(id, CombatStatKind.Health, HEALTH_BASE_VALUE, "Health");
        }

        public StatDefinition CreateStamina(ushort id)
        {
            return CreateStat(id, CombatStatKind.Stamina, STAMINA_BASE_VALUE, "Stamina");
        }

        public StatDefinition CreateMoveSpeed(ushort id)
        {
            return CreateStat(id, CombatStatKind.MoveSpeed, MOVE_SPEED, "MoveSpeed");
        }

        public StatDefinition CreateDamageDealt(ushort id)
        {
            return CreateStat(id, CombatStatKind.DamageDealt, DAMAGE_MULTIPLIER_BASE, "DamageDealt");
        }

        public StatDefinition CreateDamageTaken(ushort id)
        {
            return CreateStat(id, CombatStatKind.DamageTaken, DAMAGE_MULTIPLIER_BASE, "DamageTaken");
        }

        public StatDefinition CreateSwimSpeedShare(ushort id)
        {
            return CreateStat(id, CombatStatKind.SwimSpeedShare, SWIM_SPEED_SHARE, "SwimSpeedShare");
        }

        public StatDefinition CreateMaxBreath(ushort id)
        {
            return CreateStat(id, CombatStatKind.MaxBreath, MAX_BREATH_TICKS, "MaxBreath");
        }

        private StatDefinition CreateStat(ushort id, CombatStatKind kind, float baseValue, string name)
        {
            return _factory.AssignName(_statDefinitionCreator.Create(id, kind, baseValue), name);
        }
    }
}
