using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Combat.Combatants;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    /// <remarks>
    /// Торс не висит на кости, а стоит на отрезке <c>Hips</c>→<c>UpperChest</c> и тянется по нему:
    /// иначе на стыке с головой при наклоне открывалась бы щель. Считается в осях арматуры —
    /// в мировых масштаб корня вошёл бы дважды.
    /// </remarks>
    public sealed class CharacterAssembly
    {
        private readonly CombatantRenderParts _renderParts;
        private readonly CreatureRigView _view;
        private readonly List<GameObject> _objects;
        private readonly List<MeshRenderer> _renderers;
        private readonly HumanoidTorsoBinding _torso;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        public CharacterAssembly(
            CreatureRigView view,
            List<GameObject> objects,
            List<MeshRenderer> renderers,
            Transform torso,
            CombatantRenderParts renderParts = null
        )
        {
            _view = view;
            _renderParts = renderParts;
            _objects = objects;
            _renderers = renderers;
            _torso = new HumanoidTorsoBinding(view, torso);
        }

        public CreatureRigView View => _view;
        public IReadOnlyList<MeshRenderer> Renderers => _renderers;

        public void FitTorso()
        {
            _torso.Fit();
        }

        /// <summary>Добавляет к тонировке краткую вспышку, не создавая материалов.</summary>
        public void SetDamageFlash(Color color, float weight)
        {
            DamageFlashPainter.Paint(_renderers, _properties, color, weight);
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
        }
    }
}
