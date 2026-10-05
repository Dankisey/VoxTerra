using System;
using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Shared.Inspector;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Inspector
{
    /// <summary>Рисует поле <c>[SerializeReference]</c> одной строкой выбора типа и полями выбранного типа под ней.</summary>
    /// <remarks>
    /// Без заголовков, сворачиваний и служебных подписей: в инспекторе видно «что выбрано» и «какие у него числа».
    /// Список типов — все не абстрактные <c>[Serializable]</c>-наследники типа поля; имя и подсказку
    /// даёт <see cref="InspectorNameForTypeAttribute"/>, иначе — имя класса без хвоста «Data».
    /// </remarks>
    [CustomPropertyDrawer(typeof(TypeDropdownAttribute))]
    public sealed class TypeDropdownDrawer : PropertyDrawer
    {
        private const string NONE = "None";
        private const string DATA_SUFFIX = "Data";
        private const float SPACING = 2f;

        private static readonly Dictionary<Type, TypeChoice[]> ChoicesByBase = new Dictionary<Type, TypeChoice[]>();

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;

            if (property.propertyType != SerializedPropertyType.ManagedReference)
                return height;

            foreach (SerializedProperty child in VisibleChildrenOf(property))
                height += EditorGUI.GetPropertyHeight(child, true) + SPACING;

            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.ManagedReference)
            {
                EditorGUI.LabelField(position, label.text, "[TypeDropdown] needs [SerializeReference]");

                return;
            }

            EditorGUI.BeginProperty(position, label, property);

            Rect line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            DrawChoice(line, property, label);
            DrawChildren(position, line, property);

            EditorGUI.EndProperty();
        }

        private void DrawChoice(Rect line, SerializedProperty property, GUIContent label)
        {
            TypeChoice[] choices = ChoicesFor(BaseTypeOf(fieldInfo));
            Type current = property.managedReferenceValue?.GetType();
            int currentIndex = IndexOf(choices, current);
            GUIContent[] options = OptionsOf(choices);
            GUIContent shownLabel = new GUIContent(label.text, currentIndex > 0 ? choices[currentIndex].Description : label.tooltip);

            int chosenIndex = EditorGUI.Popup(line, shownLabel, currentIndex, options);

            if (chosenIndex == currentIndex)
                return;

            Type chosen = choices[chosenIndex].Type;
            property.managedReferenceValue = chosen == null ? null : Activator.CreateInstance(chosen);
            property.serializedObject.ApplyModifiedProperties();
        }

        private static void DrawChildren(Rect position, Rect line, SerializedProperty property)
        {
            float y = line.yMax + SPACING;

            EditorGUI.indentLevel++;

            foreach (SerializedProperty child in VisibleChildrenOf(property))
            {
                float height = EditorGUI.GetPropertyHeight(child, true);
                Rect childRect = new Rect(position.x, y, position.width, height);
                EditorGUI.PropertyField(childRect, child, true);
                y += height + SPACING;
            }

            EditorGUI.indentLevel--;
        }

        private static IEnumerable<SerializedProperty> VisibleChildrenOf(SerializedProperty property)
        {
            if (property.managedReferenceValue == null)
                yield break;

            SerializedProperty child = property.Copy();
            SerializedProperty end = property.GetEndProperty();
            bool hasNext = child.NextVisible(true);

            while (hasNext && SerializedProperty.EqualContents(child, end) == false)
            {
                yield return child.Copy();
                hasNext = child.NextVisible(false);
            }
        }

        private static Type BaseTypeOf(FieldInfo field)
        {
            Type type = field.FieldType;

            if (type.IsArray)
                return type.GetElementType();

            bool isList = type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>);

            return isList ? type.GetGenericArguments()[0] : type;
        }

        private static TypeChoice[] ChoicesFor(Type baseType)
        {
            if (ChoicesByBase.TryGetValue(baseType, out TypeChoice[] cached))
                return cached;

            List<TypeChoice> choices = new List<TypeChoice> { new TypeChoice(null, NONE, string.Empty) };

            foreach (Type type in TypeCache.GetTypesDerivedFrom(baseType))
            {
                bool isUsable = type.IsAbstract == false && type.IsGenericType == false && type.IsSerializable;

                if (isUsable)
                    choices.Add(ChoiceOf(type));
            }

            choices.Sort(1, choices.Count - 1, Comparer<TypeChoice>.Create((left, right) => string.CompareOrdinal(left.Name, right.Name)));
            TypeChoice[] result = choices.ToArray();
            ChoicesByBase[baseType] = result;

            return result;
        }

        private static TypeChoice ChoiceOf(Type type)
        {
            InspectorNameForTypeAttribute naming = type.GetCustomAttribute<InspectorNameForTypeAttribute>();

            if (naming != null)
                return new TypeChoice(type, naming.Name, naming.Description);

            string name = type.Name.EndsWith(DATA_SUFFIX) ? type.Name.Substring(0, type.Name.Length - DATA_SUFFIX.Length) : type.Name;

            return new TypeChoice(type, ObjectNames.NicifyVariableName(name), string.Empty);
        }

        private static int IndexOf(TypeChoice[] choices, Type type)
        {
            for (int i = 0; i < choices.Length; i++)
            {
                if (choices[i].Type == type)
                    return i;
            }

            return 0;
        }

        private static GUIContent[] OptionsOf(TypeChoice[] choices)
        {
            GUIContent[] options = new GUIContent[choices.Length];

            for (int i = 0; i < choices.Length; i++)
                options[i] = new GUIContent(choices[i].Name, choices[i].Description);

            return options;
        }

        private readonly struct TypeChoice
        {
            public readonly Type Type;
            public readonly string Name;
            public readonly string Description;

            public TypeChoice(Type type, string name, string description)
            {
                Type = type;
                Name = name;
                Description = description;
            }
        }
    }
}
