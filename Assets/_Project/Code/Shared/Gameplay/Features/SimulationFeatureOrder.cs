using System;
using System.Collections.Generic;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.Breath;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.MobSteering;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Navigation;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.SimulationTick;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.Gameplay.Features.Stats;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Gameplay.Features.Zone;

namespace _Project.Code.Shared.Gameplay.Features
{
    /// <summary>Состав и порядок фич серверного тика, кроме сетевой синхронизации.</summary>
    /// <remarks>
    /// Порядок — часть поведения: источники эффектов, затем статусы, затем статы, затем процессоры
    /// эффектов и последним здоровье. Список живёт в Shared, чтобы тесты собирали тот же тик, а не
    /// его копию. Синхронизация серверная: её добавляет сборка композиции последней.
    /// Фича разрешений стоит трижды, и все три места исполняет один её экземпляр.
    /// </remarks>
    public sealed class SimulationFeatureOrder
    {
        private static readonly Type[] _order =
        {
            typeof(SimulationTickFeature),
            typeof(CharacterCapabilitiesFeature),
            typeof(MobFeature),
            typeof(CharacterCapabilitiesFeature),
            typeof(MovementFeature),
            typeof(DodgeFeature),
            typeof(AbilityFeature),
            typeof(CombatActionFeature),
            typeof(ProjectileFeature),
            typeof(BodyThrowFeature),
            typeof(ZoneFeature),
            typeof(BreathFeature),
            typeof(StatusFeature),
            typeof(StatsFeature),
            typeof(CombatEffectsFeature),
            typeof(HealthFeature),
            typeof(ProjectileRestFeature),
            typeof(CharacterCapabilitiesFeature),
            typeof(MobPerceptionFeature),
            typeof(PackFeature),
            typeof(MobBehaviourFeature),
            typeof(MobSpawnFeature),
            typeof(NavigationFeature),
            typeof(MobSteeringFeature)
        };

        private readonly SystemsFactory _systems;

        public SimulationFeatureOrder(SystemsFactory systems)
        {
            _systems = systems;
        }

        public List<Feature> CreateAll()
        {
            return Create(featureType => true);
        }

        /// <summary>Только названные фичи, в боевом порядке.</summary>
        public List<Feature> CreateOnly(params Type[] featureTypes)
        {
            RequireKnown(featureTypes);

            return Create(featureType => Array.IndexOf(featureTypes, featureType) >= 0);
        }

        public List<Feature> CreateWithout(params Type[] featureTypes)
        {
            RequireKnown(featureTypes);

            return Create(featureType => Array.IndexOf(featureTypes, featureType) < 0);
        }

        private List<Feature> Create(Predicate<Type> isIncluded)
        {
            Dictionary<Type, Feature> createdFeatures = new Dictionary<Type, Feature>();
            List<Feature> features = new List<Feature>(_order.Length);

            foreach (Type featureType in _order)
            {
                if (isIncluded(featureType) == false)
                    continue;

                if (createdFeatures.TryGetValue(featureType, out Feature feature) == false)
                {
                    feature = (Feature)_systems.Get(featureType);
                    createdFeatures.Add(featureType, feature);
                }

                features.Add(feature);
            }

            return features;
        }

        /// <remarks>Опечатка в типе иначе молча собрала бы другой состав.</remarks>
        private static void RequireKnown(Type[] featureTypes)
        {
            foreach (Type featureType in featureTypes)
            {
                bool isKnown = Array.IndexOf(_order, featureType) >= 0;

                if (isKnown == false)
                    throw new ArgumentException($"{featureType.Name} не входит в тик симуляции.", nameof(featureTypes));
            }
        }
    }
}
