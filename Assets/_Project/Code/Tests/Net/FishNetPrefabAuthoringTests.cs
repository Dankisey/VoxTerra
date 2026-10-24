using _Project.Code.Editor.Content;
using _Project.Code.Editor.Net;
using NUnit.Framework;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class FishNetPrefabAuthoringTests
    {
        private readonly FishNetPrefabAuthoring _fishNetPrefabAuthoring;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();

        public FishNetPrefabAuthoringTests()
        {
            _fishNetPrefabAuthoring = _testComposition.Get<FishNetPrefabAuthoring>();
        }

        [Test]
        public void InstalledFishNet_HasEveryInternalMethodTheAuthoringCalls()
        {
            Assert.DoesNotThrow(() => _fishNetPrefabAuthoring.RequireSupportedFishNet());
        }
    }
}
