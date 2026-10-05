using System.Collections.Generic;
using _Project.Code.Shared.AI;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Рисует ключ состояния-цели перехода списком имён состояний того же поведения.</summary>
    /// <remarks>
    /// В поле лежит устойчивый ключ, а человек видит имя: переименование состояния не ломает переход.
    /// Ключ, которого больше нет, показывается как «missing» — такой переход не пропустит валидатор.
    /// </remarks>
    [CustomPropertyDrawer(typeof(MobStateLinkAttribute))]
    public sealed class MobStateLinkDrawer : PropertyDrawer
    {
        private const string MISSING = "(missing state)";
        private const string NOT_CHOSEN = "(choose a state)";
        private const string UNNAMED = "(unnamed)";

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            MobBehaviourDefinition behaviour = property.serializedObject.targetObject as MobBehaviourDefinition;

            if (behaviour == null || property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.PropertyField(position, property, label);

                return;
            }

            List<string> keys = new List<string>();
            List<GUIContent> options = new List<GUIContent>();

            foreach (MobStateData state in behaviour.States)
            {
                if (state == null || string.IsNullOrEmpty(state.Key))
                    continue;

                keys.Add(state.Key);
                options.Add(new GUIContent(string.IsNullOrEmpty(state.Name) ? UNNAMED : state.Name));
            }

            int currentIndex = keys.IndexOf(property.stringValue);
            bool isMissing = currentIndex < 0;

            if (isMissing)
            {
                string shown = string.IsNullOrEmpty(property.stringValue) ? NOT_CHOSEN : MISSING;
                options.Insert(0, new GUIContent(shown));
                keys.Insert(0, property.stringValue);
                currentIndex = 0;
            }

            EditorGUI.BeginProperty(position, label, property);
            int chosenIndex = EditorGUI.Popup(position, label, currentIndex, options.ToArray());

            if (chosenIndex != currentIndex)
                property.stringValue = keys[chosenIndex];

            EditorGUI.EndProperty();
        }
    }
}
