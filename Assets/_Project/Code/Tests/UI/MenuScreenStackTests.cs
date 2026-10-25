using _Project.Code.Client.UI.Screens;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace _Project.Code.Tests.UI
{
    [TestFixture]
    public sealed class MenuScreenStackTests
    {
        [Test]
        public void OpenedScreen_HidesTheOneBelow()
        {
            MenuScreenStack stack = new();
            MenuScreen first = new(new VisualElement(), null);
            MenuScreen second = new(new VisualElement(), null);

            stack.Open(first);
            stack.Open(second);

            Assert.That(first.IsShown, Is.False);
            Assert.That(second.IsShown, Is.True);
        }

        [Test]
        public void ClosingTheTop_ShowsTheScreenBelowAgain()
        {
            MenuScreenStack stack = new();
            MenuScreen first = new(new VisualElement(), null);
            MenuScreen second = new(new VisualElement(), null);
            stack.Open(first);
            stack.Open(second);

            stack.Close(second);

            Assert.That(first.IsShown, Is.True);
            Assert.That(second.IsShown, Is.False);
        }

        [Test]
        public void Back_RunsTheTopScreenBackAction()
        {
            MenuScreenStack stack = new();
            MenuScreen bottom = new(new VisualElement(), null);
            MenuScreen top = null;
            top = new MenuScreen(new VisualElement(), null).WithBack(() => stack.Close(top));
            stack.Open(bottom);
            stack.Open(top);

            stack.Back();

            Assert.That(top.IsShown, Is.False);
            Assert.That(bottom.IsShown, Is.True);
        }

        [Test]
        public void ScreenWithoutBackAction_StaysOpenOnBack()
        {
            MenuScreenStack stack = new();
            MenuScreen main = new(new VisualElement(), null);
            stack.Open(main);

            stack.Back();

            Assert.That(main.IsShown, Is.True);
            Assert.That(stack.IsEmpty, Is.False);
        }

        [Test]
        public void BackWithoutScreens_AsksForAMenu()
        {
            MenuScreenStack stack = new();
            int requests = 0;
            stack.BackPressedWithoutScreen += () => requests++;

            stack.Back();

            Assert.That(requests, Is.EqualTo(1));
        }

        [Test]
        public void ClosingTheLastScreen_EmptiesTheStack()
        {
            MenuScreenStack stack = new();
            MenuScreen menu = new(new VisualElement(), null);
            stack.Open(menu);

            stack.Close(menu);

            Assert.That(stack.IsEmpty, Is.True);
        }
    }
}
