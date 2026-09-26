using System;
using Entitas.VisualDebugging.Unity.Editor;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.TypeDrawers
{
    /// <remarks>Углами Эйлера: поворот на глаз читается только градусами.</remarks>
    public sealed class QuaternionTypeDrawer : ITypeDrawer
    {
        public bool HandlesType(Type type)
        {
            return type == typeof(quaternion);
        }

        public object DrawAndGetNewValue(Type memberType, string memberName, object value, object target)
        {
            quaternion rotation = (quaternion)value;
            Vector3 angles = ((Quaternion)rotation).eulerAngles;
            Vector3 edited = EditorGUILayout.Vector3Field(memberName, angles);

            return (quaternion)Quaternion.Euler(edited);
        }
    }
}
