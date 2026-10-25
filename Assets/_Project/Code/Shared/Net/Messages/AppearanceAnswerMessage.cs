using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    public readonly struct AppearanceAnswerMessage : IBroadcast
    {
        public readonly bool IsAccepted;

        public AppearanceAnswerMessage(bool isAccepted)
        {
            IsAccepted = isAccepted;
        }
    }
}
