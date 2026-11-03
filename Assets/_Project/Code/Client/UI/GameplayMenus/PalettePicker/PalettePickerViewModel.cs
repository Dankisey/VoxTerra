using _Project.Code.Client.UI.GameplayMenus.CharacterEditor;
using _Project.Code.Shared.Characters;
using R3;
using UnityEngine;

namespace _Project.Code.Client.UI.GameplayMenus.PalettePicker
{
    // The stage tries on the focused color; only a pick changes the appearance, and leaving restores it.
    public sealed class PalettePickerViewModel
    {
        private readonly CharacterEditorViewModel _editor;
        private readonly ReactiveProperty<bool> _isOpen = new(false);

        public PalettePickerViewModel(CharacterEditorViewModel editor)
        {
            _editor = editor;
        }

        public ReadOnlyReactiveProperty<bool> IsOpen => _isOpen;
        public AppearancePalette Palette { get; private set; }
        public string Title => Palette.ToString();
        public ColorRamp[] Colors => _editor.Choices.ColorsOf(_editor.Appearance.CurrentValue, Palette);
        public int SelectedIndex => _editor.Choices.SelectedColorOf(_editor.Appearance.CurrentValue, Palette);

        public Color SwatchColorOf(ColorRamp ramp)
        {
            return _editor.Choices.SwatchColorOf(ramp);
        }

        public void Open(AppearancePalette palette)
        {
            Palette = palette;
            _isOpen.Value = true;
        }

        public void Turn(float pixels)
        {
            _editor.Turn(pixels);
        }

        public void Zoom(float steps)
        {
            _editor.Zoom(steps);
        }

        public void Preview(int index)
        {
            if (_isOpen.Value)
                _editor.PreviewColor(Palette, index);
        }

        public void Pick(int index)
        {
            _editor.PickColor(Palette, index);
            _isOpen.Value = false;
        }

        public void Cancel()
        {
            _editor.EndPreview();
            _isOpen.Value = false;
        }
    }
}
