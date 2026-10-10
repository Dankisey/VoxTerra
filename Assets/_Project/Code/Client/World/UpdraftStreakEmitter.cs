using System;
using _Project.Code.Client.Presentation;
using _Project.Code.Shared.Randomness;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.World
{
    /// <summary>Показывает восходящие потоки: внутри столба вверх летят светлые штрихи.</summary>
    /// <remarks>
    /// Блок потока невидим, и мешер его не рисует. Обходить все блоки вокруг дорого, поэтому каждый кадр
    /// проверяется горсть случайных блоков у камеры, и в каждом попавшем в поток рождается штрих: чем больше
    /// столб, тем гуще в нём штрихов. Случайность — свой счётчик через общий хэш: это только вид, но генераторы
    /// Unity в проекте запрещены.
    /// </remarks>
    public sealed class UpdraftStreakEmitter : ILateTickable, IDisposable
    {
        private const int MAX_STREAKS = 2000;
        private const float STRETCH_BY_SPEED = 0.08f;
        private const float HASH_TO_SHARE = 1f / uint.MaxValue;

        private readonly FollowCamera _camera;
        private readonly IWorld _world;
        private readonly UpdraftVisualSettings _settings;
        private readonly Material _material;

        private ParticleSystem _particles;
        private uint _roll;
        private float _pendingSamples;

        public UpdraftStreakEmitter(FollowCamera camera, IWorld world, WorldSettings settings, Material material)
        {
            _camera = camera;
            _world = world;
            _settings = settings.Updraft;
            _material = material;
        }

        public void LateTick()
        {
            bool hasCamera = _camera != null && _camera.HasTarget;

            if (hasCamera == false || _settings.SamplesPerSecond <= 0)
                return;

            _particles ??= CreateParticles();
            _pendingSamples += _settings.SamplesPerSecond * Time.deltaTime;
            int samples = (int)_pendingSamples;
            _pendingSamples -= samples;

            int3 center = (int3)math.floor((float3)_camera.transform.position);

            for (int index = 0; index < samples; index++)
                EmitIfRandomBlockIsUpdraft(center);
        }

        public void Dispose()
        {
            if (_particles != null)
                Object.Destroy(_particles.gameObject);

            _particles = null;
        }

        private void EmitIfRandomBlockIsUpdraft(int3 center)
        {
            int3 offset = new int3(
                RollBetween(-_settings.HorizontalRadius, _settings.HorizontalRadius),
                RollBetween(-_settings.VerticalRadius, _settings.VerticalRadius),
                RollBetween(-_settings.HorizontalRadius, _settings.HorizontalRadius)
            );
            int3 block = center + offset;

            if (_world.GetBlock(block) != BlockType.Updraft)
                return;

            Vector3 insideBlock = new Vector3(NextShare(), NextShare(), NextShare());
            ParticleSystem.EmitParams streak = new ParticleSystem.EmitParams
            {
                position = (Vector3)(float3)block + insideBlock,
                velocity = Vector3.up * _settings.RiseSpeed,
                startLifetime = _settings.LifetimeSeconds,
                startSize = _settings.Size,
                startColor = _settings.Color
            };

            _particles.Emit(streak, 1);
        }

        private ParticleSystem CreateParticles()
        {
            GameObject particlesObject = new GameObject("Updraft Streaks");
            ParticleSystem particles = particlesObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = MAX_STREAKS;
            main.gravityModifier = 0f;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;

            ParticleSystemRenderer renderer = particlesObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = STRETCH_BY_SPEED;
            renderer.sharedMaterial = _material;

            particles.Play();

            return particles;
        }

        private int RollBetween(int lowest, int highest)
        {
            int span = highest - lowest + 1;

            return lowest + (int)(NextHash() % (uint)span);
        }

        private float NextShare()
        {
            return NextHash() * HASH_TO_SHARE;
        }

        private uint NextHash()
        {
            _roll++;

            return IntegerHash.Mix(_roll);
        }
    }
}
