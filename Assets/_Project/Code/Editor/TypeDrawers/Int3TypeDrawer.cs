using System;
using Entitas.VisualDebugging.Unity.Editor;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.TypeDrawers
{
    /// <summary>Рисует координату чанка без рекурсивного обхода swizzle-свойств Mathematics.</summary>
    public sealed class Int3TypeDrawer : ITypeDrawer
    {
        public bool HandlesType(Type type)
        {
            return type == typeof(int3);
        }

        public object DrawAndGetNewValue(Type memberType, string memberName, object value, object target)
        {
            int3 vector = (int3)value;
            Vector3Int edited = EditorGUILayout.Vector3IntField(memberName, new Vector3Int(vector.x, vector.y, vector.z));

            return new int3(edited.x, edited.y, edited.z);
        }
    }
}
