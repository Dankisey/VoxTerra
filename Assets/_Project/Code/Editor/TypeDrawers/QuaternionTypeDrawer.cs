using System;
using Entitas.VisualDebugging.Unity.Editor;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.TypeDrawers
{
    /// <summary>
    /// Рисует <see cref="quaternion"/> в инспекторе сущностей Entitas углами Эйлера.
    /// </summary>
    /// <remarks>
    /// Углы, а не четыре числа: на глаз поворот читается только градусами. Обратно они
    /// переводятся сразу, поэтому поле остаётся редактируемым.
    ///
    /// Как и у остальных типов <c>Unity.Mathematics</c>, без своего отрисовщика инспектор
    /// уходит в рекурсию по swizzle-свойствам поля <c>value</c> и роняет редактор.
    /// </remarks>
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
