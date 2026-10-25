using System;
using R3;
using UnityEngine.UIElements;

namespace _Project.Code.Client.UI.Screens
{
    // Each view owns one binder; disposing it ends every subscription of that view.
    public sealed class ElementBinder : IDisposable
    {
        private readonly PendingButtonMarker _pending;
        private readonly CompositeDisposable _subscriptions = new();

        public ElementBinder(PendingButtonMarker pending)
        {
            _pending = pending;
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
        }

        public void BindText(TextElement element, Observable<string> text)
        {
            text.Subscribe(value => element.text = value).AddTo(_subscriptions);
        }

        public void BindField(TextField field, ReactiveProperty<string> value)
        {
            value.Subscribe(field.SetValueWithoutNotify).AddTo(_subscriptions);
            field.RegisterValueChangedCallback(change => value.Value = change.newValue);
        }

        public void BindEnabled(VisualElement element, Observable<bool> isEnabled)
        {
            isEnabled.Subscribe(element.SetEnabled).AddTo(_subscriptions);
        }

        public void BindShown(VisualElement element, Observable<bool> isShown)
        {
            isShown.Subscribe(shown => element.EnableInClassList(MenuScreen.HIDDEN_CLASS, shown == false)).AddTo(_subscriptions);
        }

        public void BindClass(VisualElement element, string className, Observable<bool> hasClass)
        {
            hasClass.Subscribe(has => element.EnableInClassList(className, has)).AddTo(_subscriptions);
        }

        public void BindPending(Button button, Observable<bool> isPending, string pendingText)
        {
            string text = button.text;
            isPending.Subscribe(pending => ShowPending(button, pending, pendingText, text)).AddTo(_subscriptions);
        }

        public void Subscribe<T>(Observable<T> source, Action<T> onNext)
        {
            source.Subscribe(onNext).AddTo(_subscriptions);
        }

        private void ShowPending(Button button, bool isPending, string pendingText, string text)
        {
            if (isPending)
                _pending.Mark(button, pendingText);
            else
                _pending.UnmarkIfPending(button, text);
        }
    }
}
