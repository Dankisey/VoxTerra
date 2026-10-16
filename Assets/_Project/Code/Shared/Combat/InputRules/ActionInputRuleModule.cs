using System;

namespace _Project.Code.Shared.Combat.InputRules
{
    /// <summary>Общие сведения о поддержке одного правила ввода.</summary>
    public abstract class ActionInputRuleModule
    {
        public abstract Type DataType { get; }
        public abstract byte HashTag { get; }
    }
}
