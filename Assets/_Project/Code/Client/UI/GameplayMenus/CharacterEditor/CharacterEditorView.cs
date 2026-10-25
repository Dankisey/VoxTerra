using System;
using System.Collections.Generic;
using _Project.Code.Client.UI.GameplayMenus.EscapeMenu;
using _Project.Code.Client.UI.GameplayMenus.PalettePicker;
using _Project.Code.Client.UI.Screens;
using _Project.Code.Shared.Characters;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.GameplayMenus.CharacterEditor
{
    public sealed class CharacterEditorView : IInitializable, IDisposable
    {
        private const string SCREEN = "editor-screen";
        private const string ROW_PREFIX = "editor-row-";
        private const string PALETTE_PREFIX = "editor-palette-";
        private const string ROW_TITLE = "editor-row-title";
        private const string ROW_VALUE = "editor-row-value";
        private const string ROW_PREVIOUS = "editor-row-previous";
        private const string ROW_NEXT = "editor-row-next";
        private const string PALETTE_COLOR = "editor-palette-color";
        private const string PALETTE_BUTTON = "editor-palette-button";
        private const string ERROR_LABEL = "editor-error";
        private const string RANDOM_BUTTON = "editor-random-button";
        private const string DONE_BUTTON = "editor-done-button";
        private const string STAGE_AREA = "editor-stage-area";
        private const string PENDING_TEXT = "Waiting...";
        private const int PREVIOUS = -1;
        private const int NEXT = 1;
        // One wheel notch reports a delta of this size.
        private const float WHEEL_NOTCH = 3f;

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly CharacterEditorViewModel _viewModel;
        private readonly ElementBinder _binder;
        private readonly EscapeMenuView _escapeMenu;
        private readonly PalettePickerViewModel _palettePicker;
        private readonly Dictionary<AppearanceRow, EditorRow> _rows = new();
        private readonly Dictionary<AppearancePalette, VisualElement> _colors = new();

        private MenuScreen _screen;
        private Button _done;
        private bool _isDragging;

        public CharacterEditorView(
            IMenuRoot root,
            MenuScreenStack screens,
            CharacterEditorViewModel viewModel,
            ElementBinder binder,
            EscapeMenuView escapeMenu,
            PalettePickerViewModel palettePicker
        )
        {
            _root = root;
            _screens = screens;
            _viewModel = viewModel;
            _binder = binder;
            _escapeMenu = escapeMenu;
            _palettePicker = palettePicker;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            VisualElement screen = root.Q(SCREEN);
            _done = screen.Q<Button>(DONE_BUTTON);
            _screen = new MenuScreen(screen, _done).WithBack(OnBack);

            FindRows(screen);
            FindPalettes(screen);
            BindStageArea(screen.Q(STAGE_AREA));

            screen.Q<Button>(RANDOM_BUTTON).clicked += _viewModel.Randomize;
            _done.clicked += _viewModel.Done;
            _binder.BindText(screen.Q<Label>(ERROR_LABEL), _viewModel.Error);
            _binder.BindPending(_done, _viewModel.IsPending, PENDING_TEXT);
            _binder.Subscribe(_viewModel.Appearance, Refresh);
            _binder.Subscribe(_viewModel.IsOpen, OnOpenChanged);
        }

        public void Dispose()
        {
            _binder.Dispose();
        }

        private void FindRows(VisualElement screen)
        {
            foreach (AppearanceRow row in _viewModel.Choices.Rows)
            {
                VisualElement element = screen.Q(ROW_PREFIX + NameOf(row));
                EditorRow editorRow = new EditorRow(element, element.Q<Label>(ROW_TITLE), element.Q<Label>(ROW_VALUE));
                element.Q<Button>(ROW_PREVIOUS).clicked += () => _viewModel.Step(row, PREVIOUS);
                element.Q<Button>(ROW_NEXT).clicked += () => _viewModel.Step(row, NEXT);
                _rows.Add(row, editorRow);
            }
        }

        private void FindPalettes(VisualElement screen)
        {
            foreach (AppearancePalette palette in _viewModel.Choices.Palettes)
            {
                VisualElement row = screen.Q(PALETTE_PREFIX + NameOf(palette));
                row.Q<Button>(PALETTE_BUTTON).clicked += () => _palettePicker.Open(palette);
                _colors.Add(palette, row.Q(PALETTE_COLOR));
            }
        }

        private void BindStageArea(VisualElement area)
        {
            area.RegisterCallback<PointerDownEvent>(OnStagePointerDown);
            area.RegisterCallback<PointerMoveEvent>(OnStagePointerMove);
            area.RegisterCallback<PointerUpEvent>(OnStagePointerUp);
            area.RegisterCallback<WheelEvent>(OnStageWheel);
        }

        private void Refresh(AppearanceSet appearance)
        {
            AppearanceChoices choices = _viewModel.Choices;

            foreach (KeyValuePair<AppearanceRow, EditorRow> pair in _rows)
            {
                EditorRow row = pair.Value;
                row.Root.EnableInClassList(MenuScreen.HIDDEN_CLASS, choices.IsShown(appearance, pair.Key) == false);
                row.Title.text = choices.TitleOf(appearance, pair.Key);
                row.Value.text = choices.ValueOf(appearance, pair.Key);
            }

            foreach (KeyValuePair<AppearancePalette, VisualElement> pair in _colors)
                pair.Value.style.backgroundColor = SelectedColorOf(appearance, pair.Key);
        }

        private Color SelectedColorOf(AppearanceSet appearance, AppearancePalette palette)
        {
            Color[] colors = _viewModel.Choices.ColorsOf(appearance, palette);
            int selected = _viewModel.Choices.SelectedColorOf(appearance, palette);

            return selected < colors.Length ? colors[selected] : Color.clear;
        }

        private void OnOpenChanged(bool isOpen)
        {
            if (isOpen)
                _screens.Open(_screen);
            else
                _screens.Close(_screen);
        }

        // The first appearance has no way back into the world, so Esc offers the session menu instead.
        private void OnBack()
        {
            if (_viewModel.IsFirstAppearance)
                _escapeMenu.Open();
            else
                _viewModel.CloseUnlessFirstAppearance();
        }

        private void OnStagePointerDown(PointerDownEvent pointerDown)
        {
            _isDragging = true;
            pointerDown.target.CapturePointer(pointerDown.pointerId);
        }

        private void OnStagePointerMove(PointerMoveEvent pointerMove)
        {
            if (_isDragging)
                _viewModel.Turn(pointerMove.deltaPosition.x);
        }

        private void OnStagePointerUp(PointerUpEvent pointerUp)
        {
            _isDragging = false;
            pointerUp.target.ReleasePointer(pointerUp.pointerId);
        }

        private void OnStageWheel(WheelEvent wheel)
        {
            _viewModel.Zoom(-wheel.delta.y / WHEEL_NOTCH);
        }

        private string NameOf(AppearanceRow row)
        {
            return row.ToString().ToLowerInvariant();
        }

        private string NameOf(AppearancePalette palette)
        {
            return palette.ToString().ToLowerInvariant();
        }

        private readonly struct EditorRow
        {
            public readonly VisualElement Root;
            public readonly Label Title;
            public readonly Label Value;

            public EditorRow(VisualElement root, Label title, Label value)
            {
                Root = root;
                Title = title;
                Value = value;
            }
        }
    }
}
