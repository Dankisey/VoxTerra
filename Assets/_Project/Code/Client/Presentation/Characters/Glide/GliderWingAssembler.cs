using _Project.Code.Client.Presentation.Combat.Combatants;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Glide
{
    /// <summary>Собирает экземпляр заменяемой модели из настроек; меш и материалы принадлежат ассетам.</summary>
    public sealed class GliderWingAssembler
    {
        private readonly CharacterAnimationSettings _settings;
        private bool _hasReportedMissingModel;

        public GliderWingAssembler(CharacterAnimationSettings settings)
        {
            _settings = settings;
        }

        public GliderWing Assemble(Transform parent, CombatantRenderParts renderParts = null)
        {
            GliderModel model = _settings.Body.GlidePose.Model;

            if (model == null || model.HasGrips == false)
            {
                if (_hasReportedMissingModel == false)
                {
                    Debug.LogError("The glider needs a model prefab with both hand grips.");
                    _hasReportedMissingModel = true;
                }

                return null;
            }

            GliderModel instance = Object.Instantiate(model, parent, false);
            instance.name = "Glider Wing";
            instance.gameObject.SetActive(false);

            return new GliderWing(instance.gameObject, renderParts);
        }
    }
}
