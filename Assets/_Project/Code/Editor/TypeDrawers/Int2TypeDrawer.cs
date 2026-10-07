using System;
using Entitas.VisualDebugging.Unity.Editor;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.TypeDrawers
{
    /// <summary>Две целые координаты без рекурсивного раскрытия swizzle-свойств Mathematics.</summary>
    public sealed class Int2TypeDrawer : ITypeDrawer
    {
        public bool HandlesType(Type type)
        {
            return type == typeof(int2);
        }

        public object DrawAndGetNewValue(Type memberType, string memberName, object value, object target)
        {
            int2 coordinate = (int2)value;
            Vector2Int edited = EditorGUILayout.Vector2IntField(memberName, new Vector2Int(coordinate.x, coordinate.y));

            return new int2(edited.x, edited.y);
        }
    }
}
