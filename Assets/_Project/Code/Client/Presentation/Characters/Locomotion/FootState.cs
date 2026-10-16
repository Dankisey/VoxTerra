using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public struct FootState
    {
        /// <summary>Точка, в которой стопа стоит. Пока нога опорная, не меняется вовсе.</summary>
        public float3 Position;

        public float3 SwingFrom;
        public float3 SwingTo;
        public float SwingFromYaw;
        public float SwingToYaw;

        public float SwingSeconds;

        /// <summary>Высота дуги текущего переноса. У приземления нулевая.</summary>
        public float ArcHeight;

        /// <summary>Доля пройденного переноса.</summary>
        public float SwingProgress;

        /// <summary>Сколько прошло с последней постановки. По нему ограничена частота шагов.</summary>
        public float SecondsSinceStep;

        /// <remarks>У приземления носок приходит из воздуха опущенным, и угол отталкивания дал бы два движения подряд.</remarks>
        public bool IsLanding;

        public bool IsOverLedge;

        /// <summary>Угол носка в начале переноса. Из него приземление разворачивает стопу в плоскую.</summary>
        public float SwingFromPitch;

        public float Yaw;

        public FootMode Mode;

        /// <summary>Точка для отрисовки: у опорной ноги — <see cref="Position"/>, осевшая к опоре на <see cref="SettleHeight"/>.</summary>
        public float3 Rendered;

        /// <summary>На сколько отрисовка опорной стопы опущена или поднята к опоре. Сбрасывается при постановке.</summary>
        /// <remarks>
        /// Хранится, а не считается заново: пересчёт от точки постановки каждый кадр проходил одну и ту же долю
        /// разрыва, и стопа навсегда висела, не дойдя до опоры.
        /// </remarks>
        public float SettleHeight;

        /// <summary>Курс для отрисовки: у опорной ноги равен <see cref="Yaw"/>.</summary>
        public float RenderedYaw;

        /// <summary>Угол носка вниз. Сглаживается всегда, включая опорную стопу.</summary>
        public float Pitch;
    }
}
