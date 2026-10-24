using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    public sealed class CharacterAppearanceBinding
    {
        private readonly CombatantRenderParts _renderParts;
        private readonly CreatureRigView _rig;
        private readonly CharacterAssembler _assembler;

        private CharacterAssembly _assembly;
        private AppearanceSet _appliedAppearance;
        private float _appliedHeight;
        private readonly CharacterRigConstants _characterRigConstants;

        public CharacterAppearanceBinding(CreatureRigView rig, CharacterAssembler assembler,
            CharacterRigConstants characterRigConstantsDependency,
            CombatantRenderParts renderParts = null)
        {
            _characterRigConstants = characterRigConstantsDependency;
            _rig = rig;
            _renderParts = renderParts ?? new CombatantRenderParts();
            _assembler = assembler;
        }

        public IReadOnlyList<MeshRenderer> Renderers => _assembly?.Renderers;

        public bool HasAssembly => _assembly != null;

        public void Refresh(in MovementBody body, in AppearanceSet appearance)
        {
            ApplyHeight(body.Height);
            ApplyAppearance(appearance);
        }

        public void FitTorso()
        {
            _assembly?.FitTorso();
        }

        public void SetDamageFlash(Color color, float weight)
        {
            _assembly?.SetDamageFlash(color, weight);
        }

        public void Destroy()
        {
            _assembly?.Destroy();
            _assembly = null;
            _appliedAppearance = default(AppearanceSet);
        }

        private void ApplyHeight(float height)
        {
            bool isUnchanged = height <= 0f || Mathf.Approximately(height, _appliedHeight);

            if (isUnchanged)
                return;

            _appliedHeight = height;
            _rig.transform.localScale = Vector3.one * _characterRigConstants.ScaleFor(height);
        }

        private void ApplyAppearance(in AppearanceSet appearance)
        {
            if (appearance.HasAllMainParts() == false)
                return;

            bool isAlreadyBuilt = _assembly != null && appearance.SameAs(_appliedAppearance);

            if (isAlreadyBuilt)
                return;

            Destroy();
            _assembly = _assembler.Assemble(_rig, appearance, _renderParts);
            _appliedAppearance = appearance;
        }
    }
}
