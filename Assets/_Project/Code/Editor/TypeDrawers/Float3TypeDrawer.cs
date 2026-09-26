using System;
using Entitas.VisualDebugging.Unity.Editor;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.TypeDrawers
{
    /// <remarks>
    /// Без своего отрисовщика инспектор Entitas уходит в рекурсию по swizzle-свойствам
    /// (<c>float3.xxx</c> снова <c>float3</c>) и роняет редактор. Entitas находит
    /// реализации <c>ITypeDrawer</c> сам, регистрировать не нужно.
    /// </remarks>
    public sealed class Float3TypeDrawer : ITypeDrawer
    {
        public bool HandlesType(Type type)
        {
            return type == typeof(float3);
        }

        public object DrawAndGetNewValue(Type memberType, string memberName, object value, object target)
        {
            float3 vector = (float3)value;
            Vector3 edited = EditorGUILayout.Vector3Field(memberName, vector);

            return (float3)edited;
        }
    }
}
