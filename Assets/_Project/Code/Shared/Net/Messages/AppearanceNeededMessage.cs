using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    // The server has no appearance for this profile, so the client opens the character editor.
    public readonly struct AppearanceNeededMessage : IBroadcast
    {
    }
}
