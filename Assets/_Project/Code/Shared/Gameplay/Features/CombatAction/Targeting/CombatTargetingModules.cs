using System;
using System.Collections.Generic;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting
{
    /// <summary>Явная регистрация способов выбора целей без поиска типов в игровом тике.</summary>
    /// <remarks>Default содержит неизменяемую поддержку типов, без ссылок на конкретную сессию.</remarks>
    public sealed class CombatTargetingModules
    {
        private static readonly CombatTargetingModules _default = new(
            new SelfTargetingModule(),
            new AimPointTargetingModule(),
            new DirectionTargetingModule(),
            new PointFromAimTargetingModule(),
            new RadialAroundSelfTargetingModule(),
            new TargetsInVolumeTargetingModule(),
            new AimedTargetModule(),
            new StrikeVolumeTargetingModule(),
            new TrackedProjectileTargetingModule(),
            new PackMembersTargetingModule()
        );

        private readonly Dictionary<Type, CombatTargetingModule> _modules = new();

        public CombatTargetingModules(params CombatTargetingModule[] modules)
        {
            HashSet<byte> tags = new();

            foreach (CombatTargetingModule module in modules)
            {
                if (module == null)
                    throw new ArgumentException("A targeting module is missing.", nameof(modules));

                if (_modules.TryAdd(module.DataType, module) == false)
                    throw new ArgumentException($"Duplicate targeting module: {module.DataType.Name}", nameof(modules));

                bool hasValidTag = module.HashTag != 0 && tags.Add(module.HashTag);

                if (hasValidTag == false)
                    throw new ArgumentException($"Invalid or duplicate targeting hash tag: {module.HashTag}", nameof(modules));
            }
        }

        public static CombatTargetingModules Default => _default;

        public bool TryGet(Type dataType, out CombatTargetingModule module)
        {
            return _modules.TryGetValue(dataType, out module);
        }
    }
}
