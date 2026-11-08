using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Combat.Combatants;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    public sealed class CharacterAssembly
    {
        private readonly CombatantRenderParts _renderParts;
        private readonly CreatureRigView _view;
        private readonly List<GameObject> _objects;
        private readonly List<MeshRenderer> _renderers;
        private readonly HumanoidTorsoBinding _torso;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly DamageFlashPainter _damageFlashPainter;
        private readonly HumanRestSizeReader _humanRestSizeReader;

        public CharacterAssembly(
            CreatureRigView view,
            List<GameObject> objects,
            List<MeshRenderer> renderers,
            Transform torso,
            DamageFlashPainter damageFlashPainterDependency,
            HumanRestSizeReader humanRestSizeReaderDependency,
            CombatantRenderParts renderParts = null
        )
        {
            _damageFlashPainter = damageFlashPainterDependency;
            _humanRestSizeReader = humanRestSizeReaderDependency;
            _view = view;
            _renderParts = renderParts;
            _objects = objects;
            _renderers = renderers;
            _torso = new HumanoidTorsoBinding(view, torso, humanRestSizeReaderDependency: _humanRestSizeReader);
        }

        public CreatureRigView View => _view;
        public IReadOnlyList<MeshRenderer> Renderers => _renderers;

        public void FitTorso()
        {
            _torso.Fit();
        }

        public void SetDamageFlash(Color color, float weight)
        {
            _damageFlashPainter.Paint(_renderers, _properties, color, weight);
        }

        public void Destroy()
        {
            foreach (MeshRenderer renderer in _renderers)
                _renderParts?.Remove(renderer);

            foreach (GameObject partObject in _objects)
            {
                if (partObject != null)
                    Object.Destroy(partObject);
            }

            _objects.Clear();
            _renderers.Clear();

            bool isViewAlive = _view != null;

            if (isViewAlive)
                _view.Hands.Clear();
        }
    }
}
