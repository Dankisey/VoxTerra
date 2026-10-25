using UnityEngine.UIElements;

namespace _Project.Code.Client.UI.Screens
{
    // A pressed button shows its request in place and cannot be pressed twice until the request ends.
    public sealed class PendingButtonMarker
    {
        public const string PENDING_CLASS = "game-button--pending";

        public void Mark(Button button, string pendingText)
        {
            button.text = pendingText;
            button.AddToClassList(PENDING_CLASS);
            button.SetEnabled(false);
        }

        public void UnmarkIfPending(Button button, string text)
        {
            if (button.ClassListContains(PENDING_CLASS) == false)
                return;

            button.text = text;
            button.RemoveFromClassList(PENDING_CLASS);
            button.SetEnabled(true);
        }
    }
}
