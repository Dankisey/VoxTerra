using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;

namespace _Project.Code.Tests.Combat.Defaults
{
    /// <summary>Рецепты боевых действий существ.</summary>
    internal sealed class CreatureCombatDefaults
    {
        private const int GOBLIN_DRAW_TICKS = 36;
        private const int GOBLIN_RELEASE_TICKS = 3;
        private const int GOBLIN_RECOVERY_TICKS = 30;
        private const int GOBLIN_FINISH_TICKS = 21;
        private const float GOBLIN_HEAD_AIM_CHANCE = 0.5f;
        private const float GOBLIN_AIM_OFFSET_SHARE = 0.7f;
        private const float GOBLIN_LEAD_SHARE = 1f;
        private const int GOBLIN_MAX_LEAD_TICKS = 60;

        /// <remarks>
        /// Долгий замах читается намерением без поправки на пинг; длинная фиксация даёт паузу между укусами.
        /// Досягаемость — от ступней: морда четвероногого выдаётся на метр вперёд корня, конус чуть дальше неё.
        /// </remarks>
        private const int WOLF_BITE_WINDUP_TICKS = 12;
        private const int WOLF_BITE_ACTIVE_TICKS = 2;
        private const int WOLF_BITE_RECOVERY_TICKS = 12;
        private const int WOLF_BITE_FINISH_TICKS = 18;
        private const float WOLF_BITE_REACH = 1.9f;
        private const float WOLF_BITE_ANGLE_DEGREES = 90f;
        private const float WOLF_BITE_HEIGHT = 1.4f;
        private const float WOLF_BITE_DAMAGE = 12f;
        private const int WOLF_BITE_MAX_TARGETS = 1;
        private const int WOLF_BITE_DELAY_TICKS = 0;

        private readonly CombatDefinitionFactory _factory;

        public CreatureCombatDefaults(CombatDefinitionFactory factory)
        {
            _factory = factory;
        }

        /// <remarks>
        /// Выбор целей по стороне, а не объём удара, как у катаны: у объёма удара стороны нет, и укус
        /// задел бы зверя из своей стаи.
        /// </remarks>
        public CombatActionDefinition CreateWolfBite(ushort id, DamageTypeDefinition physical)
        {
            CombatHitShapeDefinition jaws = _factory.CreateForwardSector(WOLF_BITE_REACH, WOLF_BITE_ANGLE_DEGREES, WOLF_BITE_HEIGHT);

            CombatActionDefinition bite = CombatActionDefinition.Create(
                id,
                new ActionInstructionData(
                    new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, WOLF_BITE_DELAY_TICKS),
                    new TargetsInVolumeCombatTargetingData(jaws, WOLF_BITE_MAX_TARGETS, CombatTargetSide.Enemies),
                    new DamageCombatEffectData(WOLF_BITE_DAMAGE, physical)
                )
            )
                .WithWindupTicks(WOLF_BITE_WINDUP_TICKS)
                .WithActiveTicks(WOLF_BITE_ACTIVE_TICKS)
                .WithRecoveryTicks(WOLF_BITE_RECOVERY_TICKS)
                .WithFinishTicks(WOLF_BITE_FINISH_TICKS)
                .WithUsableInWater();

            return _factory.AssignName(bite, "WolfBite");
        }

        public CombatActionDefinition CreateGoblinBowShot(ushort id, ProjectileDefinition arrow)
        {
            CombatActionDefinition shot = CombatActionDefinition.Create(
                id,
                new ActionInstructionData(
                    new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, 0),
                    new TrackedProjectileCombatTargetingData(arrow)
                        .WithLead(GOBLIN_LEAD_SHARE, GOBLIN_MAX_LEAD_TICKS)
                        .WithBodyAim(GOBLIN_HEAD_AIM_CHANCE, GOBLIN_AIM_OFFSET_SHARE),
                    new SpawnProjectileCombatEffectData(arrow)
                )
            )
                .WithWindupTicks(GOBLIN_DRAW_TICKS)
                .WithActiveTicks(GOBLIN_RELEASE_TICKS)
                .WithRecoveryTicks(GOBLIN_RECOVERY_TICKS)
                .WithFinishTicks(GOBLIN_FINISH_TICKS)
                .WithUsableInWater();

            return _factory.AssignName(shot, "GoblinBowShot");
        }
    }
}
