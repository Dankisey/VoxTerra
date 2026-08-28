using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Визуальный ответ на simulation cue. Этот каталог не входит в хэш боевой симуляции.</summary>
    [CreateAssetMenu(fileName = "CombatPresentationCatalog", menuName = "CubePG/Combat/Presentation Catalog")]
    public sealed class CombatPresentationCatalog : ScriptableObject
    {
        [SerializeField] private List<CombatPresentationCue> _cues = new List<CombatPresentationCue>();

        public bool TryGetCue(ushort id, out CombatPresentationCue cue)
        {
            for (int i = 0; i < _cues.Count; i++)
            {
                if (_cues[i].Id != id)
                    continue;

                cue = _cues[i];

                return true;
            }

            cue = null;

            return false;
        }
    }

    /// <summary>Клип, модель и эффект существуют только на клиенте и не могут менять правила боя.</summary>
    [System.Serializable]
    public sealed class CombatPresentationCue
    {
        [SerializeField] private ushort _id;
        [SerializeField] private AnimationClip _clip;
        [SerializeField] private GameObject _effectPrefab;
        [SerializeField] private AudioClip _sound;

        public ushort Id => _id;
        public AnimationClip Clip => _clip;
        public GameObject EffectPrefab => _effectPrefab;
        public AudioClip Sound => _sound;
    }
}
