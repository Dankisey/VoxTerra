using System.Reflection;
using FishNet.Object;
using NUnit.Framework;

namespace _Project.Code.Tests.Infrastructure
{
    public sealed class NetworkBehaviourLinker
    {
        private const string SERIALIZE_COMPONENTS_METHOD = "SerializeComponents";
        private const byte FIRST_COMPONENT_INDEX = 0;

        public void Link(NetworkBehaviour behaviour, NetworkObject networkObject)
        {
            MethodInfo serialize = typeof(NetworkBehaviour).GetMethod(SERIALIZE_COMPONENTS_METHOD, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(serialize, Is.Not.Null);
            serialize.Invoke(behaviour, new object[] { networkObject, FIRST_COMPONENT_INDEX });
        }
    }
}
