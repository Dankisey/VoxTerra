using _Project.Code.Shared.Characters;
using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    public readonly struct AppearanceRequestMessage : IBroadcast
    {
        public readonly AppearanceSet Appearance;

        public AppearanceRequestMessage(AppearanceSet appearance)
        {
            Appearance = appearance;
        }
    }
}
