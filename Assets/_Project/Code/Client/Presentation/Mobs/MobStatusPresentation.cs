using System.Collections.Generic;
using _Project.Code.Shared.Combat.Effects;
using UnityEngine;
using _Project.Code.Client.Presentation.Combat;

namespace _Project.Code.Client.Presentation.Mobs
{
    public sealed class MobStatusPresentation
    {
        private readonly int _statusColorId = Shader.PropertyToID(ShaderPropertyNames.STATUS_COLOR);
        private readonly int _statusBlendId = Shader.PropertyToID(ShaderPropertyNames.STATUS_BLEND);

        private readonly IReadOnlyList<MeshRenderer> _renderers;
        private readonly MobVisualCatalog _catalog;
        private readonly ushort _speciesId;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly RisingStatusSparks _sparks;

        private bool _hasPainted;
        private readonly SeededFraction _seededFraction;

        public MobStatusPresentation(IReadOnlyList<MeshRenderer> renderers, MobVisualCatalog catalog, ushort speciesId,
            SeededFraction seededFractionDependency
        )
        {
            _seededFraction = seededFractionDependency;
            _sparks = new RisingStatusSparks(seededFractionDependency: _seededFraction);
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
