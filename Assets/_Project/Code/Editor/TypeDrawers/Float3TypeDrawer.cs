using System;
using Entitas.VisualDebugging.Unity.Editor;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.TypeDrawers
{
    /// <summary>
    /// Рисует <see cref="float3"/> в инспекторе сущностей Entitas тремя полями.
    /// </summary>
    /// <remarks>
    /// Без своего отрисовщика инспектор уходит в бесконечную рекурсию и роняет редактор
    /// <c>StackOverflowException</c>. Причина в том, что <c>EntityDrawer</c> для незнакомого
    /// типа перебирает его публичные члены рефлексией, а у типов <c>Unity.Mathematics</c>
    /// есть swizzle-свойства: <c>float3.xxx</c> снова возвращает <c>float3</c>, тот снова
    /// имеет <c>xxx</c>, и так до переполнения стека.
    ///
    /// Entitas находит такие классы сам: он собирает все реализации <c>ITypeDrawer</c>
    /// из редакторских сборок. Регистрировать ничего не нужно, достаточно существовать.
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
