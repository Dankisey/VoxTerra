namespace _Project.Code.Shared.Characters
{
    /// <remarks>
    /// Шесть основных слотов заполнены всегда. <see cref="Attachment"/> — всё навесное (лицо,
    /// причёска, шляпа), от нуля до <see cref="CharacterCatalogLimits.MAX_ATTACHMENTS"/>. Значения явные: слот
    /// едет по сети байтом, и сдвиг нумерации перекрасил бы старым сейвам полперсонажа.
    /// </remarks>
    public enum CharacterSlot : byte
    {
        Head = 0,
        Torso = 1,
        HandLeft = 2,
        HandRight = 3,
        FootLeft = 4,
        FootRight = 5,
        Attachment = 6
    }
}
