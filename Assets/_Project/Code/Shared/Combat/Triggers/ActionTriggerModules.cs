using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;

namespace _Project.Code.Shared.Combat.Triggers
{
    public sealed class ActionTriggerModules
    {
        private readonly Dictionary<Type, ActionTriggerModule> _modules = new();
        private readonly CombatActionPhaseReader _combatActionPhaseReader;
        private readonly CombatActionTimeline _combatActionTimeline;
        [Zenject.Inject]
        public ActionTriggerModules(CombatActionPhaseReader combatActionPhaseReaderDependency, CombatActionTimeline combatActionTimelineDependency) : this(
            new PhaseDelayTriggerModule(
                combatActionPhaseReaderDependency: combatActionPhaseReaderDependency,
                combatActionTimelineDependency: combatActionTimelineDependency
            ),
            new WholePhaseTriggerModule(
                combatActionPhaseReaderDependency: combatActionPhaseReaderDependency,
                combatActionTimelineDependency: combatActionTimelineDependency
            ),
            new EventTriggerModule()
        )
        {
            _combatActionPhaseReader = combatActionPhaseReaderDependency;
            _combatActionTimeline = combatActionTimelineDependency;
        }

        public ActionTriggerModules(params ActionTriggerModule[] modules)
        {
            if (modules == null)
                throw new ArgumentNullException(nameof(modules));

            HashSet<byte> tags = new();

            foreach (ActionTriggerModule module in modules)
            {
                if (module == null)
                    throw new ArgumentException("An action trigger module is missing.", nameof(modules));

                if (_modules.TryAdd(module.DataType, module) == false)
                    throw new ArgumentException($"Duplicate action trigger module: {module.DataType.Name}", nameof(modules));

                bool hasValidTag = module.HashTag != 0 && tags.Add(module.HashTag);

                if (hasValidTag == false)
                    throw new ArgumentException($"Invalid or duplicate action trigger hash tag: {module.HashTag}", nameof(modules));
            }
        }

        public bool TryGet(Type dataType, out ActionTriggerModule module)
        {
            return _modules.TryGetValue(dataType, out module);
        }
    }
}
