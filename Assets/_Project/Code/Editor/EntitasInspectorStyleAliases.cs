using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor
{
    /// <summary>
    /// Возвращает инспектору сущностей Entitas стили поиска, которые Unity переименовала.
    /// </summary>
    /// <remarks>
    /// Без этого инспектор Entitas показывает заголовок «Components (N)» и <b>ничего под ним</b>:
    /// список компонентов не рисуется вовсе, а консоль забивается парой исключений на каждый
    /// кадр перерисовки.
    ///
    /// Причина — в опечатке, которая когда-то была у самой Unity. Встроенные стили поля поиска
    /// назывались <c>ToolbarSeachTextField</c> (без «r» в «Search»), и <c>EditorLayout</c>
    /// из <c>DesperateDevs.Unity.Editor</c> ищет их именно так. В Unity 6 опечатку исправили,
    /// стиль теперь <c>ToolbarSearchTextField</c>. Старого имени больше нет,
    /// <c>GUISkin.FindStyle</c> отдаёт <c>null</c>, и <c>GUILayout.TextField</c> с пустым стилем
    /// падает с <c>NullReferenceException</c>. Дальше рушится разметка IMGUI: группа остаётся
    /// незакрытой, и следующий кадр добавляет <c>ArgumentException</c> про «control 0's position
    /// in a group with only 0 controls».
    ///
    /// Чинится это тем, что в скин добавляется копия нового стиля под старым именем. Правка
    /// живёт у нас, а не в чужих файлах, и потому переживает обновление Entitas. Сами DLL
    /// поправить нельзя: Entitas поставляется собранным.
    ///
    /// Применяется при загрузке домена. Смена темы редактора пересобирает скины и алиасы
    /// теряет — тогда достаточно любой перекомпиляции скриптов.
    /// </remarks>
    [InitializeOnLoad]
    public static class EntitasInspectorStyleAliases
    {
        /// <summary>Старое имя стиля и его нынешнее соответствие.</summary>
        private static readonly (string Missing, string Existing)[] Aliases =
        {
            ("ToolbarSeachTextField", "ToolbarSearchTextField"),
            ("ToolbarSeachCancelButton", "ToolbarSearchCancelButton"),
            ("ToolbarSeachCancelButtonEmpty", "ToolbarSearchCancelButtonEmpty")
        };

        /// <remarks>
        /// Инспектор рисуется скином <see cref="EditorSkin.Inspector"/>, но окна Entitas
        /// встречаются и в сцене, поэтому чинятся оба. У игрового скина нужных исходников нет,
        /// и он сознательно не трогается.
        /// </remarks>
        private static readonly EditorSkin[] SkinKinds = { EditorSkin.Inspector, EditorSkin.Scene };

        static EntitasInspectorStyleAliases()
        {
            for (int i = 0; i < SkinKinds.Length; i++)
                AddAliasesTo(EditorGUIUtility.GetBuiltinSkin(SkinKinds[i]));
        }

        private static void AddAliasesTo(GUISkin skin)
        {
            if (skin == null)
                return;

            List<GUIStyle> styles = new List<GUIStyle>(skin.customStyles);
            bool hasNewStyles = false;

            foreach ((string missing, string existing) in Aliases)
            {
                if (skin.FindStyle(missing) != null)
                    continue;

                GUIStyle source = skin.FindStyle(existing);

                if (source == null)
                    continue;

                styles.Add(new GUIStyle(source) { name = missing });
                hasNewStyles = true;
            }

            if (hasNewStyles == false)
                return;

            // Присвоение массива целиком — единственный способ заставить GUISkin пересобрать
            // свой словарь стилей: правка списка на месте в него не попадёт.
            skin.customStyles = styles.ToArray();
        }
    }
}
