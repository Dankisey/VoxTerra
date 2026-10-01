using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Одно существо на экране: тело на арматуре M6, выпад атаки, вспышка, полоска здоровья и падение.</summary>
    /// <remarks>
    /// Тело собирается тем же <see cref="CreatureAssembler"/>, что у отладочного водителя, и ложится
    /// под сетевой корень: его возит <c>NetworkTransform</c>, а ноги ставит тот же шагатель.
    /// Вид приезжает полем моста и в момент спавна может ещё не прийти, поэтому тело собирается
    /// в первом кадре, где он известен. Всё, что здесь рисуется, — из полей моста.
    /// </remarks>
    public sealed class MobView : ICombatantView
    {
        private const float NO_FLASH = 0f;
        private const float NOT_ROLLED = 0f;
        private const ushort NO_SPECIES = 0;
        private const uint NEVER_DAMAGED = 0u;

        private readonly MobNetworkBridge _bridge;
        private readonly MobVisualCatalog _catalog;
        private readonly CreatureAssembler _assembler;
        private readonly IWorld _world;
        private readonly MobHealthBar _healthBar;
        private readonly CharacterHitReaction _hitReaction = new CharacterHitReaction();
        private readonly MobAttackLunge _lunge = new MobAttackLunge();
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly List<string> _errors = new List<string>();

        private CreatureBody _body;
        private bool _hasFailedToAssemble;
        private bool _hasAppliedFlash;
        private float _deathRoll;

        public MobView(
            MobNetworkBridge bridge,
            MobVisualCatalog catalog,
            CreatureAssembler assembler,
            IWorld world,
            Mesh barCube,
            Material barMaterial
        )
        {
            _bridge = bridge;
            _catalog = catalog;
            _assembler = assembler;
            _world = world;
            _healthBar = new MobHealthBar(barCube, barMaterial, catalog.HealthBar);
        }

        public bool IsAlive => _bridge != null;
        public uint NetworkId => IsAlive ? _bridge.NetworkId : 0u;

        /// <remarks>Существом не владеет никто: им правит сервер.</remarks>
        public bool IsOwner => false;

        public bool IsDead => IsAlive && _bridge.IsDead;
        public float3 FeetPosition => IsAlive ? (float3)_bridge.transform.position : float3.zero;

        /// <remarks>Выпад атаки — косметика тела: целится перекрестие в сетевой корень, туда же бьёт сервер.</remarks>
        public float3 VisibleFeetPosition => FeetPosition;

        public MovementBody Shape => IsAlive ? _bridge.Body : default(MovementBody);

        public bool IsInvulnerable(uint tick)
        {
            return IsAlive && _bridge.IsInvulnerable(tick);
        }

        /// <remarks>Окна парирования у существа нет: этот приём только у игрока.</remarks>
        public bool IsStrikeParriedAt(uint strikeTick)
        {
            return false;
        }

        public bool TryGetParty(out CombatParty party)
        {
            party = IsAlive ? _bridge.Party : default(CombatParty);

            return IsAlive && _bridge.IsSpawned;
        }

        public void ApplyDamageReaction(Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            _hitReaction.StartWithFlash(direction, now, settings);
        }

        public void Update(uint tick, float deltaTime, Transform camera)
        {
            if (IsAlive == false)
                return;

            TryAssemble();

            if (_body == null)
                return;

            if (_bridge.IsDead)
                FallOnSide(deltaTime);
            else
                Animate(deltaTime);

            ApplyFlash(Time.unscaledTime);
            UpdateHealthBar(tick, camera);
        }

        public void Destroy()
        {
            _body?.Destroy();
            _body = null;
            _healthBar.Destroy();
        }

        private void TryAssemble()
        {
            ushort speciesId = _bridge.SpeciesId;
            bool canAssemble = _body == null && _hasFailedToAssemble == false && speciesId != NO_SPECIES;

            if (canAssemble == false)
                return;

            if (_catalog.TryGetBody(speciesId, out CreatureSpecies species) == false || IsAssemblable(species) == false)
            {
                _hasFailedToAssemble = true;
                Debug.LogError("Существу вида " + speciesId + " нечего надеть: нет тела в каталоге отображения мобов или оно не собирается.");

                return;
            }

            Transform root = _bridge.transform;
            _body = _assembler.Assemble(species, root.position, root.rotation);
            _body.Root.transform.SetParent(root, false);
            _body.Root.transform.localPosition = Vector3.zero;
            _body.Root.transform.localRotation = Quaternion.identity;
        }

        private bool IsAssemblable(CreatureSpecies species)
        {
            _errors.Clear();

            return CreatureSpeciesValidator.TryValidate(species, _errors);
        }

        /// <remarks>
        /// Выпад — сдвиг тела под корнем вдоль курса: шагатель берёт скорость по смещению корня
        /// тела и переставит лапы, как при настоящем рывке. Ходячее существо всегда на земле:
        /// прыжков у него пока нет.
        /// </remarks>
        private void Animate(float deltaTime)
        {
            float lunge = _lunge.Advance(_bridge.ActionPhase, deltaTime, _catalog.Lunge);
            _body.Root.transform.localPosition = Vector3.forward * lunge;

            bool isGrounded = _body.HasWings == false;
            CreaturePoser.Pose(_body, isGrounded, deltaTime, _world);
        }

        /// <remarks>Поза на смерти застывает, а тело валится на бок: так смерть видна, пока оно не исчезло.</remarks>
        private void FallOnSide(float deltaTime)
        {
            MobDeathSettings death = _catalog.Death;
            float rollPerSecond = death.RollDegrees / death.RollSeconds;
            _deathRoll = Mathf.Min(death.RollDegrees, _deathRoll + rollPerSecond * deltaTime);

            bool isRolling = _deathRoll > NOT_ROLLED;

            if (isRolling)
                _body.Root.transform.localRotation = Quaternion.AngleAxis(_deathRoll, Vector3.forward);
        }

        private void ApplyFlash(float now)
        {
            if (_hitReaction.TryGetFlash(now, out float weight))
            {
                DamageFlashPainter.Paint(_body.Renderers, _properties, _hitReaction.FlashColor, weight);
                _hasAppliedFlash = weight > NO_FLASH;

                return;
            }

            if (_hasAppliedFlash == false)
                return;

            DamageFlashPainter.Paint(_body.Renderers, _properties, _hitReaction.FlashColor, NO_FLASH);
            _hasAppliedFlash = false;
        }

        /// <remarks>
        /// Полоска — у недавно ударенного (решение плана 11): в зачистке видно, кого добивать, а экран
        /// не заставлен полосками всего лагеря. Тик удара в общей оси сети, как и тик зрителя.
        /// </remarks>
        private void UpdateHealthBar(uint tick, Transform camera)
        {
            uint lastDamagedTick = _bridge.LastDamagedTick;
            bool wasEverHit = lastDamagedTick != NEVER_DAMAGED;
            bool isRecentlyHit = wasEverHit && tick < lastDamagedTick + (uint)_catalog.HealthBar.ShownTicks;
            bool hasHealth = _bridge.MaxHealth > 0f;

            if (_bridge.IsDead || isRecentlyHit == false || hasHealth == false)
            {
                _healthBar.Hide();

                return;
            }

            Vector3 topOfBody = (Vector3)FeetPosition + Vector3.up * Shape.Height;
            float healthShare = _bridge.Health / _bridge.MaxHealth;

            _healthBar.Show(topOfBody, healthShare, camera);
        }
    }
}
