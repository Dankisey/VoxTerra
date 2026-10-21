using System;

namespace _Project.Code.Shared.Inspector
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class InspectorNameForTypeAttribute : Attribute
    {
        public InspectorNameForTypeAttribute(string name, string description = "")
        {
            Name = name;
            Description = description;
        }

        public string Name { get; }

        public string Description { get; }
    }
}
