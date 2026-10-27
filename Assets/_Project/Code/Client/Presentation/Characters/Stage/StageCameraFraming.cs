using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Stage
{
    public sealed class StageCameraFraming
    {
        private readonly CharacterStageSettings _settings;

        public StageCameraFraming(CharacterStageSettings settings)
        {
            _settings = settings;
        }

        public Vector3 FocusAt(float distance)
        {
            float zoom = Mathf.InverseLerp(_settings.StartDistance, _settings.MinDistance, distance);
            float faceWeight = Mathf.SmoothStep(0f, 1f, zoom);
            float height = Mathf.Lerp(_settings.FocusHeight, _settings.FaceFocusHeight, faceWeight);
            float sideShift = _settings.SideShift * distance / _settings.StartDistance;

            return new Vector3(-sideShift, height, 0f);
        }
    }
}
