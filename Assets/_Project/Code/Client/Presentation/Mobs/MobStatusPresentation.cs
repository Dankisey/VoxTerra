using System.Collections.Generic;
using _Project.Code.Shared.Combat.Effects;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Показывает реплицированные статусы и боевую фазу, сохраняя вспышку урона и исходную тонировку.</summary>
    public sealed class MobStatusPresentation
    {
        private static readonly int _statusColorId = Shader.PropertyToID("_StatusColor");
        private static readonly int _statusBlendId = Shader.PropertyToID("_StatusBlend");

        private readonly IReadOnlyList<MeshRenderer> _renderers;
        private readonly MobVisualCatalog _catalog;
        private readonly ushort _speciesId;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly RisingStatusSparks _sparks = new RisingStatusSparks();

        private bool _hasPainted;

        public MobStatusPresentation(IReadOnlyList<MeshRenderer> renderers, MobVisualCatalog catalog, ushort speciesId)
        {
            _renderers = renderers;
            _catalog = catalog;
            _speciesId = speciesId;
        }

        public void Update(GameEntity mob, uint tick, float deltaTime, Vector3 feet, float height, float radius)
        {
            bool isLiving = mob != null && mob.isEnabled && mob.isDead == false;

            if (isLiving == false)
            {
                Hide();

                return;
            }

            float blend = 0f;
            Color color = Color.white;
            MobPhaseLook phase = _catalog.PhaseLookOf(_speciesId);
            bool hasPhase = phase != null && mob.hasMobCombatPhase && mob.mobCombatPhase.Value >= phase.FirstPhase;

            if (hasPhase)
            {
                blend = phase.BodyBlend;
                color = phase.Color;
            }

            MobStatusLook status = FindStatus(mob, tick);

            if (status != null)
            {
                if (status.BodyBlend >= blend)
                {
                    blend = status.BodyBlend;
                    color = status.Color;
                }

                Material material = _renderers.Count > 0 && _renderers[0] != null ? _renderers[0].sharedMaterial : null;
                uint seed = mob.hasNetworkId ? mob.networkId.Value : 0u;
                _sparks.Show(status, material, seed, feet, height, radius, deltaTime);
            }
            else
            {
                _sparks.Hide();
            }

            Paint(color, blend);
        }

        public void Hide()
        {
            Paint(Color.white, 0f);
            _sparks.Hide();
        }

        public void Destroy()
        {
            Hide();
            _sparks.Destroy();
        }

        private MobStatusLook FindStatus(GameEntity mob, uint tick)
        {
            if (mob.hasCombatStatuses == false)
                return null;

            CombatStatusBuffer statuses = mob.combatStatuses.Value;

            for (int index = 0; index < statuses.Count; index++)
            {
                CombatStatusEntry entry = statuses.EntryAt(index);
                bool isActive = tick >= entry.AppliedAtTick && (entry.ExpiresAtTick == uint.MaxValue || tick < entry.ExpiresAtTick);

                if (isActive && _catalog.TryGetStatus(entry.StatusId, out MobStatusLook look))
                    return look;
            }

            return null;
        }

        private void Paint(Color color, float blend)
        {
            if (blend <= 0f && _hasPainted == false)
                return;

            foreach (MeshRenderer renderer in _renderers)
            {
                if (renderer == null)
                    continue;

                renderer.GetPropertyBlock(_properties);
                _properties.SetColor(_statusColorId, color);
                _properties.SetFloat(_statusBlendId, blend);
                renderer.SetPropertyBlock(_properties);
            }

            _hasPainted = blend > 0f;
        }
    }
}
