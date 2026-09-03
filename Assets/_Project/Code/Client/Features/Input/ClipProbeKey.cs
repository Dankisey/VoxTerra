using _Project.Code.Client.Presentation.Characters;
using FishNet.Managing;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>
    /// Отладочная клавиша: запускает клип-пробник на своём персонаже.
    /// </summary>
    /// <remarks>
    /// Нужна ровно затем, чтобы связку «чужой клип → наш аватар → наша позиция по тику»
    /// было чем проверить до вехи M5, где на неё ляжет весь бой. Атаки, кулдаунов и фаз
    /// здесь нет: клавиша только ставит номер стартового тика.
    ///
    /// Клип — <b>целиком отображение</b>, поэтому по сети ничего не едет и сервер про него
    /// не знает. В M5 это изменится: удар станет намерением в команде ввода, а стартовый тик
    /// придёт из состояния атаки, посчитанного сервером. Место запуска при этом останется
    /// тем же, поменяется только тот, кто его дёргает.
    /// </remarks>
    public sealed class ClipProbeKey : ITickable
    {
        private readonly NetworkManager _network;
        private readonly CharacterViewRegistry _characters;
        private readonly CharacterAnimationSettings _settings;

        public ClipProbeKey(NetworkManager network, CharacterViewRegistry characters, CharacterAnimationSettings settings)
        {
            _network = network;
            _characters = characters;
            _settings = settings;
        }

        public void Tick()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null || keyboard.f11Key.wasPressedThisFrame == false)
                return;

            if (_network.ClientManager.Started == false)
                return;

            uint tick = _network.TimeManager.Tick;

            foreach (CharacterView character in _characters.Views)
            {
                if (character.IsOwner == false)
                    continue;

                character.Clip.Start(
                    tick,
                    _settings.Pose.ClipTicks,
                    _settings.Pose.ClipStateName,
                    _settings.Pose.ClipBlendInTicks,
                    _settings.Pose.ClipBlendOutTicks);
            }
        }
    }
}
