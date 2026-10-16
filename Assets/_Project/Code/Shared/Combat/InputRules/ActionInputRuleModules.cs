using System;
using System.Collections.Generic;

namespace _Project.Code.Shared.Combat.InputRules
{
    /// <summary>Явные наборы правил трёх кнопочных событий с общими уникальными метками хэша.</summary>
    public sealed class ActionInputRuleModules
    {
        private static readonly ActionInputRuleModules _default = new(
            new ActionPressRuleModule[] { new StartActionPressRuleModule() },
            new ActionHoldRuleModule[] { new ChargeHoldRuleModule(), new ContinueComboHoldRuleModule() },
            new ActionReleaseRuleModule[] { new GoToPhaseReleaseRuleModule(), new CancelBelowChargeReleaseRuleModule() }
        );

        private readonly Dictionary<Type, ActionPressRuleModule> _press;
        private readonly Dictionary<Type, ActionHoldRuleModule> _hold;
        private readonly Dictionary<Type, ActionReleaseRuleModule> _release;

        public ActionInputRuleModules(ActionPressRuleModule[] press, ActionHoldRuleModule[] hold, ActionReleaseRuleModule[] release)
        {
            HashSet<byte> tags = new();
            _press = ReadModules(press, tags);
            _hold = ReadModules(hold, tags);
            _release = ReadModules(release, tags);
        }

        public static ActionInputRuleModules Default => _default;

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

        private static Dictionary<Type, T> ReadModules<T>(T[] modules, HashSet<byte> tags) where T : ActionInputRuleModule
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
