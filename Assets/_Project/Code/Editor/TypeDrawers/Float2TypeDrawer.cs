using System;
using Entitas.VisualDebugging.Unity.Editor;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.TypeDrawers
{
    /// <summary>
    /// Рисует <see cref="float2"/> в инспекторе сущностей Entitas двумя полями.
    /// </summary>
    /// <remarks>
    /// Нужен по той же причине, что и <see cref="Float3TypeDrawer"/>: swizzle-свойства
    /// <c>Unity.Mathematics</c> уводят рефлексию инспектора в бесконечную рекурсию.
    /// Встречается не только напрямую, но и внутри <c>InputCommand</c>, который лежит
    /// в компоненте ввода.
    /// </remarks>
    public sealed class Float2TypeDrawer : ITypeDrawer
    {
        public bool HandlesType(Type type)
        {
            return type == typeof(float2);
        }

        public object DrawAndGetNewValue(Type memberType, string memberName, object value, object target)
        {
            float2 vector = (float2)value;
            Vector2 edited = EditorGUILayout.Vector2Field(memberName, vector);

            return (float2)edited;
        }
    }
}
