namespace _Project.Code.Shared.Characters
{
    /// <remarks>
    /// Сторона нужна шагателю: раскладку стоп он выбирает парами левой и правой конечности
    /// одного пояса. <see cref="Center"/> — для непарных конечностей вроде хвоста.
    /// </remarks>
    public enum CreatureBodySide
    {
        Center = 0,
        Left = 1,
        Right = 2
    }
}
