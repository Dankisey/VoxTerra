using _Project.Code.Client.Presentation.Characters;
using NUnit.Framework;

namespace _Project.Code.Tests.Characters
{
    /// <summary>
    /// Позиция внутри клипа, посчитанная от номера тика.
    /// </summary>
    /// <remarks>
    /// Главное здесь — не длительности и не границы, а то, что позиция это <b>чистая функция</b>
    /// от тика и доли внутри тика. В вехе M5 фазы удара задаются тиками, клиент переигрывает
    /// прошлые тики при откате предсказания, и позиция, накопленная по кадрам, показала бы
    /// не то, что показал сервер. Сравнения поэтому точным равенством, а не с допуском.
    /// </remarks>
    [TestFixture]
    public sealed class ClipPlaybackTests
    {
        private const int DURATION_TICKS = 30;
        private const uint START_TICK = 100;
        private const string STATE_NAME = "KatanaStrike1";
        private const int NO_BLEND = 0;
        private const int BLEND_TICKS = 4;

        private ClipPlayback _clip;

        [SetUp]
        public void SetUp()
        {
            _clip = new ClipPlayback();
        }

        [Test]
        public void BeforeStart_IsNotPlaying()
        {
            Assert.IsFalse(_clip.IsPlaying);
            Assert.AreEqual(0f, _clip.NormalizedTime);
        }

        [Test]
        public void Start_PutsPositionAtZero()
        {
            _clip.Start(START_TICK, DURATION_TICKS, STATE_NAME, NO_BLEND, NO_BLEND);

            Assert.IsTrue(_clip.IsPlaying);
            Assert.AreEqual(0f, _clip.NormalizedTime);
        }

        /// <remarks>
        /// Имя состояния хранится рядом с позицией затем, что сэмплирует их один и тот же
        /// вызов аниматора: позиция от одного клипа и имя от другого дали бы позу
        /// из середины чужого движения.
        /// </remarks>
        [Test]
        public void Start_RemembersStateName()
        {
            _clip.Start(START_TICK, DURATION_TICKS, STATE_NAME, NO_BLEND, NO_BLEND);

            Assert.AreEqual(STATE_NAME, _clip.StateName);
        }

        [Test]
        public void HalfwayThrough_PositionIsHalf()
        {
            _clip.Start(START_TICK, DURATION_TICKS, STATE_NAME, NO_BLEND, NO_BLEND);
            _clip.Update(START_TICK + 15, 0f);

            Assert.AreEqual(0.5f, _clip.NormalizedTime, 0.0001f);
        }

        /// <remarks>
        /// Доля тика входит в позицию затем, что тик идёт 30 Гц, а кадры чаще: без неё клип
        /// шёл бы ступеньками по тикам, и на 144 кадрах это видно.
        /// </remarks>
        [Test]
        public void PositionMovesWithinASingleTick()
        {
            _clip.Start(START_TICK, DURATION_TICKS, STATE_NAME, NO_BLEND, NO_BLEND);
            _clip.Update(START_TICK + 3, 0f);

            float atTickStart = _clip.NormalizedTime;

            _clip.Update(START_TICK + 3, 0.5f);

            Assert.Greater(_clip.NormalizedTime, atTickStart);
        }

        /// <remarks>
        /// Тот же тик и та же доля обязаны давать <b>тот же самый</b> float, сколько бы кадров
        /// ни прошло между запросами и в каком бы порядке они ни шли. Иначе поза перестаёт
        /// повторяться при переигрывании.
        /// </remarks>
        [Test]
        public void SameTick_GivesExactlyTheSamePosition()
        {
            _clip.Start(START_TICK, DURATION_TICKS, STATE_NAME, NO_BLEND, NO_BLEND);
            _clip.Update(START_TICK + 7, 0.25f);

            float first = _clip.NormalizedTime;

            _clip.Update(START_TICK + 12, 0.75f);
            _clip.Update(START_TICK + 7, 0.25f);

            Assert.AreEqual(first, _clip.NormalizedTime, "позиция зависит не только от тика");
        }

        /// <remarks>
        /// Откат предсказания уводит тик назад, и это нормальное состояние, а не ошибка:
        /// клип просто стоит в нуле, пока время до него не дошло.
        /// </remarks>
        [Test]
        public void TickBeforeStart_KeepsPositionAtZero()
        {
            _clip.Start(START_TICK, DURATION_TICKS, STATE_NAME, NO_BLEND, NO_BLEND);
            _clip.Update(START_TICK - 5, 0.5f);

            Assert.AreEqual(0f, _clip.NormalizedTime);
            Assert.IsTrue(_clip.IsPlaying, "клип погас, не начавшись");
        }

        /// <remarks>
        /// Последний кадр показывается ровно один раз, и только потом клип гаснет: иначе конец
        /// замаха проглатывается и удар выглядит обрубленным.
        /// </remarks>
        [Test]
        public void PastDuration_ShowsLastFrameThenStops()
        {
            _clip.Start(START_TICK, DURATION_TICKS, STATE_NAME, NO_BLEND, NO_BLEND);
            _clip.Update(START_TICK + DURATION_TICKS, 0f);

            Assert.AreEqual(1f, _clip.NormalizedTime);
            Assert.IsFalse(_clip.IsPlaying);
        }

        [Test]
        public void AfterStop_PositionDoesNotMove()
        {
            _clip.Start(START_TICK, DURATION_TICKS, STATE_NAME, NO_BLEND, NO_BLEND);
            _clip.Update(START_TICK + DURATION_TICKS, 0f);
            _clip.Update(START_TICK + DURATION_TICKS + 10, 0f);

            Assert.AreEqual(1f, _clip.NormalizedTime, "погасший клип продолжает считать время");
        }

        [Test]
        public void Restart_CountsFromTheNewTick()
        {
            _clip.Start(START_TICK, DURATION_TICKS, STATE_NAME, NO_BLEND, NO_BLEND);
            _clip.Update(START_TICK + 20, 0f);
            _clip.Start(START_TICK + 50, DURATION_TICKS, STATE_NAME, NO_BLEND, NO_BLEND);
            _clip.Update(START_TICK + 65, 0f);

            Assert.AreEqual(0.5f, _clip.NormalizedTime, 0.0001f);
        }

        /// <remarks>
        /// Флаг «клип кончился» нужен затем, что клип владеет костями, которых процедурный
        /// слой не касается: позвоночником и плечами. Не заметить окончание — значит оставить
        /// персонажа стоять в последнем кадре клипа.
        /// </remarks>
        [Test]
        public void Stopping_RaisesStoppedOnceAndOnlyOnce()
        {
            _clip.Start(START_TICK, DURATION_TICKS, STATE_NAME, NO_BLEND, NO_BLEND);
            _clip.Update(START_TICK + 10, 0f);

            Assert.IsFalse(_clip.ConsumeStopped(), "клип сообщил об окончании, ещё играя");

            _clip.Update(START_TICK + DURATION_TICKS, 0f);

            Assert.IsTrue(_clip.ConsumeStopped(), "окончание клипа не замечено");
            Assert.IsFalse(_clip.ConsumeStopped(), "окончание сообщается повторно");
        }

        [Test]
        public void ExplicitStop_RaisesStopped()
        {
            _clip.Start(START_TICK, DURATION_TICKS, STATE_NAME, NO_BLEND, NO_BLEND);
            _clip.Stop();

            Assert.IsTrue(_clip.ConsumeStopped());
        }

        /// <remarks>
        /// Нулевая длительность — это деление на ноль, а взять её неоткуда, кроме ассета
        /// настроек, куда её однажды впишет человек.
        /// </remarks>
        [Test]
        public void ZeroDuration_DoesNotDivideByZero()
        {
            _clip.Start(START_TICK, 0, STATE_NAME, NO_BLEND, NO_BLEND);
            _clip.Update(START_TICK + 1, 0f);

            Assert.AreEqual(1f, _clip.NormalizedTime);
            Assert.IsFalse(_clip.IsPlaying);
        }

        /// <remarks>
        /// Вес — это доля, с которой поза клипа перевешивает процедурную. Без него переход
        /// был телепортом: клип гас, и на следующем же кадре кисти оказывались в своих
        /// процедурных точках разом.
        /// </remarks>
        [Test]
        public void BlendIn_RaisesWeightFromZeroToOne()
        {
            _clip.Start(START_TICK, DURATION_TICKS, STATE_NAME, BLEND_TICKS, NO_BLEND);

            Assert.AreEqual(0f, _clip.Weight);

            _clip.Update(START_TICK + 2, 0f);

            Assert.AreEqual(0.5f, _clip.Weight);

            _clip.Update(START_TICK + BLEND_TICKS, 0f);

            Assert.AreEqual(1f, _clip.Weight);
        }

        /// <remarks>
        /// Хвост держит последний кадр клипа с падающим весом. Клип при этом обязан
        /// оставаться играющим: перестань он играть — и аниматор выключится, а поза
        /// прыгнет в покой ровно тем скачком, ради которого хвост и заведён.
        /// </remarks>
        [Test]
        public void BlendOut_KeepsLastFrameWhileWeightFalls()
        {
            _clip.Start(START_TICK, DURATION_TICKS, STATE_NAME, NO_BLEND, BLEND_TICKS);
            _clip.Update(START_TICK + DURATION_TICKS + 2, 0f);

            Assert.IsTrue(_clip.IsPlaying);
            Assert.AreEqual(1f, _clip.NormalizedTime);
            Assert.AreEqual(0.5f, _clip.Weight);
        }

        [Test]
        public void AfterBlendOut_ClipStopsWithZeroWeight()
        {
            _clip.Start(START_TICK, DURATION_TICKS, STATE_NAME, NO_BLEND, BLEND_TICKS);
            _clip.Update(START_TICK + DURATION_TICKS + BLEND_TICKS, 0f);

            Assert.IsFalse(_clip.IsPlaying);
            Assert.AreEqual(0f, _clip.Weight);
            Assert.IsTrue(_clip.ConsumeStopped());
        }
    }
}
