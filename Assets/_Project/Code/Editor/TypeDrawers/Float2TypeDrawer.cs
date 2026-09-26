using System;
using Entitas.VisualDebugging.Unity.Editor;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.TypeDrawers
{
    /// <remarks>Причина — как у <see cref="Float3TypeDrawer"/>.</remarks>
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
