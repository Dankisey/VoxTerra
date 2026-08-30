using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Визуальный ответ на simulation cue. Этот каталог не входит в хэш боевой симуляции.</summary>
    /// <remarks>
    /// Связь с симуляцией — один номер cue. Боевой каталог знает, что у первого удара катаны
    /// cue номер 1; что именно показать на этот номер, знает только клиент, и поменять клип
    /// можно не трогая ни одного числа боя.
    /// </remarks>
    [CreateAssetMenu(fileName = "CombatPresentationCatalog", menuName = "CubePG/Combat/Presentation Catalog")]
    public sealed class CombatPresentationCatalog : ScriptableObject
    {
        [SerializeField] private List<CombatPresentationCue> _cues = new List<CombatPresentationCue>();

        public IReadOnlyList<CombatPresentationCue> Cues => _cues;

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

        /// <summary>Подменяет весь список. Только для авторинга и тестов.</summary>
        public void ApplyCuesForAuthoring(IEnumerable<CombatPresentationCue> cues)
        {
            _cues = cues == null ? new List<CombatPresentationCue>() : new List<CombatPresentationCue>(cues);
        }
    }

    /// <summary>Клип, модель и эффект существуют только на клиенте и не могут менять правила боя.</summary>
    /// <remarks>
    /// <b>Клип задаётся именем состояния в контроллере, а не ссылкой на <c>AnimationClip</c>.</b>
    /// Позицию внутри клипа ведём мы сами, а сэмплирует её аниматор — и просят его о позе
    /// через <c>Animator.Play(имя состояния)</c>. Ссылка на сам клип рядом остаётся, но
    /// служит не игре, а проверке: по ней тест сверяет длину клипа с длиной действия
    /// в тиках, а человек в инспекторе видит, о каком клипе речь.
    /// </remarks>
    [System.Serializable]
    public sealed class CombatPresentationCue
    {
        [SerializeField] private ushort _id;
        [SerializeField] private string _animatorStateName;
        [SerializeField] private AnimationClip _clip;

        /// <remarks>
        /// Движение удара, заданное числами по фазам. Если оно заполнено, клип не нужен вовсе:
        /// кисть и клинок ведёт код. Клип остаётся для того, что удобнее нарисовать целиком —
        /// жестов, эмоций, смерти.
        /// </remarks>
        [SerializeField] private StrikeMotionData _motion = new StrikeMotionData();

        /// <remarks>
        /// Движение лука по своим фазам. Отдельным полем, а не тем же <see cref="_motion"/>:
        /// у лука фазы другие (натяжение, удержание, выпуск, отход) и кистей две, а поля
        /// с чужими именами — прямой путь к каталогу, в котором «замах» держит натяжение.
        /// </remarks>
        [SerializeField] private BowMotionData _bowMotion = new BowMotionData();
        [SerializeField] private GameObject _effectPrefab;
        [SerializeField] private AudioClip _sound;

        [SerializeField] private bool _drawsFromSheath;
        [SerializeField] private bool _isTwoHandedGrip;
        [SerializeField] private bool _sheathesOnFinish;

        public CombatPresentationCue()
        {
        }

        public CombatPresentationCue(ushort id, string animatorStateName, AnimationClip clip = null)
        {
            _id = id;
            _animatorStateName = animatorStateName;
            _clip = clip;
        }

        public CombatPresentationCue(ushort id, StrikeMotionData motion)
        {
            _id = id;
            _motion = motion;
        }

        public CombatPresentationCue(ushort id, BowMotionData bowMotion)
        {
            _id = id;
            _bowMotion = bowMotion;
        }

        public ushort Id => _id;

        /// <summary>Имя состояния в контроллере персонажа. Пустое означает «клипа на этот cue нет».</summary>
        public string AnimatorStateName => _animatorStateName;

        public AnimationClip Clip => _clip;
        public GameObject EffectPrefab => _effectPrefab;
        public AudioClip Sound => _sound;

        /// <summary>Есть ли у cue клип, который вообще можно проиграть.</summary>
        public bool HasClip => string.IsNullOrEmpty(_animatorStateName) == false;

        /// <summary>Движение удара, посчитанное кодом. Приоритетнее клипа.</summary>
        public StrikeMotionData Motion => _motion;

        /// <summary>Задано ли у cue процедурное движение удара.</summary>
        public bool HasMotion => _motion != null && _motion.IsFilled;

        /// <summary>Движение лука, посчитанное кодом.</summary>
        public BowMotionData Bow => _bowMotion;

        /// <summary>Задано ли у cue процедурное движение лука.</summary>
        public bool HasBowMotion => _bowMotion != null && _bowMotion.IsFilled;

        /// <summary>
        /// Вынимает ли этот удар оружие из ножен.
        /// </summary>
        /// <remarks>
        /// Пока идёт замах такого удара, клинок ещё лежит в ножнах, а кисть держит рукоять;
        /// наружу он выходит в активной фазе. Свойство удара, а не оружия: у катаны из ножен
        /// бьёт только первый удар связки, остальные начинаются уже с обнажённым клинком.
        /// </remarks>
        public bool DrawsFromSheath => _drawsFromSheath;

        /// <summary>
        /// Кладётся ли на этом ударе вторая кисть на рукоять.
        /// </summary>
        /// <remarks>
        /// У катаны первые два удара одноручные — левая кисть в это время остаётся на ножнах, —
        /// и двуручным становится только третий. Раньше вторая кисть приезжала на рукоять
        /// всегда: оружие считалось двуручным целиком, без разбора по ударам.
        /// </remarks>
        public bool IsTwoHandedGrip => _isTwoHandedGrip;

        /// <summary>
        /// Убирает ли этот удар клинок в ножны на своей фиксации.
        /// </summary>
        /// <remarks>
        /// Свойство последнего удара связки: его отход и есть ното — кисть уводит клинок
        /// к бедру, а фиксация держит уже боевую стойку с убранным клинком. Поэтому конец
        /// связки совпадает с её началом, и перезапуск не выглядит рваным.
        ///
        /// Момент переезда модели в ножны отдельным числом не задаётся: он совпадает
        /// с началом фиксации, а довести кисть до ножен обязан отход. Второе число тут
        /// разошлось бы с первым.
        /// </remarks>
        public bool SheathesOnFinish => _sheathesOnFinish;
    }
}
