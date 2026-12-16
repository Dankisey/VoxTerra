namespace _Project.Code.Shared.Net.Input
{
    public sealed class RemoteStepInputPicker
    {
        private readonly RemoteInputSanitizer _remoteInputSanitizer;

        private LastKnownInput _lastKnownInput;
        private InputCommand _pickedCommand;
        private bool _hasPickedCommand;
        private PlayerInputButtons _pressesForThisStep;
        private PlayerInputButtons _pressesForNextStep;
        private uint _lastFillClaimedTick;
        private bool _hasFilled;

        public RemoteStepInputPicker(RemoteInputSanitizer remoteInputSanitizer)
        {
            _remoteInputSanitizer = remoteInputSanitizer;
        }

        public bool HasRealCommand { get; private set; }

        public void Receive(InputCommand command, bool isRealCommand)
        {
            if (isRealCommand == false)
                return;

            InputCommand finiteCommand = _remoteInputSanitizer.WithFiniteValues(command, _lastKnownInput.Filled(command));
            bool isStale = _hasFilled && command.ClaimedTick <= _lastFillClaimedTick;

            _lastKnownInput.Remember(finiteCommand);
            HasRealCommand = true;

            if (isStale)
            {
                _pressesForThisStep |= finiteCommand.PressedButtons;

                return;
            }

            if (_hasPickedCommand)
            {
                _pressesForNextStep |= finiteCommand.PressedButtons;

                return;
            }

            _pickedCommand = finiteCommand;
            _hasPickedCommand = true;
        }

        public InputCommand TakeStepInput(uint serverTick)
        {
            InputCommand stepInput = _hasPickedCommand ? PickedStepInput(serverTick) : FillStepInput(serverTick);
            stepInput.PressedButtons |= _pressesForThisStep;

            _pressesForThisStep = _pressesForNextStep;
            _pressesForNextStep = PlayerInputButtons.None;
            _hasPickedCommand = false;

            return stepInput;
        }

        private InputCommand PickedStepInput(uint serverTick)
        {
            return _remoteInputSanitizer.Sanitize(_pickedCommand, _pickedCommand, serverTick);
        }

        private InputCommand FillStepInput(uint serverTick)
        {
            InputCommand fill = _remoteInputSanitizer.SanitizeFill(_lastKnownInput.Filled(default(InputCommand)), serverTick);

            _lastFillClaimedTick = fill.ClaimedTick;
            _hasFilled = true;

            return fill;
        }
    }
}
