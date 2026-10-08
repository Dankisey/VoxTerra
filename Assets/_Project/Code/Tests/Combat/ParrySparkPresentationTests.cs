using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Client;
using FishNet.Object;
using FishNet.Transporting;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Отражённая стрела показывает искры, но не толкает и не замораживает стрелка.</summary>
    [TestFixture]
    public sealed class ParrySparkPresentationTests
    {
        private const uint SOURCE_ID = 12u;
        private const uint TARGET_ID = 7u;
        private const uint CONTACT_TICK = 812u;
        private const int OWNER_CONNECTION_ID = 37;
        private const float HALF_REACTION = 0.5f;
        private const float POSITION_TOLERANCE = 0.0001f;

        private readonly List<GameObject> _objects = new List<GameObject>();
        private readonly List<NetworkObject> _networkObjects = new List<NetworkObject>();

        private CombatCatalog _combat;
        private CombatVisualCatalog _visuals;
        private ActionPresentationCatalog _presentation;
        private Material _material;
        private CharacterView _source;
        private ParrySparkPresentationService _sparks;

        [SetUp]
        public void SetUp()
        {
            _combat = ScriptableObject.CreateInstance<CombatCatalog>();
            _visuals = ScriptableObject.CreateInstance<CombatVisualCatalog>();
            _presentation = ScriptableObject.CreateInstance<ActionPresentationCatalog>();
            Shader shader = Shader.Find("CubePG/Character Vertex Color");
            Assert.That(shader, Is.Not.Null);
            _material = new Material(shader);

            GameObject networkRoot = CreateObject("Parry test network");
            networkRoot.SetActive(false);
            NetworkManager network = networkRoot.AddComponent<NetworkManager>();
            ClientManager client = networkRoot.AddComponent<ClientManager>();
            SetProperty(network, nameof(NetworkManager.ClientManager), client);
            SetProperty(client, nameof(ClientManager.NetworkManager), network);
            // FishNet сравнивает соединения по ClientId: даже тот же экземпляр с -1 не считается локальным.
            NetworkConnection owner = new NetworkConnection { ClientId = OWNER_CONNECTION_ID };
            SetProperty(owner, nameof(NetworkConnection.NetworkManager), network);
            client.Connection = owner;
            Assert.That(owner.IsLocalClient, Is.True);

            Contexts contexts = new Contexts();
            _source = CreateCharacter(contexts, SOURCE_ID, Vector3.back, owner);
            CharacterView target = CreateCharacter(contexts, TARGET_ID, Vector3.zero, null);
            CharacterViewRegistry characters = new CharacterViewRegistry(null, null, null, null, null, _combat, _presentation, null);
            FieldInfo viewsField = typeof(CharacterViewRegistry).GetField("_views", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(viewsField, Is.Not.Null);
            Dictionary<int, CharacterView> views = (Dictionary<int, CharacterView>)viewsField.GetValue(characters);
            views.Add(0, _source);
            views.Add(1, target);
            Assert.That(_source.IsOwner, Is.True, "The regression must cover the shooter's own hit stop.");

            _sparks = new ParrySparkPresentationService(network, _visuals, characters, _presentation, _material);
            _sparks.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            // Сервис создан без игрового кадра: временную геометрию удаляем сразу, до его Dispose.
            DestroySparkObjects();
            _sparks?.Dispose();
            _sparks = null;

            foreach (NetworkObject networkObject in _networkObjects)
            {
                if (networkObject != null)
                    SetProperty(networkObject, nameof(NetworkObject.IsClientInitialized), false);
            }

            for (int index = _objects.Count - 1; index >= 0; index--)
                Object.DestroyImmediate(_objects[index]);

            _objects.Clear();
            _networkObjects.Clear();
            Object.DestroyImmediate(_material);
            Object.DestroyImmediate(_presentation);
            Object.DestroyImmediate(_visuals);
            Object.DestroyImmediate(_combat);
        }

        [Test]
        public void ReflectedProjectile_ShowsSparksWithoutSourcePushOrOwnerHitStop()
        {
            CombatParryMessage message = Message(false);

            Deliver(message);

            AssertSourceReaction(false);
            AssertSparkContact(message.Position);
        }

        [Test]
        public void DefaultMeleeParry_ShowsSparksWithSourcePushAndOwnerHitStop()
        {
            CombatParryMessage message = new CombatParryMessage(TARGET_ID, SOURCE_ID, Vector3.up, CONTACT_TICK);

            Deliver(message);

            AssertSourceReaction(true);
            AssertSparkContact(message.Position);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PredictionThenConfirmation_ShowsOneSparkBurst(bool reactsOnSource)
        {
            CombatParryMessage message = Message(reactsOnSource);

            _sparks.PredictParry(message);
            Deliver(message);

            AssertSourceReaction(reactsOnSource);
            AssertSparkContact(message.Position);
        }

        private GameObject CreateObject(string name)
        {
            GameObject gameObject = new GameObject(name);
            _objects.Add(gameObject);

            return gameObject;
        }

        private CharacterView CreateCharacter(Contexts contexts, uint networkId, Vector3 position, NetworkConnection owner)
        {
            GameObject root = CreateObject("Parry test character " + networkId);
            root.transform.position = position;
            NetworkObject networkObject = root.AddComponent<NetworkObject>();
            _networkObjects.Add(networkObject);
            CreatureRigView rig = root.AddComponent<CreatureRigView>();
            PlayerNetworkBridge bridge = root.AddComponent<PlayerNetworkBridge>();
            MethodInfo serialize = typeof(NetworkBehaviour).GetMethod("SerializeComponents", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(serialize, Is.Not.Null);
            serialize.Invoke(bridge, new object[] { networkObject, (byte)0 });
            GameEntity entity = contexts.game.CreateEntity();
            entity.AddNetworkId(networkId);
            bridge.LinkEntity(entity, contexts.game, null, null, _combat);

            // Поля собственности задаём после привязки, чтобы не запускать prediction или сетевые callbacks.
            if (owner != null)
            {
                SetProperty(networkObject, nameof(NetworkObject.Owner), owner);
                SetProperty(networkObject, nameof(NetworkObject.IsClientInitialized), true);
                Assert.That(networkObject.IsClientOnlyInitialized, Is.True);
            }

            return new CharacterView(rig, bridge, null, null, null, _combat, _presentation, null);
        }

        private CombatParryMessage Message(bool reactsOnSource)
        {
            return new CombatParryMessage(TARGET_ID, SOURCE_ID, Vector3.up, CONTACT_TICK, reactsOnSource);
        }

        private void Deliver(CombatParryMessage message)
        {
            MethodInfo handler = typeof(ParrySparkPresentationService).GetMethod("OnParryReceived", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(handler, Is.Not.Null);
            handler.Invoke(_sparks, new object[] { message, Channel.Reliable });
        }

        private void AssertSourceReaction(bool expected)
        {
            float now = Time.unscaledTime;
            float reactionPeak = now + _presentation.Feedback.ReactionSeconds * HALF_REACTION;
            bool hasPush = _source.TryGetDamageReaction(reactionPeak, out Vector3 direction, out float leanDegrees);

            Assert.That(hasPush, Is.EqualTo(expected));
            Assert.That(_source.IsHitStopped(now), Is.EqualTo(expected));

            if (expected)
            {
                Assert.That(direction, Is.EqualTo(Vector3.back));
                Assert.That(leanDegrees, Is.GreaterThan(0f));
            }
        }

        private void AssertSparkContact(Vector3 position)
        {
            int count = 0;

            foreach (MeshRenderer renderer in SparkRenderers())
            {
                count++;
                Assert.That(Vector3.Distance(renderer.transform.position, position), Is.LessThan(POSITION_TOLERANCE));
            }

            Assert.That(count, Is.EqualTo(_visuals.ParrySparks.Count));
        }

        private List<MeshRenderer> SparkRenderers()
        {
            List<MeshRenderer> sparks = new List<MeshRenderer>();

            if (_material == null)
                return sparks;

            MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (MeshRenderer renderer in renderers)
            {
                if (renderer.sharedMaterial == _material)
                    sparks.Add(renderer);
            }

            return sparks;
        }

        private void DestroySparkObjects()
        {
            if (_sparks == null)
                return;

            FieldInfo burstsField = typeof(ParrySparkPresentationService).GetField("_bursts", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo rootField = typeof(SparkBurst).GetField("_root", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo meshField = typeof(ParrySparkPresentationService).GetField("_mesh", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(burstsField, Is.Not.Null);
            Assert.That(rootField, Is.Not.Null);
            Assert.That(meshField, Is.Not.Null);
            List<SparkBurst> bursts = (List<SparkBurst>)burstsField.GetValue(_sparks);

            foreach (SparkBurst burst in bursts)
                Object.DestroyImmediate((GameObject)rootField.GetValue(burst));

            // Dispose должен снять подписку, но не вызывать игровой Destroy повторно в Edit Mode.
            bursts.Clear();
            Object.DestroyImmediate((Mesh)meshField.GetValue(_sparks));
            meshField.SetValue(_sparks, null);
        }

        private void SetProperty(object target, string name, object value)
        {
            PropertyInfo property = target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
            Assert.That(property, Is.Not.Null);
            property.SetValue(target, value);
        }
    }
}
