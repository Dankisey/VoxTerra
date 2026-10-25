using System;
using _Project.Code.Client.Meta.Session;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.UI.EscapeMenu
{
    // The world keeps running while the menu is open: the game has no pause.
    public sealed class EscapeMenuPresenter : IInitializable, ITickable, IDisposable
    {
        private const string OBJECT_NAME = "EscapeMenu";
        private const string RESUME_BUTTON = "resume-button";
        private const string LEAVE_BUTTON = "leave-button";

        private readonly EscapeMenuState _state;
        private readonly ISessionControl _session;
        private readonly PanelSettings _panelSettings;
        private readonly VisualTreeAsset _layout;

        private UIDocument _document;
        private Button _resume;
        private Button _leave;

        public EscapeMenuPresenter(EscapeMenuState state, ISessionControl session, PanelSettings panelSettings, VisualTreeAsset layout)
        {
            _state = state;
            _session = session;
            _panelSettings = panelSettings;
            _layout = layout;
        }

        public void Initialize()
        {
            // UIDocument builds its tree in OnEnable, so the layout must be set while the object is inactive.
            GameObject menuObject = new GameObject(OBJECT_NAME);
            menuObject.SetActive(false);
            _document = menuObject.AddComponent<UIDocument>();
            _document.panelSettings = _panelSettings;
            _document.visualTreeAsset = _layout;
            menuObject.SetActive(true);
            VisualElement root = _document.rootVisualElement;
            _resume = root.Q<Button>(RESUME_BUTTON);
            _leave = root.Q<Button>(LEAVE_BUTTON);
            _resume.clicked += Close;
            _leave.clicked += OnLeaveClicked;
            Show(false);
        }

        public void Tick()
        {
            Keyboard keyboard = Keyboard.current;
            bool isEscapePressed = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;

            if (isEscapePressed)
                Show(_state.IsOpen == false);
        }

        public void Dispose()
        {
            _state.IsOpen = false;
            bool hasDocument = _document != null;

            if (hasDocument == false)
                return;

            _resume.clicked -= Close;
            _leave.clicked -= OnLeaveClicked;
            Object.Destroy(_document.gameObject);
            _document = null;
        }

        private void Close()
        {
            Show(false);
        }

        private void OnLeaveClicked()
        {
            _leave.SetEnabled(false);
            _session.LeaveAsync().Forget();
        }

        private void Show(bool isOpen)
        {
            _state.IsOpen = isOpen;
            _document.rootVisualElement.style.display = isOpen ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
