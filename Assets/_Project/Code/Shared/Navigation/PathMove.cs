namespace _Project.Code.Shared.Navigation
{
    /// <summary>Как тело попадает в клетку пути из предыдущей.</summary>
    public enum PathMove : byte
    {
        /// <summary>Шагом по ровному.</summary>
        Walk = 0,

        /// <summary>Шагом на уступ не выше ступени тела, без прыжка.</summary>
        StepUp = 1,

        /// <summary>Сходом с края вниз.</summary>
        Fall = 2,

        /// <summary>Прыжком через разрыв.</summary>
        Jump = 3,

        /// <summary>Вскарабкиванием на стену выше ступени.</summary>
        Climb = 4,

        /// <summary>Прыжком на уступ выше ступени: с места клетки перед ним.</summary>
        JumpUp = 5,

        /// <summary>Воздушная точка: высота проверяется вместе с горизонталью.</summary>
        Fly = 6
    }
}
