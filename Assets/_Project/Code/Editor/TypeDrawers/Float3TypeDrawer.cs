using System;
using Entitas.VisualDebugging.Unity.Editor;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.TypeDrawers
{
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
