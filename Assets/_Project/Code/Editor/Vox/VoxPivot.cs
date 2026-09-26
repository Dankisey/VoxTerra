namespace _Project.Code.Editor.Vox
{
    /// <summary>Начало координат меша — точка крепления части к кости.</summary>
    /// <remarks><see cref="Custom"/> задаётся в вокселях самой модели, не базовых.</remarks>
    public enum VoxPivot
    {
        BottomCenter = 0,
        Center = 1,
        Custom = 2
    }
}
