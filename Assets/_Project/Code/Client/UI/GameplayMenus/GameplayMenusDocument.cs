using System;
using _Project.Code.Client.UI.Screens;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.UI.GameplayMenus
{
    // Created on first use, so every presenter can read the tree from Initialize in any order.
    public sealed class GameplayMenusDocument : IMenuRoot, IDisposable
    {
        private const string OBJECT_NAME = "GameplayMenus";
        // Menus draw above every other gameplay document, the HUD included.
        private const float SORTING_ORDER = 100f;

        private readonly PanelSettings _panelSettings;
        private readonly VisualTreeAsset _layout;

        private UIDocument _document;

        public GameplayMenusDocument(PanelSettings panelSettings, VisualTreeAsset layout)
        {
            _panelSettings = panelSettings;
            _layout = layout;
        }

        public VisualElement Root => Document.rootVisualElement;

        private UIDocument Document => _document != null ? _document : Create();

        public void Dispose()
        {
            bool hasDocument = _document != null;

            if (hasDocument == false)
                return;

            Object.Destroy(_document.gameObject);
            _document = null;
        }

        // UIDocument builds its tree in OnEnable, so the layout must be set while the object is inactive.
        private UIDocument Create()
        {
            GameObject menuObject = new GameObject(OBJECT_NAME);
            menuObject.SetActive(false);
            _document = menuObject.AddComponent<UIDocument>();
            _document.panelSettings = _panelSettings;
            _document.visualTreeAsset = _layout;
            _document.sortingOrder = SORTING_ORDER;
            menuObject.SetActive(true);

            return _document;
        }
    }
}
