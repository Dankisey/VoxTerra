using System;
using System.Collections.Generic;

namespace _Project.Code.Shared.Combat.LastingEffects
{
    /// <summary>Явная регистрация поддержки длящихся эффектов без поиска типов в сборках.</summary>
    /// <remarks>Default содержит неизменяемую поддержку типов без ссылок на конкретную сессию.</remarks>
    public sealed class LastingEffectModules
    {
        private static readonly LastingEffectModules _default = new(
            new ModifyStatLastingEffectModule(),
            new InvulnerabilityLastingEffectModule(),
            new InvisibilityLastingEffectModule(),
            new ParryWindowLastingEffectModule(),
            new LifestealLastingEffectModule()
        );

        private readonly Dictionary<Type, LastingEffectModule> _modules = new();

        public LastingEffectModules(params LastingEffectModule[] modules)
        {
            if (modules == null)
                throw new ArgumentNullException(nameof(modules));

            HashSet<byte> tags = new();

            foreach (LastingEffectModule module in modules)
            {
                if (module == null)
                    throw new ArgumentException("A lasting effect module is missing.", nameof(modules));

                if (_modules.TryAdd(module.DataType, module) == false)
                    throw new ArgumentException($"Duplicate lasting effect module: {module.DataType.Name}", nameof(modules));

                bool hasValidTag = module.HashTag != 0 && tags.Add(module.HashTag);

                if (hasValidTag == false)
                    throw new ArgumentException($"Invalid or duplicate lasting effect hash tag: {module.HashTag}", nameof(modules));
            }
        }

        public static LastingEffectModules Default => _default;

        public bool TryGet(Type dataType, out LastingEffectModule module)
        {
            return _modules.TryGetValue(dataType, out module);
        }
    }
}
