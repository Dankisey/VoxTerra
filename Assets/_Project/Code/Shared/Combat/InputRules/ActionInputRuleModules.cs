using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;

namespace _Project.Code.Shared.Combat.InputRules
{
    public sealed class ActionInputRuleModules
    {
        private readonly Dictionary<Type, ActionPressRuleModule> _press;
        private readonly Dictionary<Type, ActionHoldRuleModule> _hold;
        private readonly Dictionary<Type, ActionReleaseRuleModule> _release;
        private readonly CombatActionPhaseReader _combatActionPhaseReader;
        [Zenject.Inject]
        public ActionInputRuleModules(CombatActionPhaseReader combatActionPhaseReaderDependency) : this(
            new ActionPressRuleModule[] { new StartActionPressRuleModule() },
            new ActionHoldRuleModule[] { new ChargeHoldRuleModule(), new ContinueComboHoldRuleModule() },
            new ActionReleaseRuleModule[] { new GoToPhaseReleaseRuleModule(combatActionPhaseReaderDependency: combatActionPhaseReaderDependency), new CancelBelowChargeReleaseRuleModule() },
            combatActionPhaseReaderDependency: combatActionPhaseReaderDependency
        )
        {
            _combatActionPhaseReader = combatActionPhaseReaderDependency;
        }

        public ActionInputRuleModules(ActionPressRuleModule[] press, ActionHoldRuleModule[] hold, ActionReleaseRuleModule[] release,
            CombatActionPhaseReader combatActionPhaseReaderDependency
        )
        {
            _combatActionPhaseReader = combatActionPhaseReaderDependency;
            HashSet<byte> tags = new();
            _press = ReadModules(press, tags);
            _hold = ReadModules(hold, tags);
            _release = ReadModules(release, tags);
        }

        public bool TryGetPress(Type dataType, out ActionPressRuleModule module)
        {
            return _press.TryGetValue(dataType, out module);
        }

        public bool TryGetHold(Type dataType, out ActionHoldRuleModule module)
        {
            return _hold.TryGetValue(dataType, out module);
        }

        public bool TryGetRelease(Type dataType, out ActionReleaseRuleModule module)
        {
            return _release.TryGetValue(dataType, out module);
        }

        private Dictionary<Type, T> ReadModules<T>(T[] modules, HashSet<byte> tags) where T : ActionInputRuleModule
        {
            if (modules == null)
                throw new ArgumentNullException(nameof(modules));

            Dictionary<Type, T> byType = new();

            foreach (T module in modules)
            {
                if (module == null)
                    throw new ArgumentException("An input rule module is missing.", nameof(modules));

                if (byType.TryAdd(module.DataType, module) == false)
                    throw new ArgumentException($"Duplicate input rule module: {module.DataType.Name}", nameof(modules));

                bool hasValidTag = module.HashTag != 0 && tags.Add(module.HashTag);

                if (hasValidTag == false)
                    throw new ArgumentException($"Invalid or duplicate input rule hash tag: {module.HashTag}", nameof(modules));
            }

            return byType;
        }
    }
}
