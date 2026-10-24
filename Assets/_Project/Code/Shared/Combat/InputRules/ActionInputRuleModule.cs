using System;

namespace _Project.Code.Shared.Combat.InputRules
{
    public abstract class ActionInputRuleModule
    {
        public abstract Type DataType { get; }
        public abstract byte HashTag { get; }
    }
}
