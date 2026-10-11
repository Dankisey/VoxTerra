namespace _Project.Code.Shared.World.Streaming
{
    /// <remarks>
    /// Каждое значение отвечает, какое задание бежит и нужен ли ещё его результат. Чанк без заданий
    /// здесь не числится: резидентность знает хранилище, а наличие меша — конвейер.
    /// </remarks>
    public enum ChunkStage
    {
        Generating,

        /// <summary>Данные в буфере ждут безопасного момента, чтобы лечь в хранилище.</summary>
        Generated,

        Meshing,

        /// <summary>Генерация ещё бежит, но результат будет выброшен.</summary>
        GenerationAbandoned,

        /// <summary>Меширование ещё бежит, но геометрия не поедет в меш.</summary>
        MeshAbandoned
    }
}
