using System;
using _Project.Code.Client.UI.Screens;
using _Project.Code.Client.UI.GameplayMenus.CharacterEditor;
using _Project.Code.Shared.Characters;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.GameplayMenus.PalettePicker
{
    public sealed class PalettePickerView : IInitializable, IDisposable
    {
        private const string SCREEN = "palette-screen";
        private const string STAGE_AREA = "palette-stage-area";
        private const string TITLE_LABEL = "palette-title";
        private const string GRID = "palette-grid";
        private const string BACK_BUTTON = "palette-back-button";
        private const string SWATCH_CLASS = "game-palette-picker__swatch";
        private const string SELECTED_SWATCH_CLASS = "game-palette-picker__swatch--selected";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly PalettePickerViewModel _viewModel;
        private readonly ElementBinder _binder;

        private CharacterStageInput _stageInput;
        private MenuScreen _screen;
        private Label _title;
        private VisualElement _grid;

        public PalettePickerView(IMenuRoot root, MenuScreenStack screens, PalettePickerViewModel viewModel, ElementBinder binder)
        {
            _root = root;
            _screens = screens;
            _viewModel = viewModel;
            _binder = binder;
        }

        public void Initialize()
        {
            VisualElement screen = _root.Root.Q(SCREEN);
            Button back = screen.Q<Button>(BACK_BUTTON);
            _stageInput = new CharacterStageInput(screen.Q(STAGE_AREA), _viewModel.Turn, _viewModel.Zoom);
            _title = screen.Q<Label>(TITLE_LABEL);
            _grid = screen.Q(GRID);
            _screen = new MenuScreen(screen, back).WithBack(_viewModel.Cancel);
            back.clicked += _viewModel.Cancel;
            _binder.Subscribe(_viewModel.IsOpen, OnOpenChanged);
        }

        public void Dispose()
        {
            _stageInput.Dispose();
            _binder.Dispose();
        }

        private void OnOpenChanged(bool isOpen)
        {
            if (isOpen == false)
            {
                _screens.Close(_screen);

                return;
            }

            _title.text = _viewModel.Title;
            Button selected = BuildSwatches();
            _screens.Open(_screen);

            if (selected != null)
                selected.schedule.Execute(selected.Focus);
        }

        private Button BuildSwatches()
        {
            _grid.Clear();
            ColorRamp[] colors = _viewModel.Colors;
            int selectedIndex = _viewModel.SelectedIndex;
            Button selected = null;

            for (int index = 0; index < colors.Length; index++)
            {
                int colorIndex = index;
                Button swatch = new Button(() => _viewModel.Pick(colorIndex));
                swatch.AddToClassList(SWATCH_CLASS);
                swatch.style.backgroundColor = _viewModel.SwatchColorOf(colors[index]);
                swatch.RegisterCallback<FocusInEvent>(_ => _viewModel.Preview(colorIndex));
                _grid.Add(swatch);

                if (index != selectedIndex)
                    continue;

                swatch.AddToClassList(SELECTED_SWATCH_CLASS);
                selected = swatch;
            }

            return selected;
        }
    }
}
