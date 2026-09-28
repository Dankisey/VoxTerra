using Unity.Mathematics;

namespace _Project.Code.Shared.Net
{
    /// <summary>Последняя настоящая команда владельца: ею достраивается тик, за который команды не пришло.</summary>
    /// <remarks>
    /// Такая команда от FishNet — нули с локальным тиком владельца. Опасны два поля: нулевой курс
    /// разворачивает боевого персонажа на +Z, а заявленный тик из локальной оси возвращает «сейчас»
    /// в прошлое, и истёкшие сроки оживают. Оси и кнопки остаются нулями: на пропущенном тике
    /// персонаж честно останавливается. Точка прицела тоже помнится: отпущенная на пропущенном
    /// тике кнопка — это выпуск стрелы, и целиться он обязан туда же. И цель под перекрестием:
    /// способность из буфера может стартовать на таком тике, и без цели сервер ей откажет, а
    /// владелец — нет. Разбор — в <c>.claude/pitfalls/fishnet.md</c>.
    /// </remarks>
    public struct LastKnownInput
    {
        private float _yaw;
        private float _pitch;
        private float3 _cameraPosition;
        private float3 _aimPoint;
        private uint _aimTargetNetworkId;
        private long _claimedTickOffset;

        public void Remember(InputCommand command)
        {
            _yaw = command.Yaw;
            _pitch = command.Pitch;
            _cameraPosition = command.CameraPosition;
            _aimPoint = command.AimPoint;
            _aimTargetNetworkId = command.AimTargetNetworkId;
            _claimedTickOffset = (long)command.ClaimedTick - command.Tick;
        }

        public InputCommand Filled(InputCommand missing)
        {
            return new InputCommand(
                missing.Tick,
                missing.MoveAxis,
                _yaw,
                _pitch,
                missing.IsJumpHeld,
                missing.HeldButtons,
                missing.PressedButtons,
                missing.CombatZoom,
                missing.RequestId,
                ClaimedTickOf(missing.Tick),
                _cameraPosition,
                _aimPoint,
                _aimTargetNetworkId
            );
        }

        /// <remarks>
        /// Смещение между осями постоянно, поэтому хватает запомнить его с последней настоящей команды.
        /// Результат ниже нуля значит, что настоящих команд ещё не было, — подставлять нечего.
        /// </remarks>
        private uint ClaimedTickOf(uint tick)
        {
            long claimed = tick + _claimedTickOffset;
            bool isClaimedTickKnown = claimed > 0L;

            return isClaimedTickKnown ? (uint)claimed : tick;
        }
    }
}
