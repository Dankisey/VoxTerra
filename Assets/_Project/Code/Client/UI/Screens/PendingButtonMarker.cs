using UnityEngine.UIElements;

namespace _Project.Code.Client.UI.Screens
{
    // A pressed button shows its request in place and cannot be pressed twice.
    public sealed class PendingButtonMarker
    {
        public const string PENDING_CLASS = "game-button--pending";

        public void Mark(Button button, string pendingText)
        {
            button.text = pendingText;
            button.AddToClassList(PENDING_CLASS);
            button.SetEnabled(false);
        }
    }
}
