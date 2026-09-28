namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Какую ногу ведёт поза действия. Удару оружием нога не нужна вовсе.</summary>
    /// <remarks>
    /// Сторона — одна на всё движение: нога, сменившаяся посреди пинка, — ошибка авторинга.
    /// При <see cref="None"/> обе стопы остаются у шагателя.
    /// </remarks>
    public enum StrikeFootSide : byte
    {
        None,
        Left,
        Right
    }
}
