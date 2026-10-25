using System;
using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Stage;
using _Project.Code.Shared.Characters;
using R3;
using Zenject;

namespace _Project.Code.Client.UI.GameplayMenus.CharacterEditor
{
    // The server decides: Done only sends a request, and the editor closes when the server accepts it.
    public sealed class CharacterEditorViewModel : IInitializable, IDisposable
    {
        private const string REJECTED_TEXT = "The server did not accept this appearance.";

        private readonly CharacterPartCatalog _catalog;
        private readonly AppearanceChoices _choices;
        private readonly AppearancePartPicker _partPicker;
        private readonly PlayerProfileStore _profile;
        private readonly AppearanceRequester _requester;
        private readonly CharacterStage _stage;
        private readonly LocalPlayerEntity _localPlayer;
        private readonly PickedAppearance _picked = new();
        private readonly System.Random _random = new();
        private readonly ReactiveProperty<AppearanceSet> _appearance = new();
        private readonly ReactiveProperty<bool> _isOpen = new(false);
        private readonly ReactiveProperty<bool> _isPending = new(false);
        private readonly ReactiveProperty<string> _error = new(string.Empty);

        public CharacterEditorViewModel(
            CharacterPartCatalog catalog,
            AppearanceChoices choices,
            AppearancePartPicker partPicker,
            PlayerProfileStore profile,
            AppearanceRequester requester,
            CharacterStage stage,
            Contexts contexts
        )
        {
            _catalog = catalog;
            _choices = choices;
            _partPicker = partPicker;
            _profile = profile;
            _requester = requester;
            _stage = stage;
            _localPlayer = new LocalPlayerEntity(contexts.game);
        }

        public AppearanceChoices Choices => _choices;
        public ReadOnlyReactiveProperty<AppearanceSet> Appearance => _appearance;
        public ReadOnlyReactiveProperty<bool> IsOpen => _isOpen;
        public ReadOnlyReactiveProperty<bool> IsPending => _isPending;
        public ReadOnlyReactiveProperty<string> Error => _error;
        public bool IsFirstAppearance => _requester.IsFirstAppearanceNeeded;
        public bool CanChangeLive => _localPlayer.Entity != null;

        public void Initialize()
        {
            _requester.FirstAppearanceNeeded += OpenForFirstAppearance;
            _requester.Answered += OnAnswered;
        }

        public void Dispose()
        {
            _requester.FirstAppearanceNeeded -= OpenForFirstAppearance;
            _requester.Answered -= OnAnswered;
        }

        public void OpenForFirstAppearance()
        {
            AppearanceSet remembered = _profile.LastAppearance;
            bool isUsable = _partPicker.TryPick(remembered, _catalog, _picked);
            Open(isUsable ? remembered : _catalog.DefaultAppearance);
        }

        public void OpenForChange()
        {
            GameEntity entity = _localPlayer.Entity;
            bool hasAppearance = entity != null && entity.hasAppearance;

            if (hasAppearance)
                Open(entity.appearance.Value);
        }

        public void CloseUnlessFirstAppearance()
        {
            if (IsFirstAppearance)
                return;

            _isOpen.Value = false;
            _stage.Hide();
        }

        public void Step(AppearanceRow row, int direction)
        {
            Show(_choices.Step(_appearance.Value, row, direction));
        }

        public void PickColor(AppearancePalette palette, int index)
        {
            Show(_choices.WithColor(_appearance.Value, palette, index));
        }

        public void PreviewColor(AppearancePalette palette, int index)
        {
            _stage.Show(_choices.WithColor(_appearance.Value, palette, index));
        }

        public void EndPreview()
        {
            _stage.Show(_appearance.Value);
        }

        public void Randomize()
        {
            Show(_choices.Random(_random));
        }

        public void Turn(float pixels)
        {
            _stage.Turn(pixels);
        }

        public void Zoom(float steps)
        {
            _stage.Zoom(steps);
        }

        public void Done()
        {
            if (_isPending.Value)
                return;

            _error.Value = string.Empty;
            _isPending.Value = true;
            _requester.Send(_appearance.Value);
        }

        private void Open(AppearanceSet appearance)
        {
            _error.Value = string.Empty;
            _isPending.Value = false;
            _isOpen.Value = true;
            Show(appearance);
        }

        private void Show(AppearanceSet appearance)
        {
            _appearance.Value = appearance;
            _stage.Show(appearance);
        }

        private void OnAnswered(bool isAccepted)
        {
            if (_isPending.Value == false)
                return;

            _isPending.Value = false;

            if (isAccepted == false)
            {
                _error.Value = REJECTED_TEXT;

                return;
            }

            _profile.RememberAppearance(_appearance.Value);
            _isOpen.Value = false;
            _stage.Hide();
        }
    }
}
