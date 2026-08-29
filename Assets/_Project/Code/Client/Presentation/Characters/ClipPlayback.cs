using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Позиция внутри клипа, посчитанная от номера тика. Одна на персонажа.
    /// </summary>
    /// <remarks>
    /// <b>Почему позицию ведём мы, а не аниматор.</b> Аниматор крутит время сам, по кадрам,
    /// и у сервера с клиентом она разъедется, а при откате предсказания не восстановится
    /// вовсе. В вехе M5 фаза удара — это номер тика: на таком-то тике открывается окно
    /// попадания, на таком-то можно разорвать перекатом. Значит и поза обязана считаться
    /// от тика, а аниматор остаётся сэмплером: скорость ноль, позиция задаётся снаружи.
    ///
    /// Отсюда требование к этому классу: <see cref="NormalizedTime"/> обязано быть
    /// <b>чистой функцией</b> от номера тика и доли внутри тика. Ни одного слагаемого,
    /// накопленного по кадрам, — иначе поза перестанет повторяться, и переигрывание
    /// в M5 будет показывать не то, что показал сервер.
    ///
    /// Класс знает только числа: ни костей, ни аниматора, ни Unity-объектов. Поэтому
    /// проверяется тестами без сцены.
    /// </remarks>
    public sealed class ClipPlayback
    {
        private uint _startTick;
        private int _durationTicks;
        private int _blendInTicks;
        private int _blendOutTicks;
        private bool _isPlaying;
        private bool _hasStopped;

        /// <summary>Играет ли клип прямо сейчас. Пока играет, верхом тела владеет он.</summary>
        public bool IsPlaying => _isPlaying;

        /// <summary>
        /// Имя состояния в контроллере, которое сэмплируется этой позицией.
        /// </summary>
        /// <remarks>
        /// Хранится здесь, а не в настройках персонажа: клипов у персонажа много, играет
        /// в каждый момент один, и выбирает его тот же, кто задаёт стартовый тик. Разведи
        /// эти два решения по разным местам — и однажды позиция будет считаться от одного
        /// клипа, а сэмплироваться другой.
        /// </remarks>
        public string StateName { get; private set; }

        /// <summary>Позиция внутри клипа от нуля до единицы.</summary>
        public float NormalizedTime { get; private set; }

        /// <summary>
        /// Насколько поза клипа перевешивает процедурную: 0 — клипа нет вовсе, 1 — верх тела
        /// принадлежит только клипу.
        /// </summary>
        /// <remarks>
        /// Без этого числа переход выглядел как телепорт: клип кончался, поза возвращалась
        /// в покой, и на следующем же кадре процедурный слой ставил кисти в свои точки —
        /// разом, за один кадр. Поэтому клип не гаснет на последнем кадре, а ещё несколько
        /// тиков держит его с падающим весом; за это время процедурный слой успевает
        /// перехватить кости плавно.
        ///
        /// Вход тоже взвешен: локомоция входит в замах, а не подменяется им.
        /// </remarks>
        public float Weight { get; private set; }

        /// <summary>Запускает клип с указанного тика.</summary>
        /// <remarks>
        /// Тик запоминается, а не превращается в момент времени: разница «сейчас минус старт»
        /// и есть вся память этого класса.
        /// </remarks>
        public void Start(uint tick, int durationTicks, string stateName, int blendInTicks, int blendOutTicks)
        {
            _startTick = tick;
            _durationTicks = math.max(durationTicks, 1);
            _blendInTicks = math.max(blendInTicks, 0);
            _blendOutTicks = math.max(blendOutTicks, 0);
            _isPlaying = true;
            NormalizedTime = 0f;
            Weight = _blendInTicks == 0 ? 1f : 0f;
            StateName = stateName;
        }

        public void Stop()
        {
            _isPlaying = false;
            _hasStopped = true;
            NormalizedTime = 0f;
            Weight = 0f;
        }

        /// <summary>
        /// Кончился ли клип с прошлого спроса. Флаг снимается чтением.
        /// </summary>
        /// <remarks>
        /// Нужен затем, что клип владеет костями, которых процедурный слой не касается вовсе:
        /// позвоночником, плечами, предплечьями. Кончился клип — их надо вернуть в позу покоя,
        /// иначе персонаж остаётся стоять в последнем кадре клипа, и выглядит это как
        /// перекрученное набок тело.
        /// </remarks>
        public bool ConsumeStopped()
        {
            bool value = _hasStopped;
            _hasStopped = false;

            return value;
        }

        /// <summary>
        /// Пересчитывает позицию внутри клипа на текущий кадр.
        /// </summary>
        /// <param name="tick">Номер тика симуляции.</param>
        /// <param name="alpha">Доля времени от последнего тика до следующего, 0..1.</param>
        /// <remarks>
        /// Доля тика входит в позицию затем, что тик идёт 30 Гц, а кадры чаще: без неё клип
        /// шёл бы ступеньками по тикам и на 144 кадрах это было бы видно.
        ///
        /// Тик <b>меньше</b> стартового — это не ошибка, а нормальное состояние при откате
        /// предсказания: клип просто стоит в нуле, пока время до него не дошло.
        /// </remarks>
        public void Update(uint tick, float alpha)
        {
            if (_isPlaying == false)
                return;

            if (tick < _startTick)
            {
                NormalizedTime = 0f;
                Weight = 0f;

                return;
            }

            float elapsedTicks = tick - _startTick + math.saturate(alpha);
            float progress = elapsedTicks / _durationTicks;

            if (progress < 1f)
            {
                NormalizedTime = progress;
                Weight = _blendInTicks == 0 ? 1f : math.saturate(elapsedTicks / _blendInTicks);

                return;
            }

            // Клип доигран, но не выключен: последний кадр держится ещё несколько тиков
            // с падающим весом, и за это время процедурный слой забирает кости плавно.
            // Оборви клип здесь — и кисти прыгнут в свои процедурные точки за один кадр.
            float tailTicks = elapsedTicks - _durationTicks;

            if (_blendOutTicks > 0 && tailTicks < _blendOutTicks)
            {
                NormalizedTime = 1f;
                Weight = 1f - tailTicks / _blendOutTicks;

                return;
            }

            NormalizedTime = 1f;
            Weight = 0f;
            _isPlaying = false;
            _hasStopped = true;
        }
    }
}
