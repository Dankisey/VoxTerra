using System;

namespace _Project.Code.Shared.Inspector
{
    /// <summary>Как тип называется в выпадающем списке <see cref="TypeDropdownAttribute"/> и что он делает.</summary>
    /// <remarks>Без него в списке — имя класса, разбитое на слова.</remarks>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class InspectorNameForTypeAttribute : Attribute
    {
        public InspectorNameForTypeAttribute(string name, string description = "")
        {
            Name = name;
            Description = description;
        }

        public string Name { get; }

        /// <summary>Подсказка под списком: что этот тип делает.</summary>
        public string Description { get; }
    }
}
