using System;
using System.Collections.Generic;

namespace _Project.Code.Shared.Combat.Triggers
{
    /// <summary>Явный реестр триггеров без поиска типов в сборках.</summary>
    /// <remarks>Default содержит неизменяемые правила типов без состояния конкретного боя.</remarks>
    public sealed class ActionTriggerModules
    {
        private static readonly ActionTriggerModules _default = new(
            new PhaseDelayTriggerModule(),
            new WholePhaseTriggerModule(),
            new EventTriggerModule()
        );

        private readonly Dictionary<Type, ActionTriggerModule> _modules = new();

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

        public static ActionTriggerModules Default => _default;

        public bool TryGet(Type dataType, out ActionTriggerModule module)
        {
            return _modules.TryGetValue(dataType, out module);
        }
    }
}
