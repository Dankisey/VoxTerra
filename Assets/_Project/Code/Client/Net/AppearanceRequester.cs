using System;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Net.Messages;
using FishNet.Managing;
using FishNet.Transporting;
using Zenject;

namespace _Project.Code.Client.Net
{
    public sealed class AppearanceRequester : IInitializable, IDisposable
    {
        public event Action FirstAppearanceNeeded;
        public event Action<bool> Answered;

        private readonly NetworkManager _network;

        public AppearanceRequester(NetworkManager network)
        {
            _network = network;
        }

        public bool IsFirstAppearanceNeeded { get; private set; }

        public void Initialize()
        {
            _network.ClientManager.RegisterBroadcast<AppearanceNeededMessage>(OnAppearanceNeeded);
            _network.ClientManager.RegisterBroadcast<AppearanceAnswerMessage>(OnAnswered);
        }

        public void Dispose()
        {
            _network.ClientManager.UnregisterBroadcast<AppearanceNeededMessage>(OnAppearanceNeeded);
            _network.ClientManager.UnregisterBroadcast<AppearanceAnswerMessage>(OnAnswered);
        }

        public void Send(AppearanceSet appearance)
        {
            _network.ClientManager.Broadcast(new AppearanceRequestMessage(appearance));
        }

        private void OnAppearanceNeeded(AppearanceNeededMessage message, Channel channel)
        {
            IsFirstAppearanceNeeded = true;
            FirstAppearanceNeeded?.Invoke();
        }

        private void OnAnswered(AppearanceAnswerMessage message, Channel channel)
        {
            if (message.IsAccepted)
                IsFirstAppearanceNeeded = false;

            Answered?.Invoke(message.IsAccepted);
        }
    }
}
