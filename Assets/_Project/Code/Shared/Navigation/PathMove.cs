namespace _Project.Code.Shared.Navigation
{
    /// <summary>Как тело попадает в клетку пути из предыдущей.</summary>
    public enum PathMove : byte
    {
        Walk = 0,

        /// <summary>Шагом на уступ не выше ступени тела, без прыжка.</summary>
        StepUp = 1,

        Fall = 2,

        /// <summary>Через разрыв.</summary>
        Jump = 3,

        /// <summary>Вскарабкиванием на стену выше ступени.</summary>
        Climb = 4,

        /// <summary>Прыжком на уступ выше ступени: с места клетки перед ним.</summary>
        JumpUp = 5,

        /// <summary>Воздушная точка: высота проверяется вместе с горизонталью.</summary>
        Fly = 6
    }
}
